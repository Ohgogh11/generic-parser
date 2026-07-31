using System.Text.Json.Nodes;
using GenericParser.Contracts.Schemas;

namespace GenericParser.Parsers.Elastic.TargetModel;

public sealed record ElasticQueryNode(JsonObject Value)
{
    public static ElasticQueryNode And(IReadOnlyList<ElasticQueryNode> children) =>
        Boolean("must", children);

    public static ElasticQueryNode Or(IReadOnlyList<ElasticQueryNode> children) =>
        Boolean("should", children, minimumShouldMatch: 1);

    public static ElasticQueryNode Content(
        IReadOnlyList<string> fields,
        string query,
        ContentMatchMode matchMode)
    {
        if (fields.Count == 1)
        {
            return SingleFieldContent(fields[0], query, matchMode);
        }

        if (matchMode == ContentMatchMode.Exact)
        {
            return Or(fields
                .Select(field => Exact(field, query))
                .ToArray());
        }

        var body = new JsonObject
        {
            ["query"] = query,
            ["fields"] = JsonArrayOf(fields)
        };

        switch (matchMode)
        {
            case ContentMatchMode.Any:
                body["operator"] = "or";
                break;
            case ContentMatchMode.All:
                body["operator"] = "and";
                break;
            case ContentMatchMode.Phrase:
                body["type"] = "phrase";
                break;
            default:
                throw new ArgumentOutOfRangeException(
                    nameof(matchMode), matchMode, "Unsupported content match mode.");
        }

        return new ElasticQueryNode(new JsonObject { ["multi_match"] = body });
    }

    public static ElasticQueryNode Nested(
        IReadOnlyList<string> paths,
        ElasticQueryNode child)
    {
        var nestedQueries = paths
            .Select(path => new ElasticQueryNode(new JsonObject
            {
                ["nested"] = new JsonObject
                {
                    ["path"] = path,
                    ["query"] = child.Value.DeepClone()
                }
            }))
            .ToArray();

        return nestedQueries.Length == 1 ? nestedQueries[0] : Or(nestedQueries);
    }

    public static ElasticQueryNode Number(
        IReadOnlyList<string> fields,
        IReadOnlyList<ElasticNumberValue> values) =>
        Any(fields.Select(field => SingleFieldNumber(field, values)));

    public static ElasticQueryNode Range(
        IReadOnlyList<string> fields,
        IReadOnlyList<ElasticRangeValue> ranges) =>
        Any(fields.SelectMany(field => ranges.Select(range =>
            SingleFieldRange(field, range))));

    public ElasticQueryNode WithAnalyzer(string analyzer)
    {
        var value = (JsonObject)Value.DeepClone();

        if (TryGetSingleFieldBody(value, "match", out var matchBody) ||
            TryGetSingleFieldBody(value, "match_phrase", out matchBody))
        {
            matchBody["analyzer"] = analyzer;
            return new ElasticQueryNode(value);
        }

        if (value["multi_match"] is JsonObject multiMatchBody)
        {
            multiMatchBody["analyzer"] = analyzer;
            return new ElasticQueryNode(value);
        }

        throw new InvalidOperationException(
            "The content query shape does not support an Elasticsearch analyzer.");
    }

    private static ElasticQueryNode SingleFieldContent(
        string field,
        string query,
        ContentMatchMode matchMode) => matchMode switch
        {
            ContentMatchMode.Any => Match(field, query, "or"),
            ContentMatchMode.All => Match(field, query, "and"),
            ContentMatchMode.Phrase => Phrase(field, query),
            ContentMatchMode.Exact => Exact(field, query),
            _ => throw new ArgumentOutOfRangeException(
                nameof(matchMode), matchMode, "Unsupported content match mode.")
        };

    private static ElasticQueryNode Match(string field, string query, string operation) =>
        new(new JsonObject
        {
            ["match"] = new JsonObject
            {
                [field] = new JsonObject
                {
                    ["query"] = query,
                    ["operator"] = operation
                }
            }
        });

    private static ElasticQueryNode Phrase(string field, string query) =>
        new(new JsonObject
        {
            ["match_phrase"] = new JsonObject
            {
                [field] = new JsonObject { ["query"] = query }
            }
        });

    private static ElasticQueryNode Exact(string field, string query) =>
        new(new JsonObject
        {
            ["term"] = new JsonObject { [field] = query }
        });

    private static ElasticQueryNode SingleFieldNumber(
        string field,
        IReadOnlyList<ElasticNumberValue> values)
    {
        if (values.Count == 1)
        {
            return new ElasticQueryNode(new JsonObject
            {
                ["term"] = new JsonObject { [field] = values[0].Value }
            });
        }

        return new ElasticQueryNode(new JsonObject
        {
            ["terms"] = new JsonObject
            {
                [field] = new JsonArray(values
                    .Select(value => (JsonNode?)JsonValue.Create(value.Value))
                    .ToArray())
            }
        });
    }

    private static ElasticQueryNode SingleFieldRange(
        string field,
        ElasticRangeValue range)
    {
        var bounds = new JsonObject();

        if (range.Lower is not null)
        {
            bounds[range.IncludeLower ? "gte" : "gt"] = range.Lower.Value;
        }

        if (range.Upper is not null)
        {
            bounds[range.IncludeUpper ? "lte" : "lt"] = range.Upper.Value;
        }

        return new ElasticQueryNode(new JsonObject
        {
            ["range"] = new JsonObject { [field] = bounds }
        });
    }

    private static ElasticQueryNode Any(IEnumerable<ElasticQueryNode> queries)
    {
        var values = queries.ToArray();
        return values.Length == 1 ? values[0] : Or(values);
    }

    private static ElasticQueryNode Boolean(
        string clause,
        IReadOnlyList<ElasticQueryNode> children,
        int? minimumShouldMatch = null)
    {
        var body = new JsonObject
        {
            [clause] = new JsonArray(children
                .Select(child => (JsonNode?)child.Value)
                .ToArray())
        };

        if (minimumShouldMatch is not null)
        {
            body["minimum_should_match"] = minimumShouldMatch.Value;
        }

        return new ElasticQueryNode(new JsonObject { ["bool"] = body });
    }

    private static JsonArray JsonArrayOf(IEnumerable<string> values) =>
        new(values.Select(value => (JsonNode?)JsonValue.Create(value)).ToArray());

    private static bool TryGetSingleFieldBody(
        JsonObject value,
        string queryType,
        out JsonObject body)
    {
        body = null!;

        if (value[queryType] is not JsonObject query || query.Count != 1)
        {
            return false;
        }

        body = query.First().Value as JsonObject ?? null!;
        return body is not null;
    }
}
