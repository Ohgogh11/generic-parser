using GenericParser.Api.Infrastructure.Parsing;
using GenericParser.Contracts.Modules;
using GenericParser.Contracts.Parsing;
using GenericParser.Contracts.Schemas;

namespace GenericParser.Api.Modules.ParserCatalog;

public sealed class ParserTarget
{
    public ParserTarget(
        ParserDescriptor descriptor,
        ParserService parsers)
    {
        if (!string.Equals(descriptor.Id, parsers.TargetId, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                $"Descriptor id '{descriptor.Id}' does not match parser service target " +
                $"'{parsers.TargetId}'.",
                nameof(parsers));
        }

        Descriptor = descriptor;
        Parsers = parsers;
    }

    public ParserDescriptor Descriptor { get; }

    public ParserService Parsers { get; }

    public ValueTask<ParserValidationResult> ValidateAsync(
        Conditions conditions,
        ParserSchema schema,
        CancellationToken cancellationToken)
    {
        var context = CreateContext(schema);
        return Parsers.ValidateAsync<TargetArtifact>(conditions, context, cancellationToken);
    }

    public ValueTask<TargetArtifact> ParseAsync(
        Conditions conditions,
        ParserSchema schema,
        CancellationToken cancellationToken)
    {
        var context = CreateContext(schema);
        return Parsers.ParseAsync<TargetArtifact>(conditions, context, cancellationToken);
    }

    private ParserContext CreateContext(ParserSchema schema) =>
        new(Descriptor.Id, schema, Parsers, schema.Fields, "/conditions");
}
