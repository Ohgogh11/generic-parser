using GenericParser.Api.Infrastructure.Plugins;
using GenericParser.Api.Modules.ParserCatalog;
using GenericParser.Api.Modules.Parsing.Models;
using GenericParser.Api.Modules.Schemas;
using GenericParser.Contracts.Parsing;

namespace GenericParser.Api.Modules.Parsing;

public sealed class ParseConditionsOrchestrator(
    ISchemaProvider schemaProvider,
    ParserPluginCatalog parserCatalog,
    ILogger<ParseConditionsOrchestrator> logger)
{
    public async Task<ParseConditionsResponse> ExecuteAsync(
        ParseConditionsRequest request,
        CancellationToken cancellationToken)
    {
        var schema = await schemaProvider.GetAsync(
            request.Schema.Id,
            request.Schema.Version,
            cancellationToken) ?? throw new SchemaNotFoundException(
                request.Schema.Id,
                request.Schema.Version);

        var targets = parserCatalog.Select(request.Parsers);
        var validations = await Task.WhenAll(targets.Select(target =>
            ValidateTargetAsync(target, request, schema, cancellationToken)));

        var parseTasks = validations
            .Where(validation => validation.Result.IsValid)
            .Select(validation => ParseTargetAsync(
                validation.Target,
                validation.Result,
                request,
                schema,
                cancellationToken));

        var parsed = await Task.WhenAll(parseTasks);
        var parsedById = parsed.ToDictionary(
            item => item.Id,
            StringComparer.OrdinalIgnoreCase);

        var results = new Dictionary<string, ParserExecutionResult>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var validation in validations)
        {
            if (parsedById.TryGetValue(validation.Target.Descriptor.Id, out var parsedResult))
            {
                results[validation.Target.Descriptor.Id] = parsedResult.Result;
                continue;
            }

            results[validation.Target.Descriptor.Id] = new ParserExecutionResult(
                ParserExecutionStatus.Invalid,
                validation.Target.Descriptor.Version,
                null,
                validation.Result.Issues);
        }

        var status = GetOverallStatus(results.Values);
        return new ParseConditionsResponse(
            Guid.NewGuid(),
            request.Schema,
            status,
            results);
    }

    private async Task<ValidationOutcome> ValidateTargetAsync(
        ParserPluginRuntime target,
        ParseConditionsRequest request,
        Contracts.Schemas.ParserSchema schema,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await target.ValidateAsync(
                request.Conditions,
                schema,
                cancellationToken);
            return new ValidationOutcome(target, result);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(
                exception,
                "Parser {ParserId} failed while validating the request.",
                target.Descriptor.Id);
            return new ValidationOutcome(
                target,
                ParserValidationResult.Error(
                    "parser_validation_failed",
                    $"Parser '{target.Descriptor.Id}' failed during validation.",
                    "/conditions"));
        }
    }

    private async Task<ParseOutcome> ParseTargetAsync(
        ParserPluginRuntime target,
        ParserValidationResult validation,
        ParseConditionsRequest request,
        Contracts.Schemas.ParserSchema schema,
        CancellationToken cancellationToken)
    {
        try
        {
            var artifact = await target.ParseAsync(
                request.Conditions,
                schema,
                cancellationToken);
            return new ParseOutcome(
                target.Descriptor.Id,
                new ParserExecutionResult(
                    ParserExecutionStatus.Succeeded,
                    target.Descriptor.Version,
                    artifact,
                    validation.Issues));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(
                exception,
                "Parser {ParserId} failed while parsing the request.",
                target.Descriptor.Id);
            return new ParseOutcome(
                target.Descriptor.Id,
                new ParserExecutionResult(
                    ParserExecutionStatus.Failed,
                    target.Descriptor.Version,
                    null,
                    [new ParserIssue(
                        "parser_execution_failed",
                        $"Parser '{target.Descriptor.Id}' failed during parsing.",
                        "/conditions")]));
        }
    }

    private static ParseRequestStatus GetOverallStatus(
        IEnumerable<ParserExecutionResult> results)
    {
        var statuses = results.Select(result => result.Status).ToArray();
        if (statuses.All(status => status == ParserExecutionStatus.Succeeded))
        {
            return ParseRequestStatus.Succeeded;
        }

        if (statuses.Any(status => status == ParserExecutionStatus.Succeeded))
        {
            return ParseRequestStatus.Partial;
        }

        return statuses.Any(status => status == ParserExecutionStatus.Failed)
            ? ParseRequestStatus.Failed
            : ParseRequestStatus.Invalid;
    }

    private sealed record ValidationOutcome(
        ParserPluginRuntime Target,
        ParserValidationResult Result);

    private sealed record ParseOutcome(string Id, ParserExecutionResult Result);
}
