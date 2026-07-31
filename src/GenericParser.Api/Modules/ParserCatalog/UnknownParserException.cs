namespace GenericParser.Api.Modules.ParserCatalog;

public sealed class UnknownParserException(IReadOnlyList<string> parserIds)
    : Exception($"Unknown parser ids: {string.Join(", ", parserIds)}")
{
    public IReadOnlyList<string> ParserIds { get; } = parserIds;
}
