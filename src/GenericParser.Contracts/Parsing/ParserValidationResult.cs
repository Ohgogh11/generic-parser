namespace GenericParser.Contracts.Parsing;

public sealed record ParserValidationResult(IReadOnlyList<ParserIssue> Issues)
{
    public static ParserValidationResult Valid { get; } = new(Array.Empty<ParserIssue>());

    public bool IsValid => Issues.All(issue => issue.Severity != IssueSeverity.Error);

    public static ParserValidationResult Error(string code, string message, string path) =>
        new([new ParserIssue(code, message, path)]);

    public static ParserValidationResult Combine(
        IEnumerable<ParserValidationResult> results) =>
        new(results.SelectMany(result => result.Issues).ToArray());

    public ParserValidationResult Add(ParserIssue issue) =>
        new(Issues.Append(issue).ToArray());
}
