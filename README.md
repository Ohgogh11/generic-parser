# Generic Parser

Generic Parser is a .NET 10 API that validates one schema-bound `Conditions` tree and translates it into every compatible query format. Target formats are trusted DLL plugins discovered at startup; the API has no compile-time dependency on their implementations.

## Projects

- `GenericParser.Contracts` contains the Conditions/query/term model, schema model, and parser interfaces.
- `GenericParser.Api/Controllers` contains only HTTP controllers. Its `Modules` directory groups parsing models and orchestration, schema providers, and the parser catalog; `Infrastructure/Plugins` owns reflection-based plugin loading and dispatch.
- `GenericParser.Parsers.Elastic` and `GenericParser.Parsers.Solr` contain target-specific class parsers, field parsers, term parsers, output models, and overrides.
- `GenericParser.Tests` covers polymorphic input, multi-target parsing, overrides, validation, and recursive JSON snapshots.

Each target DLL exposes one parser per domain class, such as `ConditionsParser`, `SubQueryParser`, `ContentFieldParser`, and `TextTermParser`. Reflection registers these implementations once at startup. A request first validates against every selected target concurrently, then parses only valid targets concurrently.

## Run locally

```powershell
dotnet restore GenericParser.slnx
dotnet build GenericParser.slnx
dotnet test GenericParser.slnx --no-build
dotnet run --project src/GenericParser.Api
```

In development, open `http://localhost:5067/` for the Scalar API reference. The generated OpenAPI document is available at `http://localhost:5067/openapi/v1.json`.

Use `src/GenericParser.Api/GenericParser.Api.http` for sample schema and parse requests. The main endpoint is:

```text
POST /api/v1/search/parse
```

The sample field schema is `src/GenericParser.Api/Schemas/catalog.json`. Match behavior belongs to the schema, while requests contain only the query type, logical field, and terms.

## Field behavior

- `SubQuery.relation` is a string-only enum: use `"AND"` or `"OR"`. Numeric enum values are rejected by the API.
- `Content` queries use text terms and the schema-defined match mode.
- `Number` queries match one or more exact decimal values. Multiple values and physical field mappings are OR-combined.
- `Range` queries target a schema field whose type is `Number`. Each range term accepts nullable `lower`/`upper` bounds plus `includeLower`/`includeUpper`; multiple ranges are OR-combined.
- `Nested` queries contain child field queries that are scoped to the nested schema definition and always AND-combined. Elasticsearch emits a single mapped `nested` path; Solr currently reports this query type as unsupported.

## Snapshot tests

Snapshot cases are discovered recursively under `tests/GenericParser.Tests/Snapshots/Cases`. Every case directory must contain a complete parse request in `condition.json` and the normalized response in `result.json`. The generated request ID is intentionally excluded.

```powershell
dotnet test GenericParser.slnx --filter FullyQualifiedName~ParserSnapshotTests
$env:UPDATE_SNAPSHOTS = '1'
dotnet test GenericParser.slnx --filter FullyQualifiedName~ParserSnapshotTests
```

Only use update mode when an output change has been reviewed and is intentional.

## Adding a parser plugin

Create a .NET class library referencing `GenericParser.Contracts`, implement one `IParserModule`, and add reflection-discoverable `IClassParser<TSource,TResult>` classes under `Parsers/`. Put field- or target-specific behavior under `Overrides/` using `IClassParserOverride<TSource,TResult>`. Override keys are configured in the field schema and must be registered by the selected plugin; schemas cannot name arbitrary CLR types or methods.
