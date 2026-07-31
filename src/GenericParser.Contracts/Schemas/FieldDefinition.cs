using System.Text.Json.Serialization;

namespace GenericParser.Contracts.Schemas;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ContentFieldDefinition), "Content")]
[JsonDerivedType(typeof(NestedFieldDefinition), "Nested")]
[JsonDerivedType(typeof(NumberFieldDefinition), "Number")]
public abstract record FieldDefinition(
    IReadOnlyDictionary<string, ParserFieldMapping> Parsers);
