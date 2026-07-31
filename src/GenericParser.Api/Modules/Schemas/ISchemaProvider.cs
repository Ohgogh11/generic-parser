using GenericParser.Contracts.Schemas;

namespace GenericParser.Api.Modules.Schemas;

public interface ISchemaProvider
{
    ValueTask<ParserSchema?> GetAsync(
        string id,
        string version,
        CancellationToken cancellationToken);
}
