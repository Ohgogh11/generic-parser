using GenericParser.Contracts.Modules.Queries.FieldQueries;
using GenericParser.Contracts.Parsing;
using GenericParser.Contracts.Schemas;
using GenericParser.Parsers.Elastic.TargetModel;

namespace GenericParser.Parsers.Elastic.Parsers.FieldParsers;

public sealed class NestedFieldParser : IClassParser<NestedField, ElasticQueryNode>
{
    public async ValueTask<ParserValidationResult> ValidateAsync(
        NestedField source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        var issues = new List<ParserIssue>();
        NestedFieldDefinition? definition = null;

        if (string.IsNullOrWhiteSpace(source.Field))
        {
            issues.Add(new ParserIssue(
                "field_empty",
                "A nested field name is required.",
                context.Property("field").Path));
        }
        else if (!context.Fields.TryGetValue(source.Field, out var rawDefinition))
        {
            issues.Add(new ParserIssue(
                "field_unknown",
                $"Field '{source.Field}' is not present in the active schema scope.",
                context.Property("field").Path));
        }
        else if (rawDefinition is not NestedFieldDefinition nestedDefinition)
        {
            issues.Add(new ParserIssue(
                "field_type_mismatch",
                $"Field '{source.Field}' is not defined as a Nested field.",
                context.Property("field").Path));
        }
        else
        {
            definition = nestedDefinition;
            ElasticParserValidation.ValidateTargetMapping(
                source.Field,
                definition,
                context,
                issues);

            ValidateNestedPath(source, definition, context, issues);
        }

        if (source.Terms is null || source.Terms.Count == 0)
        {
            issues.Add(new ParserIssue(
                "terms_empty",
                "A nested field must contain at least one child field query.",
                context.Property("terms").Path));
            return new ParserValidationResult(issues);
        }

        if (definition is null)
        {
            return new ParserValidationResult(issues);
        }

        var termsContext = context
            .Property("terms")
            .WithFields(definition.Fields);
        var validations = await Task.WhenAll(source.Terms.Select(
            (term, index) => term is null
                ? Task.FromResult(ParserValidationResult.Error(
                    "nested_term_required",
                    "A nested field query cannot be null.",
                    termsContext.Index(index).Path))
                : context.Dispatcher
                    .ValidateAsync<ElasticQueryNode>(
                        term,
                        termsContext.Index(index),
                        cancellationToken)
                    .AsTask()));

        issues.AddRange(validations.SelectMany(result => result.Issues));
        return new ParserValidationResult(issues);
    }

    public async ValueTask<ElasticQueryNode> ParseAsync(
        NestedField source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        var (definition, mapping) =
            ElasticParserValidation.GetField<NestedFieldDefinition>(source.Field, context);

        var termsContext = context
            .Property("terms")
            .WithFields(definition.Fields);
        var children = await Task.WhenAll(source.Terms.Select(
            (term, index) => context.Dispatcher
                .ParseAsync<ElasticQueryNode>(
                    term,
                    termsContext.Index(index),
                    cancellationToken)
                .AsTask()));

        var childQuery = ElasticQueryNode.And(children);
        return ElasticQueryNode.Nested(mapping.Fields, childQuery);
    }

    private static void ValidateNestedPath(
        NestedField source,
        NestedFieldDefinition definition,
        ParserContext context,
        ICollection<ParserIssue> issues)
    {
        if (!definition.Parsers.TryGetValue(context.TargetId, out var mapping) ||
            mapping.Fields is null ||
            mapping.Fields.Count == 0)
        {
            return;
        }

        if (mapping.Fields.Count != 1)
        {
            issues.Add(new ParserIssue(
                "nested_path_count_invalid",
                $"Nested field '{source.Field}' must map to exactly one Elasticsearch path.",
                context.Property("field").Path));
            return;
        }

        var nestedPath = mapping.Fields[0];
        if (string.IsNullOrWhiteSpace(nestedPath) || source.Terms is null)
        {
            return;
        }

        var termsContext = context.Property("terms");
        for (var index = 0; index < source.Terms.Count; index++)
        {
            var term = source.Terms[index];
            if (term is null ||
                !definition.Fields.TryGetValue(term.Field, out var childDefinition) ||
                !childDefinition.Parsers.TryGetValue(context.TargetId, out var childMapping) ||
                childMapping.Fields is null)
            {
                continue;
            }

            if (childMapping.Fields.Any(field =>
                    !string.IsNullOrWhiteSpace(field) &&
                    !field.StartsWith($"{nestedPath}.", StringComparison.Ordinal)))
            {
                issues.Add(new ParserIssue(
                    "nested_child_path_invalid",
                    $"Field '{term.Field}' must map below Elasticsearch nested path '{nestedPath}'.",
                    termsContext.Index(index).Property("field").Path));
            }
        }
    }
}
