# Repository Guidelines

## Project Structure & Module Organization

The solution is organized under `src/` and `tests/`:

- `src/GenericParser.Contracts/` defines query models, field schemas, and plugin interfaces shared by every project.
- `src/GenericParser.Api/Controllers/` contains only HTTP controllers. Keep request models, orchestration, schema providers, and the parser catalog under their related feature in `Modules/`; reflection code belongs in `Infrastructure/Plugins/`. Editable schemas live in `Schemas/`.
- `src/GenericParser.Parsers.Elastic/` and `src/GenericParser.Parsers.Solr/` are independently loaded parser plugins. Keep class parsers in `Parsers/`, grouped into `FieldParsers/` and `TermParsers/`; keep field-specific behavior in `Overrides/`.
- `tests/GenericParser.Tests/` contains end-to-end and contract tests.

## Build, Test, and Development Commands

Run commands from the repository root:

```powershell
dotnet restore GenericParser.slnx
dotnet build GenericParser.slnx --no-restore
dotnet test GenericParser.slnx --no-build --no-restore
dotnet format GenericParser.slnx --verify-no-changes
dotnet run --project src/GenericParser.Api
```

The development API runs at `http://localhost:5067`; `/` redirects to Scalar, and `/openapi/v1.json` exposes OpenAPI. Use `GenericParser.Api.http` for sample requests.

## Coding Style & Naming Conventions

Use four-space indentation, nullable reference types, implicit usings, and file-scoped namespaces. Public types and members use `PascalCase`; locals and parameters use `camelCase`; interfaces begin with `I`. Name parser implementations after their input type (`ConditionsParser`, `ContentFieldParser`) and name tests by behavior, such as `Parse_ReturnsEveryValidTarget`. Run `dotnet format` before submitting changes.

## Testing Guidelines

Tests use xUnit. Add focused tests when changing polymorphic JSON, schema validation, plugin discovery, overrides, or target output. Recursive snapshots live under `Snapshots/Cases/<category>/<case>/`; each case requires a complete request in `condition.json` and expected normalized output in `result.json`. Run them with `dotnet test GenericParser.slnx --filter FullyQualifiedName~ParserSnapshotTests`. Set `UPDATE_SNAPSHOTS=1` only for reviewed, intentional output changes. No fixed coverage threshold is configured.

## Commit & Pull Request Guidelines

The repository has no established commit history yet. Use short, imperative commit subjects, optionally scoped, for example `api: expose parser catalog`. Keep commits focused. Pull requests should explain the behavior change, identify affected parsers or schemas, link relevant issues, and include test results. Add request/response examples for API changes and screenshots when the Scalar experience changes visually.

## Security & Configuration

Treat plugin DLLs as trusted code: do not load user-supplied assemblies or CLR type names from schemas. Validate schema changes and never commit secrets or environment-specific credentials.
