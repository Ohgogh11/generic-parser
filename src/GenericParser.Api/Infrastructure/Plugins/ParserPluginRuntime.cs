using GenericParser.Contracts.Modules;
using GenericParser.Contracts.Parsing;
using GenericParser.Contracts.Plugins;
using GenericParser.Contracts.Schemas;

namespace GenericParser.Api.Infrastructure.Plugins;

internal sealed class ParserPluginRuntime(
    ParserDescriptor descriptor,
    ParserDispatcher dispatcher,
    PluginLoadContext loadContext) : IDisposable
{
    public ParserDescriptor Descriptor { get; } = descriptor;

    public async ValueTask<ParserValidationResult> ValidateAsync(
        Conditions conditions,
        ParserSchema schema,
        CancellationToken cancellationToken)
    {
        var context = CreateContext(schema);
        return await dispatcher.ValidateAsync<TargetArtifact>(
            conditions,
            context,
            cancellationToken);
    }

    public async ValueTask<TargetArtifact> ParseAsync(
        Conditions conditions,
        ParserSchema schema,
        CancellationToken cancellationToken)
    {
        var context = CreateContext(schema);
        return await dispatcher.ParseAsync<TargetArtifact>(
            conditions,
            context,
            cancellationToken);
    }

    public void Dispose() => loadContext.Unload();

    private ParserContext CreateContext(ParserSchema schema) =>
        new(Descriptor.Id, schema, dispatcher, schema.Fields, "/conditions");
}
