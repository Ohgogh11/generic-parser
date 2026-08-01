using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using GenericParser.Contracts.Modules.Queries.FieldQueries;

namespace GenericParser.Contracts.Modules.Queries;

public sealed class RequiredQueryTypeDiscriminatorResolver : DefaultJsonTypeInfoResolver
{
    public RequiredQueryTypeDiscriminatorResolver()
    {
        Modifiers.Add(RequireTypeDiscriminator);
    }

    private static void RequireTypeDiscriminator(JsonTypeInfo typeInfo)
    {
        if (typeInfo.Type == typeof(Query))
        {
            typeInfo.CreateObject = static () => throw new JsonException(
                "Required query property 'type' is missing.");
        }
        else if (typeInfo.Type == typeof(FieldQuery))
        {
            typeInfo.CreateObject = static () => throw new JsonException(
                "Required field query property 'type' is missing.");
        }
    }
}
