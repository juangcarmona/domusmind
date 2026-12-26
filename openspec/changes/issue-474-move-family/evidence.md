# Evidence

<!-- pdac-scope: none reason="Execution evidence for an engineering move; product behavior is unchanged." -->

## Current state

The module is moved. `DomusMind.Modules.Family` owns the `Family` and `FamilyMember` aggregates with their value objects and events, twenty-one one-file use cases with their Minimal API endpoints, `FamilyDbContext` (schema `family`), its design-time factory, the commit participant, the port implementations and the module migration. `FamiliesController` is gone, `Features/Family` is gone from Application, and the line is removed from `architecture/modules-not-yet-moved.txt` (`Auth` and `Chats` remain).

`DomusMind.Modules.Family.Contracts` holds `IHouseholdReader`, `IFamilyQueries`, `IMemberAccessInvitations` and `FamilyException`. Responsibilities, Calendar, Chats (including the Notices recipient lookup added by the trigger delivery change), Telegram in Application, Auth, MCP, the assistant router and the access and OAuth controllers use them. The household ports that other modules owned (`IHouseholdMemberReader`, `ICalendarHouseholdReader`, `IChatHouseholdMembers`) and their Infrastructure implementations are removed. The Operation, Documents and Auth ports (`IHomeMembers`, `IDocumentFamilyMembers`, `IDocumentFamilyTimeZoneReader`, `IHouseholdManagers`) are implemented inside the Family module.

`main` already carried the Tasks, Calendar and trigger delivery changes when this branch was merged; the merge was clean (no snapshot conflict), so the core migration kept its generated name.

## Migrations

- Core: `20261225233226_MoveFamilyToModule` (generated with `dotnet ef` on top of the snapshot of `main` after the Calendar move; its body is a no-op in both directions, so it does not drop the tables).
- Module: `20261225233128_MoveFamilyIntoModuleSchema` in `DomusMind.Modules.Family` (`CREATE SCHEMA IF NOT EXISTS family`, then `ALTER TABLE ... SET SCHEMA family` for `families` and `family_members`; Down moves them back). The migration history table is in the `family` schema. The application runs the core migrations first, then the module migration.
- `user_family_access` and the other authentication tables stay in `public`.

## Tests added or rewritten

- `FamilyOpenApiContractTests`: the twenty-one verb and path pairs and 401 without a token.
- `FamilyModuleTests` (architecture): core does not map the tables, the module owns its schema and has no core context access, no core project references the module, other code does not use the aggregate or its persistence, and every command and query has exactly one handler.
- `FamilyMigrationPostgreSqlTests` (PostgreSQL): Up and Down keep every synthetic row, and an event-log commit with a failing participant rolls back atomically.
- Application tests for the use cases against `FamilyDbContext`; Responsibilities, Calendar, Chats, MCP and OAuth tests on the new ports; Infrastructure, Telegram, Documents and Assets tests seed households through the module context (`FamilyTestAccess`).

## Checks

- `dotnet build DomusMind.slnx -c Release -m:1 --disable-build-servers -nodeReuse:false`: 0 warnings, 0 errors.
- `dotnet test DomusMind.slnx -c Release --no-build` against PostgreSQL (`DOMUSMIND_TEST_POSTGRES`): Domain 262, Architecture 180, Analyzers 34, Node 136, Application 578, Platform 67, Api 660, Agents Host 201 (1 skipped), Knowledge 132 (1 skipped), Infrastructure 441 (10 skipped): 0 failures. `DomusMind.AppHost.Tests` `DevPostgresRoleTests` (8 tests) fail in this environment because their Testcontainers PostgreSQL container exits on start; they do not touch Family.
- `prodshape validate`: 0 errors (existing model warnings). `citations verify --provider openspec`: 1057 current, 0 stale, 0 unresolved; the only error is PRODUCT069, the OpenSpec CLI is not installed on `PATH`. `citations verify docs/architecture`: 190 current, 0 stale, 0 unresolved.
- `openspec validate --all`: 47 passed, 0 failed. `arcshape validate --links`: valid. `markdownlint-cli2` on the changed Markdown: 0 issues.

## Open gaps

- The schema move has not been rehearsed on a copy of production data (release gate for the operator, recorded in section 11).
- Invitation and provisioning flows write the sign-in account (core) and the household aggregate (module) in one event log transaction; the coupling is kept and recorded in section 11.
- Raw SQL row locks in Infrastructure (`FamilyTimeZoneSetupLock`, `DocumentWriteLock`, `TelegramAuthorityRows`, `TelegramLegacyAgendaFence`) address `family.families` and `family.family_members` directly.
- Telegram code in `DomusMind.Application` still uses the core context for its own tables.
- The module still references `DomusMind.Application` for the messaging, security and event-log abstractions and for `TemporalParser` and `RepeatExpansion` (internal-visibility grant).
- `GetWeeklyGrid.cs` is about 350 lines, over the 300-line target.
- The time-zone route no longer has the controller attribute `[ValidateBffAntiForgeryToken]`; the global `BffRequestBoundary` validates anti-forgery for all non-GET `/api` requests when the BFF is enabled.
