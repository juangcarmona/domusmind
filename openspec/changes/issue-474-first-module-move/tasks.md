# Tasks

<!-- pdac-scope: none reason="Procedural implementation checklist for ADR-0023 and ADR-0026; no product behaviour." -->

Every command uses `-m:1 --disable-build-servers -nodeReuse:false` and `DOMUSMIND_TEST_POSTGRES='Host=127.0.0.1;Port=55447;Database=postgres;Username=postgres'`. Each slice is Red then Green and leaves build and tests passing.

## 1. Module assembly, Contracts and port (Red: architecture and Family tests)

- [x] 1.1 Red: architecture test that `DomusMind.Modules.Languages` exists, has no controller and passes DMARCH001, 002, 003, 005, 006; Family tests compile against the Contracts port.
- [x] 1.2 Create `DomusMind.Modules.Languages` and `.Contracts`, add both to `DomusMind.slnx`, analyzers attached by `Directory.Build.props`.
- [x] 1.3 Move `ISupportedLanguageReader`, `SupportedLanguageItem` and `SupportedLanguagesResponse` into Contracts; Family references only Contracts; delete the duplicates in Application and `DomusMind.Contracts`.
- [x] 1.4 Remove `Languages` from `architecture/modules-not-yet-moved.txt` and `Features/Languages` from Application.

## 2. One-file endpoint (Red: endpoint and OpenAPI tests)

- [x] 2.1 Red: Api test that anonymous `GET /api/languages` returns 200 with the unchanged JSON, and OpenAPI keeps path, verb, tag and schema names.
- [x] 2.2 (landed with slice 1, commit 0b3f0277, because the controller removal and the module wiring could not be split without breaking the build) Write `GetSupportedLanguages.cs`: endpoint, query, handler in one file; dispatch through `IQueryDispatcher`.
- [x] 2.3 Add `LanguagesModule` (service registration, endpoint mapping); remove `LanguagesController` and the Application DI line; Api references only the Contracts assembly plus the module composition class.

## 3. Schema, DbContext and migration (Red: PostgreSQL migration tests)

- [x] 3.1 Red: PostgreSQL-gated tests with synthetic rows: core then module migration moves rows to `languages`, history table in `languages`, Down restores, empty database works, `HasPendingModelChanges` false for both contexts.
- [x] 3.2 Add `LanguagesDbContext`, configuration, design-time factory and the move migration; move reader and seed service onto it.
- [x] 3.3 Remove `SupportedLanguage` from `DomusMindDbContext`; generate the core migration, replace its body with an empty Up and Down, regenerate the snapshot.
- [x] 3.4 Order startup in `Program.cs`: core migrate, Languages migrate, Languages seed. Run the real `Program.cs` pipeline against PostgreSQL and request `/api/languages`. (Done: real Program.cs against a fresh PostgreSQL database returned 200 with the 7 seeded languages and the unchanged OpenAPI entry.)
- [x] 3.5 Architecture test: module DbContext maps only schema `languages` (LanguagesDbContextModelTests); core context no longer maps the table. The module domain-folder rule has no subject yet (the module has no Domain folder); recorded as a gap for the next module.

## 4. Documentation and gaps

- [x] 4.1 Section 05: Languages is its own assembly with its Contracts; section 08 and architecture-enforcement: first moved module, rules now active on it, list of unmoved modules; remove the "vacuous" wording that no longer holds.
- [x] 4.2 Section 11: update the module-rule debt counts, keep the unmigrated-handlers and transaction-decorator debts, add the real-data copy operator step and the Testcontainers gap.
- [x] 4.3 Evidence note `evidence.md` with commands, results, warning count and the open gaps; check every doc claim against the code.

## 5. Validation

- [x] 5.1 `dotnet build DomusMind.slnx --configuration Release` passes with no new warnings (count against the 18 baseline of #473).
- [x] 5.2 `dotnet test DomusMind.slnx` passes with PostgreSQL tests running, not skipped.
- [x] 5.3 `scripts/check-broken-architecture-fixture.sh` and `scripts/check-module-baseline-only-shrinks.sh` pass. (the shrink script has no base file on origin/main; checked by diff against the parent branch, see evidence.md)
- [x] 5.4 ProductShape `validate`, `citations verify --provider openspec`, `citations verify docs/architecture` and `arcshape validate --links --citations` pass.
