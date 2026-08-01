using System.Text.Json;
using GenericParser.Api.Modules.Parsing.Models;
using GenericParser.Api.Modules.Parsing.Validation;
using GenericParser.Contracts.Modules;
using GenericParser.Contracts.Modules.Queries;
using GenericParser.Contracts.Modules.Queries.FieldQueries;
using GenericParser.Contracts.Modules.Terms;
using GenericParser.Contracts.Schemas;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;

namespace GenericParser.Tests.Api;

public sealed class ParseConditionsRequestValidationTests
{
    [Fact]
    public void Filter_ReportsExactPathForMissingNestedChildField()
    {
        const string json = """
            {
              "schema": { "id": "catalog", "version": "1.0" },
              "conditions": {
                "queryGroups": [
                  {
                    "query": {
                      "type": "NestedField",
                      "field": "comments",
                      "terms": [
                        {
                          "type": "ContentField",
                          "terms": [{ "type": "TextTerm", "value": "alice" }]
                        }
                      ]
                    }
                  }
                ]
              }
            }
            """;
        var request = JsonSerializer.Deserialize<ParseConditionsRequest>(
            json,
            new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                AllowOutOfOrderMetadataProperties = true
            });
        Assert.NotNull(request);
        var context = CreateContext(request);

        new ParseConditionsRequestValidationAttribute().OnActionExecuting(context);

        const string expectedPath =
            "conditions.queryGroups[0].query.terms[0].field";
        Assert.True(context.ModelState.TryGetValue(expectedPath, out var entry));
        Assert.Equal(
            "The field property is required.",
            Assert.Single(entry!.Errors).ErrorMessage);
    }

    [Fact]
    public void Filter_ReportsEveryMalformedBranchUsingJsonPaths()
    {
        var request = CreateRequest(new SubQuery(
            default,
            [
                new ContentField("description", []),
                new NumberField("price", [new NumberTerm(null)]),
                new ContentField("title", [new TextTerm("   ")])
            ]));
        var context = CreateContext(request);

        new ParseConditionsRequestValidationAttribute().OnActionExecuting(context);

        Assert.Contains(
            "conditions.queryGroups[0].query.relation",
            context.ModelState);
        Assert.Contains(
            "conditions.queryGroups[0].query.queries[0].terms",
            context.ModelState);
        Assert.Contains(
            "conditions.queryGroups[0].query.queries[1].terms[0].value",
            context.ModelState);
        Assert.Contains(
            "conditions.queryGroups[0].query.queries[2].terms[0].value",
            context.ModelState);
    }

    [Fact]
    public void Validator_TreatsEmptyConditionsAsMalformedRequestStructure()
    {
        var request = new ParseConditionsRequest(
            new SchemaReference("catalog", "1.0"),
            new Conditions([]));

        var errors = ParseConditionsRequestValidator.Validate(request);

        var error = Assert.Single(errors);
        Assert.Equal("conditions.queryGroups", error.Path);
        Assert.Contains("at least one item", error.Message);
    }

    [Fact]
    public void Validator_AcceptsStructurallyCompleteRequest()
    {
        var request = CreateRequest(new SubQuery(
            QueryRelation.And,
            [
                new ContentField(
                    "description",
                    [new TextTerm("waterproof")]),
                new RangeField(
                    "price",
                    [new RangeTerm(Lower: 10m)])
            ]));

        var errors = ParseConditionsRequestValidator.Validate(request);

        Assert.Empty(errors);
    }

    private static ParseConditionsRequest CreateRequest(Query query) =>
        new(
            new SchemaReference("catalog", "1.0"),
            new Conditions([new QueryGroup(query)]));

    private static ActionExecutingContext CreateContext(
        ParseConditionsRequest request)
    {
        var actionContext = new ActionContext(
            new DefaultHttpContext(),
            new RouteData(),
            new ActionDescriptor(),
            new ModelStateDictionary());

        return new ActionExecutingContext(
            actionContext,
            [],
            new Dictionary<string, object?> { ["request"] = request },
            new object());
    }
}
