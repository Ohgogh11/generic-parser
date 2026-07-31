using System.Text.Json.Nodes;
using GenericParser.Contracts.Modules;
using GenericParser.Contracts.Parsing;
using GenericParser.Parsers.Solr.TargetModel;

namespace GenericParser.Parsers.Solr.Parsers;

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
                "conditions.query_groups_required",
                "Conditions must contain at least one query group.",
                context.Property("queryGroups").Path);
        }

        var groupsContext = context.Property("queryGroups");
        var validations = await Task.WhenAll(
                source.QueryGroups.Select((group, index) =>
                    group is null
                        ? Task.FromResult(ParserValidationResult.Error(
                            "conditions.query_group_required",
                            "A query group cannot be null.",
                            groupsContext.Index(index).Path))
                        : context.Dispatcher.ValidateAsync<SolrQueryNode>(
                            group,
                            groupsContext.Index(index),
                            cancellationToken).AsTask()))
            .ConfigureAwait(false);

        return ParserValidationResult.Combine(validations);
    }

    public async ValueTask<TargetArtifact> ParseAsync(
        Conditions source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        var groupsContext = context.Property("queryGroups");
        var groups = await Task.WhenAll(
                source.QueryGroups.Select((group, index) =>
                    context.Dispatcher.ParseAsync<SolrQueryNode>(
                        group,
                        groupsContext.Index(index),
                        cancellationToken).AsTask()))
            .ConfigureAwait(false);

        var query = groups.Length == 1
            ? groups[0].QueryText
            : string.Join(" OR ", groups.Select(group => $"({group.QueryText})"));

        return new TargetArtifact(
            "application/json",
            new JsonObject { ["q"] = query });
    }
}
