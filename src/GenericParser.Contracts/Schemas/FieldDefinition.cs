using System.Text.Json.Serialization;

namespace GenericParser.Contracts.Schemas;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ContentFieldDefinition), "Content")]
[JsonDerivedType(typeof(NestedFieldDefinition), "Nested")]
public abstract record FieldDefinition(
    IReadOnlyDictionary<string, ParserFieldMapping> Parsers);
