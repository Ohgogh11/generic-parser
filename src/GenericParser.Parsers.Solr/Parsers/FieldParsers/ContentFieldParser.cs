using GenericParser.Contracts.Modules.Queries.FieldQueries;
using GenericParser.Contracts.Parsing;
using GenericParser.Contracts.Schemas;
using GenericParser.Parsers.Solr.TargetModel;

namespace GenericParser.Parsers.Solr.Parsers.FieldParsers;

public sealed class ContentFieldParser : IClassParser<ContentField, SolrQueryNode>
{
    public async ValueTask<ParserValidationResult> ValidateAsync(
        ContentField source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        var localValidation = SolrFieldMappingResolver.ValidateContent(source, context);

        if (source.Terms is null || source.Terms.Count == 0)
        {
            return localValidation.Add(new ParserIssue(
                "content_field.terms_required",
                "A content field must contain at least one text term.",
                context.Property("terms").Path));
        }

        var termsContext = context.Property("terms");
        var termValidations = await Task.WhenAll(
                source.Terms.Select((term, index) =>
                    term is null
                        ? Task.FromResult(ParserValidationResult.Error(
                            "content_field.term_required",
                            "A text term cannot be null.",
                            termsContext.Index(index).Path))
                        : context.Dispatcher.ValidateAsync<SolrTextTerm>(
                            term,
                            termsContext.Index(index),
                            cancellationToken).AsTask()))
            .ConfigureAwait(false);

        return ParserValidationResult.Combine(
            new[] { localValidation }.Concat(termValidations));
    }

    public async ValueTask<SolrQueryNode> ParseAsync(
        ContentField source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        var (definition, mapping) = SolrFieldMappingResolver.ResolveContent(source, context);
        var termsContext = context.Property("terms");
        var terms = await Task.WhenAll(
                source.Terms.Select((term, index) =>
                    context.Dispatcher.ParseAsync<SolrTextTerm>(
                        term,
                        termsContext.Index(index),
                        cancellationToken).AsTask()))
            .ConfigureAwait(false);

        var fieldClauses = mapping.Fields.Select(field =>
            BuildFieldClause(field, terms, definition.MatchMode));

        var query = string.Join(" OR ", fieldClauses);
        return new SolrQueryNode(mapping.Fields.Count == 1 ? query : $"({query})");
    }

    private static string BuildFieldClause(
        string field,
        IReadOnlyList<SolrTextTerm> terms,
        ContentMatchMode matchMode)
    {
        if (matchMode is ContentMatchMode.Phrase or ContentMatchMode.Exact)
        {
            return $"{field}:\"{string.Join(' ', terms.Select(term => term.EscapedValue))}\"";
        }

        var termOperator = matchMode == ContentMatchMode.All ? " AND " : " OR ";
        var values = string.Join(
            termOperator,
            terms.Select(term => $"\"{term.EscapedValue}\""));

        return $"{field}:({values})";
    }
}
