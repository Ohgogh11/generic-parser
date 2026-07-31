using GenericParser.Contracts.Modules.Queries.FieldQueries;
using GenericParser.Contracts.Parsing;
using GenericParser.Parsers.Solr.TargetModel;

namespace GenericParser.Parsers.Solr.Parsers.FieldParsers;

public sealed class RangeFieldParser : IClassParser<RangeField, SolrQueryNode>
{
    public async ValueTask<ParserValidationResult> ValidateAsync(
        RangeField source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        var localValidation = SolrFieldMappingResolver.ValidateNumber(source, context);

        if (source.Terms is null || source.Terms.Count == 0)
        {
            return localValidation.Add(new ParserIssue(
                "range_field.terms_required",
                "A range field must contain at least one range term.",
                context.Property("terms").Path));
        }

        var termsContext = context.Property("terms");
        var termValidations = await Task.WhenAll(
                source.Terms.Select((term, index) =>
                    term is null
                        ? Task.FromResult(ParserValidationResult.Error(
                            "range_field.term_required",
                            "A range term cannot be null.",
                            termsContext.Index(index).Path))
                        : context.Dispatcher.ValidateAsync<SolrRangeTerm>(
                            term,
                            termsContext.Index(index),
                            cancellationToken).AsTask()))
            .ConfigureAwait(false);

        return ParserValidationResult.Combine(
            new[] { localValidation }.Concat(termValidations));
    }

    public async ValueTask<SolrQueryNode> ParseAsync(
        RangeField source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        var (_, mapping) = SolrFieldMappingResolver.ResolveNumber(source, context);
        var termsContext = context.Property("terms");
        var terms = await Task.WhenAll(
                source.Terms.Select((term, index) =>
                    context.Dispatcher.ParseAsync<SolrRangeTerm>(
                        term,
                        termsContext.Index(index),
                        cancellationToken).AsTask()))
            .ConfigureAwait(false);

        var fieldClauses = mapping.Fields.Select(field => BuildFieldClause(field, terms));
        var query = string.Join(" OR ", fieldClauses);
        return new SolrQueryNode(mapping.Fields.Count == 1 ? query : $"({query})");
    }

    private static string BuildFieldClause(
        string field,
        IReadOnlyList<SolrRangeTerm> terms)
    {
        var ranges = terms.Select(FormatRange);
        var values = terms.Count == 1
            ? ranges.Single()
            : $"({string.Join(" OR ", ranges)})";

        return $"{field}:{values}";
    }

    private static string FormatRange(SolrRangeTerm term)
    {
        var openingBracket = term.IncludeLower ? '[' : '{';
        var closingBracket = term.IncludeUpper ? ']' : '}';
        return $"{openingBracket}{term.LowerBound} TO {term.UpperBound}{closingBracket}";
    }
}
