using System.Text.Json;
using GenericParser.Contracts.Parsing;

namespace GenericParser.Api.Infrastructure.Plugins;

internal delegate ValueTask<ParserValidationResult> UntypedValidationNext(
    object source,
    ParserContext context,
    CancellationToken cancellationToken);

internal delegate ValueTask<object> UntypedParseNext(
    object source,
    ParserContext context,
    CancellationToken cancellationToken);

internal interface IOverrideInvoker
{
    string Key { get; }

    Type SourceType { get; }

    Type ResultType { get; }

    ValueTask<ParserValidationResult> ValidateAsync(
        object source,
        ParserContext context,
        JsonElement? options,
        UntypedValidationNext next,
        CancellationToken cancellationToken);

    ValueTask<object> ParseAsync(
        object source,
        ParserContext context,
        JsonElement? options,
        UntypedParseNext next,
        CancellationToken cancellationToken);
}
