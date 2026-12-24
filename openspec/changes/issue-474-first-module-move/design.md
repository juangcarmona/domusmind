# Design

<!-- pdac-scope: none reason="Engineering design for ADR-0023 and ADR-0026; product behaviour is unchanged." -->

## Context

Languages today: `Features/Languages/GetSupportedLanguages` (query and handler), the port `ISupportedLanguageReader` in `Application/Abstractions/Languages`, `Infrastructure/Languages` (entity, reader, seed), the EF configuration, `DbSet<SupportedLanguage>` on `DomusMindDbContext`, `LanguagesController`, and DI lines in two places. Family handlers call the reader.

## Decisions

- Projects: `src/backend/DomusMind.Modules.Languages` (internal code, references ASP.NET Core for the endpoint and EF Core/Npgsql for persistence) and `src/backend/DomusMind.Modules.Languages.Contracts` (public `ISupportedLanguageReader`, `SupportedLanguageItem`, `SupportedLanguagesResponse`). Family and the Api reference only the Contracts assembly (DMARCH002). `DomusMind.Api` references the module for composition only, through one public `LanguagesModule` class with `AddLanguagesModule(...)`, `MigrateLanguagesAsync(...)` and `MapLanguagesEndpoints(...)`.
- `SupportedLanguagesResponse` and `SupportedLanguageItem` move to the module Contracts assembly. Their JSON shape is the contract with the web app, not the .NET namespace; a test serializes the response and compares it with the current shape. The duplicate application-layer item type is removed.
- Use case file `GetSupportedLanguages.cs`: static class holding `MapEndpoint`, nested `internal sealed record Query : IQuery<SupportedLanguagesResponse>` and `internal sealed class Handler`. No validator: the query has no input. The endpoint dispatches through `IQueryDispatcher`, so the ADR-0025 chain still wraps it. `AllowAnonymous`, `.WithTags("Languages")`, `.Produces<SupportedLanguagesResponse>(200)`.
- `LanguagesDbContext`: default schema `languages`; `UseNpgsql(cs, o => o.MigrationsHistoryTable("__ef_migrations_history", "languages"))`. Reader and seed use it, not `DomusMindDbContext`. A design-time factory supports `dotnet ef`.
- Data move. Migration `MoveSupportedLanguagesToLanguagesSchema` in the module: Up runs `CREATE SCHEMA IF NOT EXISTS languages` then moves the table with `ALTER TABLE IF EXISTS public.supported_languages SET SCHEMA languages`; the index and primary key move with it. If the table does not exist (cannot happen after core migrations, but is safe) it creates it. Down moves the table back to `public`. Rows are never copied, so the move is atomic in one transaction and keeps every row.
- Core context: `SupportedLanguage` and its configuration leave `DomusMindDbContext`. The scaffolded core migration would drop the table; its Up and Down are replaced by empty bodies with a comment, and the snapshot is regenerated. Order at startup: core migrations first (a fresh database creates `public.supported_languages`), then the module migration moves it. Rolling back: run the module Down first, then restore the previous release; the older core model still finds `public.supported_languages`.
- Startup in `Program.cs`: migrate core, migrate Languages, seed Languages (replaces `LanguageSeedService.SeedAsync` against the core context).
- Tests. Application: handler returns active ordered items from a fake reader. Api.Tests (Testcontainers PostgreSQL, or `DOMUSMIND_TEST_POSTGRES` when set; throwaway database per test): migrate core to the last previous migration, insert synthetic rows (several languages, one inactive, one default) into `public`, migrate the module, assert same rows in `languages`, none in `public`, history table in `languages`; run Down and assert the rows are back; seed is idempotent. Api: a request to `/api/languages` anonymous returns 200 and the same JSON shape, and the OpenAPI document keeps the path, verb and response schema name. Architecture: schema test now has a module to check; baseline file no longer lists Languages; a fixture or test proves the module compiles clean under DMARCH001, 002, 003, 005, 006.
- Not done: no change to the analyzers, no weakening of rules, no suppressions. If a rule fires on the new module it is fixed in the module.

## Risks and trade-offs

- A hand-edited core migration is fragile. Mitigation: the PostgreSQL test runs the whole chain (core then module) on an empty database and on one with synthetic data, and compares the model snapshot to the configuration (`HasPendingModelChanges` is false).
- OpenAPI drift when controllers become Minimal API (tag, operation id, schema names). Mitigation: capture the OpenAPI JSON for `/api/languages` before the change and assert equality of path, verb, status codes and schema after.
- Web app unaffected: same URL and JSON.

## Migration plan

1. Backup the core database. 2. Deploy the release (core migrations, then the module migration, in one startup). 3. Verify `languages.supported_languages` row count equals the pre-move count. 4. Way back: run the module Down (or restore the backup) and redeploy the previous release. The production copy rehearsal is an operator step, outside this repository.
