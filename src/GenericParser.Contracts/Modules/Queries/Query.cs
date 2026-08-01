using System.Text.Json.Serialization;
using GenericParser.Contracts.Modules.Queries.FieldQueries;

namespace GenericParser.Contracts.Modules.Queries;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(SubQuery), nameof(QueryType.SubQuery))]
[JsonDerivedType(typeof(ContentField), nameof(QueryType.ContentField))]
[JsonDerivedType(typeof(NestedField), nameof(QueryType.NestedField))]
[JsonDerivedType(typeof(NumberField), nameof(QueryType.NumberField))]
[JsonDerivedType(typeof(RangeField), nameof(QueryType.RangeField))]
public abstract record Query
{
    [JsonIgnore]
    public abstract QueryType Type { get; }
}
