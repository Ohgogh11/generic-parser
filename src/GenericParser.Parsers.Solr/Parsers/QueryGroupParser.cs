using GenericParser.Contracts.Modules;
using GenericParser.Contracts.Parsing;
using GenericParser.Parsers.Solr.TargetModel;

namespace GenericParser.Parsers.Solr.Parsers;

public sealed class QueryGroupParser : IClassParser<QueryGroup, SolrQueryNode>
{
    public ValueTask<ParserValidationResult> ValidateAsync(
        QueryGroup source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        if (source.Query is null)
        {
            return ValueTask.FromResult(ParserValidationResult.Error(
                "query_group.query_required",
                "A query group must contain a query.",
                context.Property("query").Path));
        }

        return context.Dispatcher.ValidateAsync<SolrQueryNode>(
            source.Query,
            context.Property("query"),
            cancellationToken);
    }

    public ValueTask<SolrQueryNode> ParseAsync(
        QueryGroup source,
        ParserContext context,
        CancellationToken cancellationToken) =>
        context.Dispatcher.ParseAsync<SolrQueryNode>(
            source.Query,
            context.Property("query"),
            cancellationToken);
}
