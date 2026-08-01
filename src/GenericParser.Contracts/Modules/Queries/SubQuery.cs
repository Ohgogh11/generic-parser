using System.Text.Json.Serialization;

namespace GenericParser.Contracts.Modules.Queries;

public sealed record SubQuery(
    QueryRelation Relation,
    IReadOnlyList<Query> Queries) : Query
{
    [JsonIgnore]
    public override QueryType Type => QueryType.SubQuery;
}
