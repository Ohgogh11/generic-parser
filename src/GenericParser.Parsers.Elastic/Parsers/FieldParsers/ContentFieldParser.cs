using GenericParser.Contracts.Modules.Queries.FieldQueries;
using GenericParser.Contracts.Parsing;
using GenericParser.Contracts.Schemas;
using GenericParser.Parsers.Elastic.TargetModel;

namespace GenericParser.Parsers.Elastic.Parsers.FieldParsers;

public sealed class ContentFieldParser : IClassParser<ContentField, ElasticQueryNode>
{
    public async ValueTask<ParserValidationResult> ValidateAsync(
        ContentField source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        var issues = new List<ParserIssue>();

        if (string.IsNullOrWhiteSpace(source.Field))
        {
            issues.Add(new ParserIssue(
                "field_empty",
                "A content field name is required.",
                context.Property("field").Path));
        }
        else if (!context.Fields.TryGetValue(source.Field, out var rawDefinition))
        {
            issues.Add(new ParserIssue(
                "field_unknown",
                $"Field '{source.Field}' is not present in the active schema scope.",
                context.Property("field").Path));
        }
        else if (rawDefinition is not ContentFieldDefinition contentDefinition)
        {
            issues.Add(new ParserIssue(
                "field_type_mismatch",
                $"Field '{source.Field}' is not defined as a Content field.",
                context.Property("field").Path));
        }
        else
        {
            ElasticParserValidation.ValidateTargetMapping(
                source.Field,
                contentDefinition,
                context,
                issues);

            if (!Enum.IsDefined(contentDefinition.MatchMode))
            {
                issues.Add(new ParserIssue(
                    "match_mode_invalid",
                    $"Match mode '{contentDefinition.MatchMode}' is not supported.",
                    context.Property("field").Path));
            }
        }

        if (source.Terms is null || source.Terms.Count == 0)
        {
            issues.Add(new ParserIssue(
                "terms_empty",
                "A content field must contain at least one text term.",
                context.Property("terms").Path));
            return new ParserValidationResult(issues);
        }

        var termsContext = context.Property("terms");
        var validations = await Task.WhenAll(source.Terms.Select(
            (term, index) => term is null
                ? Task.FromResult(ParserValidationResult.Error(
                    "term_required",
                    "A content term cannot be null.",
                    termsContext.Index(index).Path))
                : context.Dispatcher
                    .ValidateAsync<ElasticTextValue>(
                        term,
                        termsContext.Index(index),
                        cancellationToken)
                    .AsTask()));

        issues.AddRange(validations.SelectMany(result => result.Issues));
        return new ParserValidationResult(issues);
    }

    public async ValueTask<ElasticQueryNode> ParseAsync(
        ContentField source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        var (definition, mapping) =
            ElasticParserValidation.GetField<ContentFieldDefinition>(source.Field, context);

        var termsContext = context.Property("terms");
        var terms = await Task.WhenAll(source.Terms.Select(
            (term, index) => context.Dispatcher
                .ParseAsync<ElasticTextValue>(
                    term,
                    termsContext.Index(index),
                    cancellationToken)
                .AsTask()));

        var query = string.Join(' ', terms.Select(term => term.Value));
        return ElasticQueryNode.Content(mapping.Fields, query, definition.MatchMode);
    }
}
