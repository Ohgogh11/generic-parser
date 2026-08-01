using GenericParser.Api.Modules.ParserCatalog;
using GenericParser.Api.Modules.Parsing;
using GenericParser.Api.Modules.Parsing.Models;
using GenericParser.Api.Modules.Parsing.Validation;
using Microsoft.AspNetCore.Mvc;

namespace GenericParser.Api.Controllers;

[ApiController]
[Route("api/v1/search")]
[ParseConditionsRequestValidation]
public sealed class ParseConditionsController(
    ParseConditionsOrchestrator orchestrator) : ControllerBase
{
    [HttpPost("parse")]
    [ProducesResponseType<ParseConditionsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ParseConditionsResponse>> Parse(
        ParseConditionsRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await orchestrator.ExecuteAsync(request, cancellationToken));
        }
        catch (SchemaNotFoundException exception)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Schema not found",
                Detail = exception.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
        catch (UnknownParserException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Unknown parser",
                Detail = exception.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
    }
}
