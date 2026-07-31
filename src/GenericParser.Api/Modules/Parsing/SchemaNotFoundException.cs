namespace GenericParser.Api.Modules.Parsing;

public sealed class SchemaNotFoundException(string id, string version)
    : Exception($"Schema '{id}' version '{version}' was not found.");
