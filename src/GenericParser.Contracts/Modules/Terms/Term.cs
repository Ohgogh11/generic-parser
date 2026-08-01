using System.Text.Json;
using System.Text.Json.Serialization;

namespace GenericParser.Contracts.Modules.Terms;

public abstract record Term : IJsonOnDeserialized
{
    private readonly TermType _expectedType;

    protected Term(TermType type)
    {
        Type = type;
        _expectedType = type;
    }

    [JsonPropertyName("type")]
    [JsonRequired]
    public TermType Type { get; init; }

    internal void EnsureTypeMatchesRuntime()
    {
        if (Type != _expectedType)
        {
            throw new JsonException(
                $"Term type '{Type}' does not match the runtime term type '{_expectedType}'.");
        }
    }

    void IJsonOnDeserialized.OnDeserialized() => EnsureTypeMatchesRuntime();
}
