using System.Text.Json.Serialization;
using GenericParser.Contracts.Modules.Terms;

namespace GenericParser.Contracts.Modules.Queries.FieldQueries;

public sealed record RangeField(
    string Field,
    IReadOnlyList<RangeTerm> Terms) : FieldQuery<RangeTerm>(Field, Terms)
{
    [JsonIgnore]
    public override QueryType Type => QueryType.RangeField;
}
