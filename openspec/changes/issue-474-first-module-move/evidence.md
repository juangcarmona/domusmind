# Evidence: issue 474, first module move (Languages)

All commands ran in the worktree on branch `claude/epic-442-first-module` with `-m:1 --disable-build-servers -nodeReuse:false` and
`DOMUSMIND_TEST_POSTGRES='Host=127.0.0.1;Port=55447;Database=postgres;Username=postgres'` (local pgvector container).

## Commands and results

| Command | Result |
| --- | --- |
| `dotnet build DomusMind.slnx --configuration Release --no-incremental` | 0 errors, 18 warnings |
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
| Migration tests use a throwaway database from `DOMUSMIND_TEST_POSTGRES`, skipped when unset, not Testcontainers | the test file; no Testcontainers package in any project |
| Handler and command counts (173, 187) predate the move | not re-counted; stated as "about one lower each" |

## Open gaps

- Real-data copy is an operator step (section 11): back up, start once, compare `languages.supported_languages` with the backup.
- Testcontainers is not used; PostgreSQL tests depend on `DOMUSMIND_TEST_POSTGRES` (section 11).
- ADR-0025 transaction decorator is not built; Languages needs none (section 11).
- Handlers outside Languages are not migrated to validators and one-file use cases; twelve modules remain: Auth, Calendar, Chats, Documents, Family, HouseholdAssets, Inbox, Lists, MealPlanning, Responsibilities, Setup, Tasks.
- The module domain-folder framework rule has no subject until a module has a `Domain` folder.
- The baseline-shrinks script cannot compare until the baseline file is on `origin/main`.
- The ADR-0027 removal-ledger test stays skipped.
