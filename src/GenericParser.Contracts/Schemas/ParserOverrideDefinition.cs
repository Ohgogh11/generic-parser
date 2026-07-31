using System.Text.Json;

namespace GenericParser.Contracts.Schemas;

public sealed record ParserOverrideDefinition(
    string Key,
    JsonElement? Options = null);
