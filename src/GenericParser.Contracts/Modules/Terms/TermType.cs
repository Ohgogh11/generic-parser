using System.Text.Json;
using System.Text.Json.Serialization;

namespace GenericParser.Contracts.Modules.Terms;

[JsonConverter(typeof(TermTypeJsonConverter))]
public enum TermType
{
    TextTerm,
    NumberTerm,
    RangeTerm
}

public sealed class TermTypeJsonConverter : JsonConverter<TermType>
{
    public override TermType Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException("Term property 'type' must be a string.");
        }

        return Parse(reader.GetString());
    }

    public override void Write(
        Utf8JsonWriter writer,
        TermType value,
        JsonSerializerOptions options)
    {
        if (!Enum.IsDefined(value))
        {
            throw new JsonException($"Unknown term type value '{value}'.");
        }

        writer.WriteStringValue(value.ToString());
    }

    internal static TermType Parse(string? value) => value switch
    {
        nameof(TermType.TextTerm) => TermType.TextTerm,
        nameof(TermType.NumberTerm) => TermType.NumberTerm,
        nameof(TermType.RangeTerm) => TermType.RangeTerm,
        null => throw new JsonException("Term property 'type' cannot be null."),
        _ => throw new JsonException($"Unknown term type '{value}'.")
    };
}
