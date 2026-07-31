using GenericParser.Contracts.Modules.Terms;

namespace GenericParser.Contracts.Modules.Queries.FieldQueries;

public sealed record ContentField(
    string Field,
    IReadOnlyList<TextTerm> Terms) : FieldQuery<TextTerm>(Field, Terms);
