using GenericParser.Contracts.Parsing;

namespace GenericParser.Api.Modules.Parsing.Models;

public sealed record ParserExecutionResult(
    ParserExecutionStatus Status,
    string ParserVersion,
    TargetArtifact? Artifact,
    IReadOnlyList<ParserIssue> Issues);
