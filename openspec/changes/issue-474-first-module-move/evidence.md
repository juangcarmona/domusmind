# Evidence: issue 474, first module move (Languages)

All commands ran in the worktree on branch `claude/epic-442-first-module` with `-m:1 --disable-build-servers -nodeReuse:false` and
`DOMUSMIND_TEST_POSTGRES='Host=127.0.0.1;Port=55447;Database=postgres;Username=postgres'` (local pgvector container).

## Commands and results

| Command | Result |
| --- | --- |
| `dotnet build DomusMind.slnx --configuration Release --no-incremental` | 0 errors, 18 warnings (also after stage fix 1) |
| `dotnet test DomusMind.slnx` | Api 211, Application 563, Analyzers 34, Architecture 34 (1 skipped), Domain 257, Infrastructure 409 (10 skipped): 0 failed |
| `scripts/check-broken-architecture-fixture.sh` | passes: DMARCH001/003/005/006, DMARCH004 and DMARCH002 fixtures fail as expected |
| `scripts/check-module-baseline-only-shrinks.sh` | cannot compare: `architecture/modules-not-yet-moved.txt` does not exist on `origin/main`. Manual diff against `claude/epic-442-decorator-chain`: only `Languages` removed |
| `prodshape validate` | exit 0 (4 pre-existing PRODUCT111 draft warnings) |
| `prodshape citations verify --provider openspec` | 942 current, 0 stale |
| `prodshape citations verify docs/architecture` | 182 current, 0 stale |
| `arcshape validate --links --citations` | exit 0 |

Slice 4 Red: `ModuleDocumentationTests` failed 5 of 5 on the old docs (commit 748e07bc); Green: 34 passed in the architecture project.

## Build warnings

18 against the baseline of 18 from #473: no new warning. All 18 are NU1902/NU1903 package advisories (MessagePack, Aspire.Hosting, Aspire.Hosting.AppHost, YamlDotNet) and ASPIRE004 on AppHost and Deployment; none comes from the Languages module or an analyzer.

## Skipped tests

Architecture: the removal-ledger reconciliation test (waits for the ADR-0027 ledger). Infrastructure: 10 live or integration tests that need external services or credentials (Keycloak, Telegram, Yaker, document indexing); none touch the Languages move. The Languages PostgreSQL migration tests (`LanguagesMigrationPostgreSqlTests`) ran, not skipped, in the Api project.

## Doc claims checked against the code

| Claim | Evidence |
| --- | --- |
| `DomusMind.Modules.Languages` and `.Contracts` exist; Contracts holds `ISupportedLanguageReader`, `SupportedLanguageItem`, `SupportedLanguagesResponse` | `src/backend` folders; `LanguagesModuleTests` |
| Schema `languages`, own `LanguagesDbContext`, history table in `languages` | `LanguagesPersistence.cs`; `LanguagesMigrationPostgreSqlTests` |
| Move is `ALTER TABLE ... SET SCHEMA`, Down moves back | the migration file |
| Startup order core migrate, Languages migrate, Languages seed | `Program.cs` lines 135 to 145 |
| One-file endpoint, `AllowAnonymous`, path and models unchanged | `GetSupportedLanguages.cs`; Api endpoint and OpenAPI tests |
| Rules 001 to 003, 005, 006 run on the module with no suppression | clean Release build; `architecture/suppressions.md` is empty |
| Twelve modules remain unmoved | `architecture/modules-not-yet-moved.txt`; `ModuleBaselineTests`, `ModuleDocumentationTests` |
| Module domain-folder rule has no subject | the module has no `Domain` folder |
| Migration tests run on a Testcontainers PostgreSQL server (pgvector), or on `DOMUSMIND_TEST_POSTGRES` when set; never skipped | `PostgreSqlServer.cs`; Api.Tests references `Testcontainers.PostgreSql` 4.17.0 |
| Handler and command counts (173, 187) predate the move | not re-counted; stated as "about one lower each" |

## Open gaps

- Real-data copy is an operator step (section 11): back up, start once, compare `languages.supported_languages` with the backup.
- The `PostgreSqlServer` test helper lives in the Languages test folder until a shared test project exists (section 11).
- Module boundary: the module references all of `DomusMind.Application` for the messaging interfaces; a source-level architecture test guards core persistence, features, domain and shared contracts, and a messaging-abstractions assembly is planned (section 11).
- ADR-0025 transaction decorator is not built; Languages needs none (section 11).
- Handlers outside Languages are not migrated to validators and one-file use cases; twelve modules remain: Auth, Calendar, Chats, Documents, Family, HouseholdAssets, Inbox, Lists, MealPlanning, Responsibilities, Setup, Tasks.
- The module domain-folder framework rule has no subject until a module has a `Domain` folder.
- The baseline-shrinks script cannot compare until the baseline file is on `origin/main`.
- The ADR-0027 removal-ledger test stays skipped.

## Re-run before the stage fix (81408610)

Same commands as the table above, re-run for this evidence pass: build 0 errors, 18 warnings (same baseline); tests 0 failed, Api 211 (Languages PostgreSQL tests included, 0 skipped), Application 563, Analyzers 34, Architecture 34 passed and 1 skipped, Domain 257, Infrastructure 409 passed and 10 skipped (external services); fixture script exit 0; ProductShape validate 0 errors and 4 PRODUCT111 warnings; citations openspec 942 current, docs/architecture 182 current; arcshape validate exit 0.

## Completeness checklist (issue 474, first module only)

| Item | Status | Citation |
| --- | --- | --- |
| Assembly `DomusMind.Modules.Languages` with own `.Contracts` (Contracts used by Family) | covered | `src/backend/DomusMind.Modules.Languages/DomusMind.Modules.Languages.csproj`; `src/backend/DomusMind.Modules.Languages.Contracts/ISupportedLanguageReader.cs:4`; `CreateFamilyCommandHandler.cs:17` |
| One-file Minimal API use case, anonymous, same path and tag | covered | `src/backend/DomusMind.Modules.Languages/GetSupportedLanguages.cs:14-18` (`/api/languages`, `AllowAnonymous`, `Produces<SupportedLanguagesResponse>`) |
| Controller removed, Application feature removed | covered | no `Languages*` file in `src/backend/DomusMind.Api/Controllers`; `ApplicationServices.cs` line removed (diff) |
| Own schema `languages` and own DbContext | covered | `src/backend/DomusMind.Modules.Languages/Persistence/LanguagesDbContext.cs`; `Persistence/Migrations/20261224021401_MoveSupportedLanguagesIntoTheModuleSchema.cs` |
| Migration tested with synthetic data | covered, in Testcontainers | `tests/backend/DomusMind.Api.Tests/Languages/LanguagesMigrationPostgreSqlTests.cs:115-195` |
| Rollback tested | covered | `LanguagesMigrationPostgreSqlTests.cs:149` (`Down_moves_the_table_and_its_rows_back_to_public`) |
| Startup order core, module, seed | covered | `src/backend/DomusMind.Api/Program.cs:133-145` |
| Module-level analyzer rules active on the module | covered by naming; analyzers scope on `DomusMind.Modules.` | `src/backend/DomusMind.ArchitectureAnalyzers/TypeFacts.cs:10-16`; `architecture/suppressions.md` (815 bytes, no suppression for Languages) |
| Reads of other modules replaced by contracts | covered for Languages; Family reads only `ISupportedLanguageReader` | grep: no `SupportedLanguage` type outside the module except Contracts |
| Other modules left for later PRs and listed | covered | `architecture/modules-not-yet-moved.txt` (12 names, `Languages` removed) |
| Real-data copy with a database backup | operator step, recorded | section 11 of docs/architecture; Open gaps below |
| Testcontainers for the migration tests (ticket focus) | covered (stage fix 1) | `tests/backend/DomusMind.Api.Tests/Languages/PostgreSqlServer.cs`; 11 Languages tests passed with `DOMUSMIND_TEST_POSTGRES` unset (container started by the test run) |
| ADR-0023 / ADR-0026 obligations for this module | covered | Languages is a `DomusMind.Modules.*` assembly with own schema; one-file endpoint (ADR-0026) |
| ADR-0025 transaction decorator | not needed by Languages (read-only query); open for later modules | docs/architecture section 11 |
| Clean build, zero new warnings | covered (18 = 18) | build log |
| PostgreSQL-gated tests run, not skipped | covered for Languages (Api 211, 0 skipped) | test log |
| Doc claims checked against code | covered | table above |

## Stage fix round 1

Review findings and what changed:

- Testcontainers: `Testcontainers.PostgreSql` 4.17.0 in `DomusMind.Api.Tests`; `PostgreSqlServer` starts a `pgvector/pgvector:pg17` container once per run, or uses `DOMUSMIND_TEST_POSTGRES` when set. The skip attribute is gone. Run with the variable unset: 11 Languages tests passed, 0 skipped.
- OpenAPI: the "unchanged" claim is reworded in the proposal. Path, verb, tag, schema names and properties are unchanged; the documented 200 content types narrow from `text/plain, application/json, text/json` to `application/json`. `OpenApi_keeps_path_verb_tag_and_schema_names` now asserts the content type and the schema properties of both schemas.
- Completion log: `RequestLogging.NameOf` names a nested request with its declaring type. The real run now logs `Request GetSupportedLanguages.Query completed: success`. Unit test `A_nested_request_is_logged_with_its_declaring_use_case`.
- Module boundary: recorded as a gap in section 11 with a planned messaging-abstractions assembly; `LanguagesModuleTests.The_module_uses_only_the_messaging_abstractions_of_the_core` added.
- Rollback: exact order and commands in section 11. The `dotnet ef database update 0 --context LanguagesDbContext ...` command was run on a throwaway database and moved the 2 synthetic rows back to `public.supported_languages`.
- End-to-end run of the real `Program.cs` (Release build, `ASPNETCORE_ENVIRONMENT=Development`): database `e2e474` on the local pgvector container, core migrated to `20261222204611_DocumentSynopses`, 2 synthetic rows inserted into `public.supported_languages` (one inactive), then the API started. Result: all migrations applied at startup, `GET /api/languages` returned 200 with the active row only, rows are in `languages.supported_languages`, `public.supported_languages` is gone, history table `languages."__EFMigrationsHistory"` holds the move migration. The database was dropped afterwards.
- Minor: dead `Infrastructure` reference to the Languages Contracts removed; proposal history table name, ADR-0023 decision 5 citation, Impact test list and `SupportedLanguagesResponse` placement decision fixed; section 05 sentence fixed; `LanguagesModule` comment reworded (the EF migration is public).

## Final run after stage fix 1 (commit that follows cd291d5c)

Build `--no-incremental` Release: 0 errors, 18 warnings (baseline 18). Tests: Api 211 (0 skipped), Application 563, Analyzers 34, Architecture 35 passed and 1 skipped (removal ledger), Domain 257, Infrastructure 410 passed and 10 skipped (external services; the new naming test passed on rerun after fixing its expected name). Fixture script exit 0; ProductShape validate 0 errors, 4 PRODUCT111 warnings; citations openspec 942 current, docs/architecture 182 current; arcshape validate exit 0.

## Decisions taken from the docs

- The first module is Languages: it is read-only, has one table, and has one consumer (Family) that already uses a port. ADR-0023 and ADR-0026 apply.
- Contracts ships only the port and DTOs that Family reads, per ADR-0023.
- Migration tests run on Testcontainers by default; `DOMUSMIND_TEST_POSTGRES` is an override for machines without a container runtime.

## Operator steps

- Before deploying: back up the `public.supported_languages` data, run the migration on a copy of real data, and compare `languages.supported_languages` with the backup. Rollback order and commands are in section 11.
- The PostgreSQL migration tests need a container runtime in CI (or `DOMUSMIND_TEST_POSTGRES`); they fail, not skip, without either.
- Rollback: stop the new build, run the module `Down` (command in section 11), then redeploy the previous image.

## Missing for done

1. `scripts/check-module-baseline-only-shrinks.sh` cannot compare until `architecture/modules-not-yet-moved.txt` is on `origin/main`; verified by diff against the parent branch only.

The Testcontainers item is closed. `done` depends only on the final build and test run recorded below.
