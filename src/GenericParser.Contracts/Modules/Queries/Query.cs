using System.Text.Json.Serialization;
using GenericParser.Contracts.Modules.Queries.FieldQueries;

namespace GenericParser.Contracts.Modules.Queries;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(SubQuery), "SubQuery")]
[JsonDerivedType(typeof(ContentField), "Content")]
[JsonDerivedType(typeof(NestedField), "Nested")]
public abstract record Query;
