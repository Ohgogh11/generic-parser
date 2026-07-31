using GenericParser.Contracts.Modules.Queries.FieldQueries;
using GenericParser.Contracts.Parsing;
using GenericParser.Parsers.Solr.TargetModel;

namespace GenericParser.Parsers.Solr.Parsers.FieldParsers;

public sealed class NumberFieldParser : IClassParser<NumberField, SolrQueryNode>
{
    public async ValueTask<ParserValidationResult> ValidateAsync(
        NumberField source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        var localValidation = SolrFieldMappingResolver.ValidateNumber(source, context);

        if (source.Terms is null || source.Terms.Count == 0)
        {
            return localValidation.Add(new ParserIssue(
                "number_field.terms_required",
                "A number field must contain at least one number term.",
                context.Property("terms").Path));
        }

        var termsContext = context.Property("terms");
        var termValidations = await Task.WhenAll(
                source.Terms.Select((term, index) =>
                    term is null
                        ? Task.FromResult(ParserValidationResult.Error(
                            "number_field.term_required",
                            "A number term cannot be null.",
                            termsContext.Index(index).Path))
                        : context.Dispatcher.ValidateAsync<SolrNumberTerm>(
                            term,
                            termsContext.Index(index),
                            cancellationToken).AsTask()))
            .ConfigureAwait(false);

        return ParserValidationResult.Combine(
            new[] { localValidation }.Concat(termValidations));
    }

    public async ValueTask<SolrQueryNode> ParseAsync(
        NumberField source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        var (_, mapping) = SolrFieldMappingResolver.ResolveNumber(source, context);
        var termsContext = context.Property("terms");
        var terms = await Task.WhenAll(
                source.Terms.Select((term, index) =>
                    context.Dispatcher.ParseAsync<SolrNumberTerm>(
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
        IReadOnlyList<SolrNumberTerm> terms)
    {
        if (terms.Count == 1)
        {
            return $"{field}:{terms[0].FormattedValue}";
        }

        return $"{field}:({string.Join(" OR ", terms.Select(term => term.FormattedValue))})";
    }
}
