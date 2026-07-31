namespace GenericParser.Contracts.Modules.Queries;

public sealed record SubQuery(
    QueryRelation Relation,
    IReadOnlyList<Query> Queries) : Query;
