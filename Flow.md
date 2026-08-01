# Parser API Flow

This document describes how the API validates one schema-bound `Conditions` request and converts it into every selected target format.

## Startup and DI Parser Registration

`Program.cs` calls `AddElasticParsers()` and `AddSolrParsers()`. These extensions make parser composition visible at compile time and register all stateless class parsers and overrides as DI singletons.

For each target, the registration extension:

1. Registers every concrete `IClassParser<TSource, TResult>` and `IClassParserOverride<TSource, TResult>` implementation.
2. Creates one keyed `ParserService` for the target.
3. Adds the resolved parsers and overrides to that service's dictionaries.
4. Completes registration only after verifying a `Conditions -> TargetArtifact` parser exists.
5. Publishes a `ParserTarget` containing its descriptor and parser service.

`ParserTargetCatalog` receives all targets through DI and stores them in a case-insensitive dictionary. Duplicate target IDs, parser mappings, and override mappings fail during service construction. No runtime assembly scanning or parser reflection is used.

## Request Entry

The main route is:

```http
POST /api/v1/search/parse
```

`ParseConditionsRequest` contains:

- `schema`: the schema ID and version.
- `conditions`: the typed query tree.
- `parsers`: an optional list such as `["elastic", "solr"]`; omitting it selects every registered target.

`Query` and `FieldQuery` use `JsonPolymorphic` with the JSON `type` discriminator. Each concrete query overrides the enum-backed C# `Type` property; that property is ignored by JSON to avoid colliding with the discriminator. A small type-info resolver converts the abstract fallback for a missing discriminator into a `JsonException`, so missing, unknown, numeric, or context-incompatible query types fail model binding with HTTP 400 before the controller runs. Valid query values are `SubQuery`, `ContentField`, `NestedField`, `NumberField`, and `RangeField`. Terms and field definitions retain their explicit, required enum-backed types; term values are `TextTerm`, `NumberTerm`, and `RangeTerm`. Other enum inputs are strings only, so a subquery relation must be `"AND"` or `"OR"`.

Before the controller runs, `ParseConditionsRequestValidationAttribute` recursively checks target-independent structure. It rejects missing schema values, fields, relations, children, terms, and empty required collections with HTTP 400 `ValidationProblemDetails`. Errors use precise request paths such as `conditions.queryGroups[0].query.terms[0].field`.

## End-to-End Flow

```mermaid
flowchart TD
    A["POST /api/v1/search/parse"] --> B["Deserialize Conditions tree"]
    B --> V["Validate request structure"]
    V -->|"Malformed"| W["400 ValidationProblemDetails"]
    V --> C["ParseConditionsController"]
    C --> D["Load schema by ID and version"]
    D -->|"Missing"| E["404 Schema not found"]
    D --> F["Select requested parser targets"]
    F -->|"Unknown parser ID"| G["400 Unknown parser"]
    F --> H["Validate all selected targets in parallel"]
    H --> I{"Target validation passed?"}
    I -->|"No"| J["Record Invalid; skip parsing"]
    I -->|"Yes"| K["Parse valid targets in parallel"]
    J --> L["Aggregate per-target results"]
    K --> L
    L --> M["200 ParseConditionsResponse"]
```

## Schema Resolution and Target Selection

`FileSchemaProvider` first checks its in-memory cache. On a cache miss, it reads `Schemas/*.json` and caches schemas by `(id, version)`. A schema defines:

- Each logical field's type.
- Target-specific physical field names.
- Field behavior such as content `matchMode`.
- Nested child-field scopes.
- Optional target-specific override keys and options.

A missing schema becomes HTTP 404. Parser IDs are matched case-insensitively; an unknown requested ID becomes HTTP 400.

## Validation Phase

`ParseConditionsOrchestrator` validates all selected targets concurrently with `Task.WhenAll`. Each `ParserTarget` creates a `ParserContext` containing the target ID, schema, active field scope, `ParserService`, and the current JSON path.

`ParserService` selects a class parser from its dictionary using the exact runtime source and requested result types. Validation then proceeds recursively:

```text
ConditionsParser
  -> QueryGroupParser
     -> SubQueryParser or FieldParser
        -> child Query parsers or TermParsers
```

Each class parser owns validation for its model. Field parsers check the logical field, schema type, target mapping, and terms. `NestedFieldParser` replaces the active schema scope with the nested definition's child fields. Sibling query groups, subquery children, nested children, and terms are also validated concurrently.

Issues include a code, message, severity, and JSON-pointer-like path such as `/conditions/queryGroups/0/query/terms/1`. A target is valid when it has no `Error` issues; warnings do not prevent parsing.

## Field Override Pipeline

For a `FieldQuery`, `ParserService` reads the current target mapping from the schema. Configured overrides wrap the normal field parser for both validation and parsing:

```text
first schema override -> next override -> normal field parser
```

An override may call `next` to extend normal behavior or return its own result to replace it. Only explicitly DI-registered keys can execute; schemas cannot provide CLR class or method names. Current examples include Elasticsearch's `content.analyzer` and Solr's `content.boost`.

## Parse Phase

Only targets that passed validation are parsed. Those targets run concurrently, and their class parsers recursively dispatch the same tree:

- `ConditionsParser` combines `QueryGroup` results with OR.
- `QueryGroupParser` forwards its contained `Query`.
- `SubQueryParser` combines children using the requested AND/OR relation.
- `NestedFieldParser` combines child field queries with AND and applies the target hierarchy. Elasticsearch supports nested queries; Solr currently rejects them during validation.
- Field parsers resolve physical field mappings and dispatch their strongly typed terms.
- Term parsers convert primitive values into target-specific nodes.
- Configured overrides decorate the parsed field result.

The target root parser returns a `TargetArtifact` containing a media type and `JsonNode`. Elasticsearch returns a `{ "query": ... }` document, while Solr returns `{ "q": ... }`.

## Response and Failure Handling

Every selected parser receives a `ParserExecutionResult`:

| Status | Meaning |
| --- | --- |
| `Succeeded` | Validation passed and a target artifact was produced. |
| `Invalid` | Validation contained an error; parsing was skipped. |
| `Failed` | Validation passed, but parsing threw an exception. |

Validation and parse exceptions are logged and isolated to their target, so another target may still succeed. Request cancellation is allowed to propagate.

The overall response status is `Succeeded` when all parsers succeed, `Partial` when at least one succeeds, `Failed` when none succeeds and at least one parse failed, or `Invalid` when every selected parser failed validation. Completed orchestration returns HTTP 200 with a generated request ID, schema reference, overall status, and a result dictionary keyed by parser ID.

## Important Files

- `src/GenericParser.Api/Controllers/ParseConditionsController.cs`
- `src/GenericParser.Api/Modules/Parsing/ParseConditionsOrchestrator.cs`
- `src/GenericParser.Api/Modules/Schemas/FileSchemaProvider.cs`
- `src/GenericParser.Api/Modules/Parsing/Validation/`
- `src/GenericParser.Api/Modules/ParserCatalog/ParserTargetCatalog.cs`
- `src/GenericParser.Api/Modules/ParserCatalog/DependencyInjection/`
- `src/GenericParser.Api/Infrastructure/Parsing/ParserService.cs`
- `src/GenericParser.Contracts/Parsing/`
- `src/GenericParser.Parsers.Elastic/Parsers/`
- `src/GenericParser.Parsers.Solr/Parsers/`
