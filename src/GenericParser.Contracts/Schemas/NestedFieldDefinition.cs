namespace GenericParser.Contracts.Schemas;

public sealed record NestedFieldDefinition(
    IReadOnlyDictionary<string, FieldDefinition> Fields,
    IReadOnlyDictionary<string, ParserFieldMapping> Parsers)
    : FieldDefinition(FieldDefinitionType.NestedField, Parsers);
