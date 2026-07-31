using GenericParser.Contracts.Modules;
using GenericParser.Contracts.Schemas;

namespace GenericParser.Api.Modules.Parsing.Models;

public sealed record ParseConditionsRequest(
    SchemaReference Schema,
    Conditions Conditions,
    IReadOnlyList<string>? Parsers = null);
