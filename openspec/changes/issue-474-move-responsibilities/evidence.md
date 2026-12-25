# Evidence

<!-- pdac-scope: none reason="Execution evidence for an engineering move; product behavior is unchanged." -->

## Current state

The module is moved. `DomusMind.Modules.Responsibilities` owns the Area aggregate, its name value object, four of its five events, thirteen one-file use cases with their Minimal API endpoints, `ResponsibilitiesDbContext` (schema `responsibilities`), its design-time factory, the commit participant and the module migration. `ResponsibilitiesController` is gone, `Features/Responsibilities` is gone from Application, and the line is removed from `architecture/modules-not-yet-moved.txt`.

`DomusMind.Modules.Responsibilities.Contracts` holds `IResponsibilityAreaReader`, `IHouseholdResponsibilityReader`, `ResponsibilitiesException` and `ResponsibilityDomainArchived`. Chats and Telegram, Family, Household Assets, the MCP tools and the assistant router use them; no code outside the module reads the Area table or aggregate.

`ResponsibilityDomainId` stays in `DomusMind.Domain` as a shared strongly typed identifier (ADR-0009; section 05 lists it with `FamilyId` and `MemberId`). Calendar, Lists, Tasks and Household Assets keep typed Area links, so their domain types, EF conversions and JSON values are unchanged. The earlier attempt to turn those links into nullable `Guid` values, made to keep the Domain project dependency-free, was reverted: the identifier needs nothing beyond `DomusMind.Domain`, and the typed-identifier decision does not allow replacing it with raw values.

## Migrations

- Core: `20261225160534_MoveResponsibilitiesToModule` (regenerated with `dotnet ef` on top of main's snapshot; its body is a no-op in both directions, so it does not drop `public.responsibility_domains`).
- Module: `20261225160549_MoveResponsibilitiesIntoModuleSchema` in `DomusMind.Modules.Responsibilities` (`CREATE SCHEMA IF NOT EXISTS`, then `ALTER TABLE public.responsibility_domains SET SCHEMA responsibilities`; Down moves the table back). The migration history table is in the `responsibilities` schema. The application runs the core migrations first, then the module migration.

## Tests added or rewritten

- `ResponsibilitiesApiContractTests`: the thirteen verbs and paths, authorization on every route, and the OpenAPI request and response model names.
- `ResponsibilitiesModuleTests` (architecture): core does not map the table, the module owns its schema and has no core context or Family aggregate access, no layer project keeps Area use cases or reads the aggregate, other modules never use the module persistence, and the Area id stays strongly typed.
- `ResponsibilitiesMigrationPostgreSqlTests` (PostgreSQL): Up and Down keep every synthetic row byte for byte, no foreign key touches the table, and the core migration leaves the table in `public` until the module migration moves it (startup order).
- `ResponsibilityArchivePostgreSqlTests`: the archive and the Tasks and Routines clearing commit together, and a failing reaction rolls the Area change back.
- `ResponsibilityAreaReaderTests` (PostgreSQL), the Application handler tests for all thirteen use cases against the module context, `ClearArchivedAreaReferencesTests` for the Tasks reaction, and the MCP tests using the Contracts reader.

## Checks

- `dotnet build DomusMind.slnx -c Release -m:1 --disable-build-servers -nodeReuse:false`: 0 warnings, 0 errors.
- `dotnet test DomusMind.slnx -c Release --no-build` against PostgreSQL (`DOMUSMIND_TEST_POSTGRES`): 0 failures. Domain 257, Architecture 140, Analyzers 34, Node 136, Application 565, Agents Host 201 (1 skipped), AppHost 24, Knowledge 132 (1 skipped), Platform 60, Infrastructure 437 (10 skipped), Api 612 passed. The skips are the existing conditional integration tests that need external services; none was disabled here. The first full run showed connection errors in the Agents Host project because the machine is shared; the project passed on rerun.
- `prodshape validate`: 0 errors (four existing model warnings). `citations verify --provider openspec`: 1041 current, 0 stale, 0 unresolved; the only error is PRODUCT069, the OpenSpec CLI is not installed on `PATH`. `citations verify docs/architecture`: 190 current, 0 stale, 0 unresolved.
- `openspec@1 validate --all`: 39 passed, 0 failed. `arcshape validate --links`: valid. `markdownlint-cli2@0.23.3` on the changed Markdown files: 0 issues.

## Gaps

- The production backup and copy rehearsal of the schema move remain operator work (section 11).
- Family has no Contracts assembly, so household members come through `IHouseholdMemberReader`, owned by the module and implemented by Infrastructure over the core context. A Family move replaces it.
- There is no ADR-0025 transaction decorator. The archive transaction works because the event log writer shares one connection and transaction between the module context (through the commit participant) and the core context; `RenameResponsibilityDomain`, `UpdateResponsibilityDomainColor` and `RemoveSecondaryOwner` save only the module context, as before they wrote only the Area.
- The module references the whole Application assembly for the messaging and security abstractions (existing gap for all moved modules, section 11). MCP now also references `DomusMind.Modules.Responsibilities.Contracts`, which `McpDependencyBoundaryTests` allows explicitly.
- `AGENTS.md` cites ADR-0010 for typed identifiers; the accepted record in `docs/architecture/09-architecture-decisions` is ADR-0009.
