using GenericParser.Contracts.Schemas;

namespace GenericParser.Contracts.Parsing;

public sealed record ParserContext(
    string TargetId,
    ParserSchema Schema,
    IParserDispatcher Dispatcher,
    IReadOnlyDictionary<string, FieldDefinition> Fields,
    string Path)
{
    public ParserContext Property(string property) =>
        this with { Path = $"{Path}/{Escape(property)}" };

    public ParserContext Index(int index) =>
        this with { Path = $"{Path}/{index}" };

    public ParserContext WithFields(IReadOnlyDictionary<string, FieldDefinition> fields) =>
        this with { Fields = fields };

    private static string Escape(string segment) =>
        segment.Replace("~", "~0", StringComparison.Ordinal)
            .Replace("/", "~1", StringComparison.Ordinal);
}
