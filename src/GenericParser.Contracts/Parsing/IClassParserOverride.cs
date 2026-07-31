using System.Text.Json;

namespace GenericParser.Contracts.Parsing;

public delegate ValueTask<ParserValidationResult> ParserValidationNext<TSource>(
    TSource source,
    ParserContext context,
    CancellationToken cancellationToken);

public delegate ValueTask<TResult> ParserParseNext<TSource, TResult>(
    TSource source,
    ParserContext context,
    CancellationToken cancellationToken);

public interface IClassParserOverride<TSource, TResult>
{
    string Key { get; }

    ValueTask<ParserValidationResult> ValidateAsync(
        TSource source,
        ParserContext context,
        JsonElement? options,
        ParserValidationNext<TSource> next,
        CancellationToken cancellationToken);

    ValueTask<TResult> ParseAsync(
        TSource source,
        ParserContext context,
        JsonElement? options,
        ParserParseNext<TSource, TResult> next,
        CancellationToken cancellationToken);
}
