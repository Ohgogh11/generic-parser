using GenericParser.Contracts.Modules.Queries;
using GenericParser.Contracts.Parsing;
using GenericParser.Parsers.Solr.TargetModel;

namespace GenericParser.Parsers.Solr.Parsers.QueryParsers;

public sealed class SubQueryParser : IClassParser<SubQuery, SolrQueryNode>
{
    public async ValueTask<ParserValidationResult> ValidateAsync(
        SubQuery source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        var localIssues = new List<ParserIssue>();

        if (!Enum.IsDefined(source.Relation))
        {
            localIssues.Add(new ParserIssue(
                "sub_query.relation_invalid",
                "A sub-query relation must be either And or Or.",
                context.Property("relation").Path));
        }

        if (source.Queries is null || source.Queries.Count == 0)
        {
            localIssues.Add(new ParserIssue(
                "sub_query.queries_required",
                "A sub-query must contain at least one query.",
                context.Property("queries").Path));

            return new ParserValidationResult(localIssues);
        }

        var queriesContext = context.Property("queries");
        var childValidations = await Task.WhenAll(
                source.Queries.Select((query, index) =>
                    query is null
                        ? Task.FromResult(ParserValidationResult.Error(
                            "sub_query.query_required",
                            "A child query cannot be null.",
                            queriesContext.Index(index).Path))
                        : context.Dispatcher.ValidateAsync<SolrQueryNode>(
                            query,
                            queriesContext.Index(index),
                            cancellationToken).AsTask()))
            .ConfigureAwait(false);

        return ParserValidationResult.Combine(
            new[] { new ParserValidationResult(localIssues) }.Concat(childValidations));
    }

    public async ValueTask<SolrQueryNode> ParseAsync(
        SubQuery source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        var queriesContext = context.Property("queries");
        var children = await Task.WhenAll(
                source.Queries.Select((query, index) =>
                    context.Dispatcher.ParseAsync<SolrQueryNode>(
                        query,
                        queriesContext.Index(index),
                        cancellationToken).AsTask()))
            .ConfigureAwait(false);

        var queryOperator = source.Relation == QueryRelation.And ? " AND " : " OR ";
        var query = string.Join(
            queryOperator,
            children.Select(child => $"({child.QueryText})"));

        return new SolrQueryNode($"({query})");
    }
}
