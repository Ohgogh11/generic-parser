# Generic Parser

Generic Parser is a .NET 10 API that validates one schema-bound `Conditions` tree and translates it into every compatible query format. Elasticsearch and Solr are built-in targets registered explicitly through dependency injection.

## Projects

- `GenericParser.Contracts` contains the Conditions/query/term model, schema model, and parser interfaces.
- `GenericParser.Api/Controllers` contains only HTTP controllers. Its `Modules` directory groups request validation, parsing orchestration, schema providers, target registration, and the parser catalog; `Infrastructure/Parsing` owns dictionary-based dispatch.
- `GenericParser.Parsers.Elastic` and `GenericParser.Parsers.Solr` contain target-specific class parsers, field parsers, term parsers, output models, and overrides.
- `GenericParser.Tests` covers polymorphic input, multi-target parsing, overrides, validation, and recursive JSON snapshots.

Each target provides one parser per domain class, such as `ConditionsParser`, `SubQueryParser`, `ContentFieldParser`, and `TextTermParser`. DI registers these stateless parsers as singletons in a target-specific `ParserService`. A request is structurally validated first, then validated against every selected target concurrently; only valid targets are parsed.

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

The sample field schema is `src/GenericParser.Api/Schemas/catalog.json`. Match behavior belongs to the schema, while requests contain only the query type, logical field, and terms. Every concrete query overrides the enum-backed C# `Type` property, while `JsonPolymorphic` writes and reads the corresponding JSON `type` discriminator. Terms and schema field definitions also expose enum-backed types. Use documented values such as `ContentField`, `TextTerm`, and `NumberField`; missing, unknown, or numeric values are rejected during request binding.

## Field behavior

- `SubQuery.relation` is a string-only enum: use `"AND"` or `"OR"`. Numeric enum values are rejected by the API.
- `ContentField` queries use `TextTerm` values and the schema-defined match mode.
- `NumberField` queries match one or more exact decimal values. Multiple values and physical field mappings are OR-combined.
- `RangeField` queries target a schema field whose type is `NumberField`. Each range term accepts nullable `lower`/`upper` bounds plus `includeLower`/`includeUpper`; multiple ranges are OR-combined.
- `NestedField` queries contain child field queries that are scoped to the nested schema definition and always AND-combined. Elasticsearch emits a single mapped `nested` path; Solr currently reports this query type as unsupported.

## Snapshot tests

Snapshot cases are discovered recursively under `tests/GenericParser.Tests/Snapshots/Cases`. Every case directory must contain a complete parse request in `condition.json` and the normalized response in `result.json`. The generated request ID is intentionally excluded.

```powershell
dotnet test GenericParser.slnx --filter FullyQualifiedName~ParserSnapshotTests
$env:UPDATE_SNAPSHOTS = '1'
dotnet test GenericParser.slnx --filter FullyQualifiedName~ParserSnapshotTests
```

Only use update mode when an output change has been reviewed and is intentional.

## Adding a parser target

Add `IClassParser<TSource,TResult>` implementations under the target project's `Parsers/` folders and field-specific behavior under `Overrides/`. Register every class parser and override explicitly as a singleton in a target-specific `IServiceCollection` extension, create its `ParserTarget`, and call that extension from `Program.cs`. Override keys remain schema-configurable, but they must match an explicitly registered `IClassParserOverride<TSource,TResult>`; schemas cannot name arbitrary CLR types or methods.
