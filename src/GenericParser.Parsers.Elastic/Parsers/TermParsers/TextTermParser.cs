using GenericParser.Contracts.Modules.Terms;
using GenericParser.Contracts.Parsing;
using GenericParser.Parsers.Elastic.TargetModel;

namespace GenericParser.Parsers.Elastic.Parsers.TermParsers;

public sealed class TextTermParser : IClassParser<TextTerm, ElasticTextValue>
{
    public ValueTask<ParserValidationResult> ValidateAsync(
        TextTerm source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return ValueTask.FromResult(string.IsNullOrWhiteSpace(source.Value)
            ? ParserValidationResult.Error(
                "text_term_empty",
                "A text term value cannot be empty.",
                context.Property("value").Path)
            : ParserValidationResult.Valid);
    }

    public ValueTask<ElasticTextValue> ParseAsync(
        TextTerm source,
        ParserContext context,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(new ElasticTextValue(source.Value));
    }
}
