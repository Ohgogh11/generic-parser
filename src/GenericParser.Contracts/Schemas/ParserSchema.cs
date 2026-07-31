namespace GenericParser.Contracts.Schemas;

public sealed record ParserSchema(
    string Id,
    string Version,
    IReadOnlyDictionary<string, FieldDefinition> Fields);
