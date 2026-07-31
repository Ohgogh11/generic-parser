using System.Text.Json.Nodes;

namespace GenericParser.Contracts.Parsing;

public sealed record TargetArtifact(string MediaType, JsonNode Value);
