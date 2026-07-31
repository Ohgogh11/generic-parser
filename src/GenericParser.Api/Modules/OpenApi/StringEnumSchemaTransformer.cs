using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace GenericParser.Api.Modules.OpenApi;

public sealed class StringEnumSchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken)
    {
        var enumType = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type)
            ?? context.JsonTypeInfo.Type;

        if (!enumType.IsEnum)
        {
            return Task.CompletedTask;
        }

        schema.Type = JsonSchemaType.String;
        schema.Enum = Enum.GetNames(enumType)
            .Select(name => (JsonNode)JsonValue.Create(GetWireName(enumType, name))!)
            .ToList();

        return Task.CompletedTask;
    }

    private static string GetWireName(Type enumType, string memberName)
    {
        var member = enumType.GetMember(
            memberName,
            BindingFlags.Public | BindingFlags.Static).Single();

        return member.GetCustomAttribute<JsonStringEnumMemberNameAttribute>()?.Name
            ?? memberName;
    }
}
