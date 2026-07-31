using GenericParser.Contracts.Parsing;

namespace GenericParser.Api.Infrastructure.Plugins;

internal interface IParserInvoker
{
    Type SourceType { get; }

    Type ResultType { get; }

    ValueTask<ParserValidationResult> ValidateAsync(
        object source,
        ParserContext context,
        CancellationToken cancellationToken);

    ValueTask<object> ParseAsync(
        object source,
        ParserContext context,
        CancellationToken cancellationToken);
}
