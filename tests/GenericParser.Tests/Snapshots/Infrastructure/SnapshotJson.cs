using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Encodings.Web;
using GenericParser.Api.Modules.Parsing.Models;
using GenericParser.Contracts.Modules.Queries;

namespace GenericParser.Tests.Snapshots.Infrastructure;

internal static class SnapshotJson
{
    private static readonly JsonSerializerOptions SerializerOptions = CreateSerializerOptions();
    private static readonly JsonSerializerOptions FormatOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true
    };

    public static JsonSerializerOptions RequestOptions => SerializerOptions;

    public static JsonNode Normalize(ParseConditionsResponse response)
    {
        var root = JsonSerializer.SerializeToNode(response, SerializerOptions)?.AsObject()
            ?? throw new InvalidOperationException("The parser response could not be serialized.");

        root.Remove("requestId");
        return Canonicalize(root)!;
    }

    public static JsonNode Read(string path)
    {
        var document = JsonNode.Parse(File.ReadAllText(path))
            ?? throw new InvalidDataException($"Snapshot '{path}' is empty.");
        return Canonicalize(document)!;
    }

    public static string Format(JsonNode node) =>
        node.ToJsonString(FormatOptions) + Environment.NewLine;

    public static void Write(string path, JsonNode node) =>
        File.WriteAllText(path, Format(node));

    private static JsonNode? Canonicalize(JsonNode? node) => node switch
    {
        JsonObject value => new JsonObject(value
            .OrderBy(property => property.Key, StringComparer.Ordinal)
            .Select(property => KeyValuePair.Create(
                property.Key,
                Canonicalize(property.Value)))),
        JsonArray value => new JsonArray(value.Select(Canonicalize).ToArray()),
        null => null,
        _ => node.DeepClone()
    };

    private static JsonSerializerOptions CreateSerializerOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            AllowOutOfOrderMetadataProperties = true,
            WriteIndented = true
        };
        options.TypeInfoResolverChain.Insert(
            0,
            new RequiredQueryTypeDiscriminatorResolver());
        options.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        return options;
    }
}
