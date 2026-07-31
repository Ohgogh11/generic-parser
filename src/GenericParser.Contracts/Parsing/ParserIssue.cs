namespace GenericParser.Contracts.Parsing;

public sealed record ParserIssue(
    string Code,
    string Message,
    string Path,
    IssueSeverity Severity = IssueSeverity.Error);
