using GenericParser.Api.Modules.Schemas;
using GenericParser.Contracts.Schemas;
using Microsoft.AspNetCore.Mvc;

namespace GenericParser.Api.Controllers;

[ApiController]
[Route("api/v1/schemas")]
public sealed class SchemasController(ISchemaProvider schemaProvider) : ControllerBase
{
    [HttpGet("{id}/versions/{version}")]
    [ProducesResponseType<ParserSchema>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ParserSchema>> Get(
        string id,
        string version,
        CancellationToken cancellationToken)
    {
        var schema = await schemaProvider.GetAsync(id, version, cancellationToken);
        return schema is null ? NotFound() : Ok(schema);
    }
}
