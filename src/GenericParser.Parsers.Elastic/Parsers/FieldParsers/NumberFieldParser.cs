using GenericParser.Contracts.Modules.Queries.FieldQueries;
using GenericParser.Contracts.Parsing;
using GenericParser.Contracts.Schemas;
using GenericParser.Parsers.Elastic.TargetModel;

namespace GenericParser.Parsers.Elastic.Parsers.FieldParsers;

public sealed class NumberFieldParser : IClassParser<NumberField, ElasticQueryNode>
{
    public async ValueTask<ParserValidationResult> ValidateAsync(
        NumberField source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        var issues = ValidateField(source.Field, context);

        if (source.Terms is null || source.Terms.Count == 0)
        {
            issues.Add(new ParserIssue(
                "terms_empty",
                "A number field must contain at least one number term.",
                context.Property("terms").Path));
            return new ParserValidationResult(issues);
        }

        var termsContext = context.Property("terms");
        var validations = await Task.WhenAll(source.Terms.Select(
            (term, index) => term is null
                ? Task.FromResult(ParserValidationResult.Error(
                    "number_term_required",
                    "A number term cannot be null.",
                    termsContext.Index(index).Path))
                : context.Dispatcher
                    .ValidateAsync<ElasticNumberValue>(
                        term,
                        termsContext.Index(index),
                        cancellationToken)
                    .AsTask()));

        issues.AddRange(validations.SelectMany(result => result.Issues));
        return new ParserValidationResult(issues);
    }

    public async ValueTask<ElasticQueryNode> ParseAsync(
        NumberField source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        var (_, mapping) =
            ElasticParserValidation.GetField<NumberFieldDefinition>(source.Field, context);

        var termsContext = context.Property("terms");
        var terms = await Task.WhenAll(source.Terms.Select(
            (term, index) => context.Dispatcher
                .ParseAsync<ElasticNumberValue>(
                    term,
                    termsContext.Index(index),
                    cancellationToken)
                .AsTask()));

        return ElasticQueryNode.Number(mapping.Fields, terms);
    }

    private static List<ParserIssue> ValidateField(
        string field,
        ParserContext context)
    {
        var issues = new List<ParserIssue>();

        if (string.IsNullOrWhiteSpace(field))
        {
            issues.Add(new ParserIssue(
                "field_empty",
                "A number field name is required.",
                context.Property("field").Path));
        }
        else if (!context.Fields.TryGetValue(field, out var rawDefinition))
        {
            issues.Add(new ParserIssue(
                "field_unknown",
                $"Field '{field}' is not present in the active schema scope.",
                context.Property("field").Path));
        }
        else if (rawDefinition is not NumberFieldDefinition numberDefinition)
        {
            issues.Add(new ParserIssue(
                "field_type_mismatch",
                $"Field '{field}' is not defined as a Number field.",
                context.Property("field").Path));
        }
        else
        {
            ElasticParserValidation.ValidateTargetMapping(
                field,
                numberDefinition,
                context,
                issues);
        }

        return issues;
    }
}
