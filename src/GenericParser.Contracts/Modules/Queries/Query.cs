using System.Text.Json.Serialization;
using GenericParser.Contracts.Modules.Queries.FieldQueries;

namespace GenericParser.Contracts.Modules.Queries;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(SubQuery), "SubQuery")]
[JsonDerivedType(typeof(ContentField), "Content")]
[JsonDerivedType(typeof(NestedField), "Nested")]
[JsonDerivedType(typeof(NumberField), "Number")]
[JsonDerivedType(typeof(RangeField), "Range")]
public abstract record Query;
