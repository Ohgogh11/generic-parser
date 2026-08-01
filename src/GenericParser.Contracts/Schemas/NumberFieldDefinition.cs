namespace GenericParser.Contracts.Schemas;

public sealed record NumberFieldDefinition(
    IReadOnlyDictionary<string, ParserFieldMapping> Parsers)
    : FieldDefinition(FieldDefinitionType.NumberField, Parsers);
