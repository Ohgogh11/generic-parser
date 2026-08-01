using System.Text.Json.Serialization;
using GenericParser.Contracts.Modules.Terms;

namespace GenericParser.Contracts.Modules.Queries.FieldQueries;

public sealed record NumberField(
    string Field,
    IReadOnlyList<NumberTerm> Terms) : FieldQuery<NumberTerm>(Field, Terms)
{
    [JsonIgnore]
    public override QueryType Type => QueryType.NumberField;
}
