namespace GenericParser.Contracts.Modules.Queries.FieldQueries;

public sealed record NestedField(
    string Field,
    IReadOnlyList<FieldQuery> Terms) : FieldQuery<FieldQuery>(Field, Terms);
