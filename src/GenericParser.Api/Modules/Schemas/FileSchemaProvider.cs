using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using GenericParser.Contracts.Schemas;

namespace GenericParser.Api.Modules.Schemas;

public sealed class FileSchemaProvider(IHostEnvironment environment) : ISchemaProvider
{
    private readonly ConcurrentDictionary<(string Id, string Version), ParserSchema> _cache = new();
    private readonly JsonSerializerOptions _jsonOptions = CreateJsonOptions();

    public async ValueTask<ParserSchema?> GetAsync(
        string id,
        string version,
        CancellationToken cancellationToken)
    {
        if (_cache.TryGetValue((id, version), out var cached))
        {
            return cached;
        }

        var schemasPath = Path.Combine(environment.ContentRootPath, "Schemas");
        if (!Directory.Exists(schemasPath))
        {
            return null;
        }

        foreach (var file in Directory.EnumerateFiles(schemasPath, "*.json"))
        {
            await using var stream = File.OpenRead(file);
            var schema = await JsonSerializer.DeserializeAsync<ParserSchema>(
                stream,
                _jsonOptions,
                cancellationToken);

            if (schema is null)
            {
                continue;
            }

            _cache[(schema.Id, schema.Version)] = schema;
        }

        return _cache.GetValueOrDefault((id, version));
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true
        };
        options.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        return options;
    }
}
