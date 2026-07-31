using GenericParser.Contracts.Modules.Queries;
using GenericParser.Contracts.Parsing;
using GenericParser.Parsers.Elastic.TargetModel;

namespace GenericParser.Parsers.Elastic.Parsers.QueryParsers;

public sealed class SubQueryParser : IClassParser<SubQuery, ElasticQueryNode>
{
    public async ValueTask<ParserValidationResult> ValidateAsync(
        SubQuery source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        var issues = new List<ParserIssue>();

        if (!Enum.IsDefined(source.Relation))
        {
            issues.Add(new ParserIssue(
                "relation_invalid",
                $"Query relation '{source.Relation}' is not supported.",
                context.Property("relation").Path));
        }

        if (source.Queries is null || source.Queries.Count == 0)
        {
            issues.Add(new ParserIssue(
                "queries_empty",
                "A subquery must contain at least one query.",
                context.Property("queries").Path));
            return new ParserValidationResult(issues);
        }

        var queriesContext = context.Property("queries");
        var validations = await Task.WhenAll(source.Queries.Select(
            (query, index) => query is null
                ? Task.FromResult(ParserValidationResult.Error(
                    "query_required",
                    "A subquery child cannot be null.",
                    queriesContext.Index(index).Path))
                : context.Dispatcher
                    .ValidateAsync<ElasticQueryNode>(
                        query,
                        queriesContext.Index(index),
                        cancellationToken)
                    .AsTask()));

        issues.AddRange(validations.SelectMany(result => result.Issues));
        return new ParserValidationResult(issues);
    }

    public async ValueTask<ElasticQueryNode> ParseAsync(
        SubQuery source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        var queriesContext = context.Property("queries");
        var children = await Task.WhenAll(source.Queries.Select(
            (query, index) => context.Dispatcher
                .ParseAsync<ElasticQueryNode>(
                    query,
                    queriesContext.Index(index),
                    cancellationToken)
                .AsTask()));

        return source.Relation switch
        {
            QueryRelation.And => ElasticQueryNode.And(children),
            QueryRelation.Or => ElasticQueryNode.Or(children),
            _ => throw new InvalidOperationException(
                $"Unsupported query relation '{source.Relation}'.")
        };
    }
}
