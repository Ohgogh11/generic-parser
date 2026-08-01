using GenericParser.Contracts.Schemas;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace GenericParser.Api.Modules.OpenApi;

public sealed class PolymorphicContractSchemaTransformer : IOpenApiSchemaTransformer
{
    private static readonly DerivedContract[] FieldDefinitionContracts =
    [
        new(nameof(FieldDefinitionType.ContentField), typeof(ContentFieldDefinition)),
        new(nameof(FieldDefinitionType.NestedField), typeof(NestedFieldDefinition)),
        new(nameof(FieldDefinitionType.NumberField), typeof(NumberFieldDefinition))
    ];

    public async Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (context.JsonTypeInfo.Type != typeof(FieldDefinition))
        {
            return;
        }

        var derivedSchemas = new List<IOpenApiSchema>(FieldDefinitionContracts.Length);
        var mapping = new Dictionary<string, OpenApiSchemaReference>(
            FieldDefinitionContracts.Length,
            StringComparer.Ordinal);

        foreach (var contract in FieldDefinitionContracts)
        {
            derivedSchemas.Add(await context.GetOrCreateSchemaAsync(
                contract.RuntimeType,
                parameterDescription: null,
                cancellationToken));
            mapping.Add(
                contract.Discriminator,
                new OpenApiSchemaReference(
                    contract.RuntimeType.Name,
                    context.Document,
                    externalResource: null));
        }

        schema.OneOf = derivedSchemas;
        schema.Discriminator = new OpenApiDiscriminator
        {
            PropertyName = "type",
            Mapping = mapping
        };
    }

    private sealed record DerivedContract(
        string Discriminator,
        Type RuntimeType);
}
