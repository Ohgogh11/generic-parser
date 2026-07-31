using GenericParser.Contracts.Modules;
using GenericParser.Contracts.Parsing;
using GenericParser.Parsers.Elastic.TargetModel;

namespace GenericParser.Parsers.Elastic.Parsers;

public sealed class QueryGroupParser : IClassParser<QueryGroup, ElasticQueryNode>
{
    public ValueTask<ParserValidationResult> ValidateAsync(
        QueryGroup source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        if (source.Query is null)
        {
            return ValueTask.FromResult(ParserValidationResult.Error(
                "query_missing",
                "A query group must contain a query.",
                context.Property("query").Path));
        }

        return context.Dispatcher.ValidateAsync<ElasticQueryNode>(
            source.Query,
            context.Property("query"),
            cancellationToken);
    }

    public ValueTask<ElasticQueryNode> ParseAsync(
        QueryGroup source,
        ParserContext context,
        CancellationToken cancellationToken) =>
        context.Dispatcher.ParseAsync<ElasticQueryNode>(
            source.Query,
            context.Property("query"),
            cancellationToken);
}
