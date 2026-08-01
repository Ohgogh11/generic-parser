using System.Text.Json.Nodes;
using GenericParser.Contracts.Modules.Queries;
using GenericParser.Contracts.Modules.Queries.FieldQueries;
using GenericParser.Contracts.Modules.Terms;
using GenericParser.Contracts.Schemas;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace GenericParser.Api.Modules.OpenApi;

public sealed class PolymorphicContractDocumentTransformer : IOpenApiDocumentTransformer
{
    private static readonly IReadOnlyDictionary<string, string> ConcreteTypes =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["QuerySubQuery"] = nameof(QueryType.SubQuery),
            ["QueryContentField"] = nameof(QueryType.ContentField),
            ["QueryNestedField"] = nameof(QueryType.NestedField),
            ["QueryNumberField"] = nameof(QueryType.NumberField),
            ["QueryRangeField"] = nameof(QueryType.RangeField),
            [nameof(TextTerm)] = nameof(TermType.TextTerm),
            [nameof(NumberTerm)] = nameof(TermType.NumberTerm),
            [nameof(RangeTerm)] = nameof(TermType.RangeTerm),
            [nameof(ContentFieldDefinition)] = nameof(FieldDefinitionType.ContentField),
            [nameof(NestedFieldDefinition)] = nameof(FieldDefinitionType.NestedField),
            [nameof(NumberFieldDefinition)] = nameof(FieldDefinitionType.NumberField)
        };

    public async Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        var schemas = document.Components?.Schemas;
        if (schemas is null)
        {
            return;
        }

        await AddComponentAsync(
            schemas,
            nameof(TextTerm),
            typeof(TextTerm),
            context,
            cancellationToken);
        await AddComponentAsync(
            schemas,
            nameof(NumberTerm),
            typeof(NumberTerm),
            context,
            cancellationToken);
        await AddComponentAsync(
            schemas,
            nameof(RangeTerm),
            typeof(RangeTerm),
            context,
            cancellationToken);
        await AddComponentAsync(
            schemas,
            nameof(ContentFieldDefinition),
            typeof(ContentFieldDefinition),
            context,
            cancellationToken);
        await AddComponentAsync(
            schemas,
            nameof(NestedFieldDefinition),
            typeof(NestedFieldDefinition),
            context,
            cancellationToken);
        await AddComponentAsync(
            schemas,
            nameof(NumberFieldDefinition),
            typeof(NumberFieldDefinition),
            context,
            cancellationToken);
        await AddComponentAsync(
            schemas,
            nameof(FieldDefinition),
            typeof(FieldDefinition),
            context,
            cancellationToken);

        schemas[nameof(FieldQuery)] = CreatePolymorphicSchema(
            document,
            new(nameof(QueryType.ContentField), "QueryContentField"),
            new(nameof(QueryType.NestedField), "QueryNestedField"),
            new(nameof(QueryType.NumberField), "QueryNumberField"),
            new(nameof(QueryType.RangeField), "QueryRangeField"));

        SetArrayItemReference(
            schemas,
            "QueryContentField",
            "terms",
            nameof(TextTerm),
            document);
        SetArrayItemReference(
            schemas,
            "QueryNestedField",
            "terms",
            nameof(FieldQuery),
            document);
        SetArrayItemReference(
            schemas,
            "QueryNumberField",
            "terms",
            nameof(NumberTerm),
            document);
        SetArrayItemReference(
            schemas,
            "QueryRangeField",
            "terms",
            nameof(RangeTerm),
            document);

        SetDictionaryValueReference(
            schemas,
            nameof(ParserSchema),
            "fields",
            nameof(FieldDefinition),
            document);
        SetDictionaryValueReference(
            schemas,
            nameof(NestedFieldDefinition),
            "fields",
            nameof(FieldDefinition),
            document);

        foreach (var (schemaId, discriminator) in ConcreteTypes)
        {
            if (TryGetSchema(schemas, schemaId, out var schema))
            {
                schema.Properties ??= new Dictionary<string, IOpenApiSchema>();
                schema.Properties["type"] = new OpenApiSchema
                {
                    Type = JsonSchemaType.String,
                    Enum = [JsonValue.Create(discriminator)!]
                };
            }
        }
    }

    private static OpenApiSchema CreatePolymorphicSchema(
        OpenApiDocument document,
        params DerivedSchema[] derivedSchemas)
    {
        var mapping = new Dictionary<string, OpenApiSchemaReference>(
            derivedSchemas.Length,
            StringComparer.Ordinal);
        var alternatives = new List<IOpenApiSchema>(derivedSchemas.Length);

        foreach (var derivedSchema in derivedSchemas)
        {
            var reference = CreateReference(derivedSchema.SchemaId, document);
            mapping.Add(derivedSchema.Discriminator, reference);
            alternatives.Add(reference);
        }

        return new OpenApiSchema
        {
            Required = new HashSet<string>(StringComparer.Ordinal) { "type" },
            Type = JsonSchemaType.Object,
            AnyOf = alternatives,
            Discriminator = new OpenApiDiscriminator
            {
                PropertyName = "type",
                Mapping = mapping
            }
        };
    }

    private static async Task AddComponentAsync(
        IDictionary<string, IOpenApiSchema> schemas,
        string schemaId,
        Type contractType,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (schemas.ContainsKey(schemaId))
        {
            return;
        }

        schemas.Add(
            schemaId,
            await context.GetOrCreateSchemaAsync(
                contractType,
                parameterDescription: null,
                cancellationToken));
    }

    private static void SetArrayItemReference(
        IDictionary<string, IOpenApiSchema> schemas,
        string schemaId,
        string propertyName,
        string referenceId,
        OpenApiDocument document)
    {
        if (TryGetPropertySchema(schemas, schemaId, propertyName, out var property))
        {
            property.Type = JsonSchemaType.Array;
            property.Items = CreateReference(referenceId, document);
        }
    }

    private static void SetDictionaryValueReference(
        IDictionary<string, IOpenApiSchema> schemas,
        string schemaId,
        string propertyName,
        string referenceId,
        OpenApiDocument document)
    {
        if (TryGetPropertySchema(schemas, schemaId, propertyName, out var property))
        {
            property.AdditionalProperties = CreateReference(referenceId, document);
        }
    }

    private static bool TryGetPropertySchema(
        IDictionary<string, IOpenApiSchema> schemas,
        string schemaId,
        string propertyName,
        out OpenApiSchema propertySchema)
    {
        if (TryGetSchema(schemas, schemaId, out var schema) &&
            schema.Properties?.TryGetValue(propertyName, out var property) == true &&
            ResolveSchema(property) is { } resolvedProperty)
        {
            propertySchema = resolvedProperty;
            return true;
        }

        propertySchema = null!;
        return false;
    }

    private static bool TryGetSchema(
        IDictionary<string, IOpenApiSchema> schemas,
        string schemaId,
        out OpenApiSchema schema)
    {
        if (schemas.TryGetValue(schemaId, out var candidate) &&
            ResolveSchema(candidate) is { } resolved)
        {
            schema = resolved;
            return true;
        }

        schema = null!;
        return false;
    }

    private static OpenApiSchema? ResolveSchema(IOpenApiSchema schema) => schema switch
    {
        OpenApiSchema concrete => concrete,
        OpenApiSchemaReference reference => reference.Target as OpenApiSchema,
        _ => null
    };

    private static OpenApiSchemaReference CreateReference(
        string referenceId,
        OpenApiDocument document) =>
        new(referenceId, document, externalResource: null);

    private sealed record DerivedSchema(
        string Discriminator,
        string SchemaId);
}
