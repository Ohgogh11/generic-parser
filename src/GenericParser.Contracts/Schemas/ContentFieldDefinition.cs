namespace GenericParser.Contracts.Schemas;

public sealed record ContentFieldDefinition(
    ContentMatchMode MatchMode,
    IReadOnlyDictionary<string, ParserFieldMapping> Parsers)
    : FieldDefinition(FieldDefinitionType.ContentField, Parsers);
