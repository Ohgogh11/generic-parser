using System.Text.Json;
using System.Text.Json.Serialization;

namespace GenericParser.Contracts.Schemas;

public sealed record ParserFieldMapping(
    IReadOnlyList<string> Fields,
    IReadOnlyList<ParserOverrideDefinition>? Overrides = null,
    JsonElement? Options = null)
{
    [JsonIgnore]
    public IReadOnlyList<ParserOverrideDefinition> EffectiveOverrides =>
        Overrides ?? Array.Empty<ParserOverrideDefinition>();
}
