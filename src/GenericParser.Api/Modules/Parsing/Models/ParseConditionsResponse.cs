using GenericParser.Contracts.Schemas;

namespace GenericParser.Api.Modules.Parsing.Models;

public sealed record ParseConditionsResponse(
    Guid RequestId,
    SchemaReference Schema,
    ParseRequestStatus Status,
    IReadOnlyDictionary<string, ParserExecutionResult> Results);
