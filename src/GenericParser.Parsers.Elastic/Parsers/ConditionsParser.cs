using System.Text.Json.Nodes;
using GenericParser.Contracts.Modules;
using GenericParser.Contracts.Parsing;
using GenericParser.Parsers.Elastic.TargetModel;

namespace GenericParser.Parsers.Elastic.Parsers;

public sealed class ConditionsParser : IClassParser<Conditions, TargetArtifact>
{
    public async ValueTask<ParserValidationResult> ValidateAsync(
        Conditions source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        if (source.QueryGroups is null || source.QueryGroups.Count == 0)
        {
            return ParserValidationResult.Error(
                "query_groups_empty",
                "Conditions must contain at least one query group.",
                context.Property("queryGroups").Path);
        }

        var queryGroupsContext = context.Property("queryGroups");
        var validations = await Task.WhenAll(source.QueryGroups.Select(
            (queryGroup, index) => queryGroup is null
                ? Task.FromResult(ParserValidationResult.Error(
                    "query_group_required",
                    "A query group cannot be null.",
                    queryGroupsContext.Index(index).Path))
                : context.Dispatcher
                    .ValidateAsync<ElasticQueryNode>(
                        queryGroup,
                        queryGroupsContext.Index(index),
                        cancellationToken)
                    .AsTask()));

        return ParserValidationResult.Combine(validations);
    }

    public async ValueTask<TargetArtifact> ParseAsync(
        Conditions source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        var queryGroupsContext = context.Property("queryGroups");
        var queryGroups = await Task.WhenAll(source.QueryGroups.Select(
            (queryGroup, index) => context.Dispatcher
                .ParseAsync<ElasticQueryNode>(
                    queryGroup,
                    queryGroupsContext.Index(index),
                    cancellationToken)
                .AsTask()));

        var root = ElasticQueryNode.Or(queryGroups);
        var document = new JsonObject { ["query"] = root.Value };

        return new TargetArtifact(
            "application/vnd.elasticsearch.query+json",
            document);
    }
}
