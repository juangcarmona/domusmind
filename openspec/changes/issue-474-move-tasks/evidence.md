# Evidence

<!-- pdac-scope: none reason="Execution evidence for an engineering move; product behavior is unchanged." -->

## Current state

The module is moved. `DomusMind.Modules.Tasks` owns the `HouseholdTask` and `Routine` aggregates with their value objects and events, thirteen one-file use cases with their Minimal API endpoints, `TasksDbContext` (schema `tasks`), its design-time factory, the commit participant, the readers and the module migration. `TasksController` and `RoutinesController` are gone, `Features/Tasks` is gone from Application, and the line is removed from `architecture/modules-not-yet-moved.txt`.

`DomusMind.Modules.Tasks.Contracts` holds `ITaskReader`, `ITaskCreator`, `IRoutineQueries`, the task and routine read models and `TasksException`. Family, Telegram, the MCP tools and Inbox use them; no code outside the module reads the task or routine tables or aggregates.

`main` already carried the Responsibilities and Documents moves when this branch was merged. The Area archive reaction now lives in Tasks as `ClearArchivedAreaReferences`, which handles `ResponsibilityDomainArchived` (from `DomusMind.Modules.Responsibilities.Contracts`) against `TasksDbContext`. `ResponsibilityDomainId` stays in `DomusMind.Domain` as a shared strongly typed identifier (ADR-0009), so the Task and Routine Area links keep their types and values.

## Migrations

- Core: `20261225210213_MoveTasksToModule` (regenerated with `dotnet ef` on top of the snapshot of `main` after the Responsibilities move; its body is a no-op in both directions, so it does not drop the three tables).
- Module: `20261225171945_MoveTasksIntoModuleSchema` in `DomusMind.Modules.Tasks` (`CREATE SCHEMA IF NOT EXISTS tasks`, then `ALTER TABLE ... SET SCHEMA tasks` for `household_tasks`, `routines` and `routine_target_members`; Down moves them back). The migration history table is in the `tasks` schema. The application runs the core migrations first, then the module migration.

## Tests added or rewritten

- `TasksOpenApiContractTests`: the thirteen verb and path pairs, request and response model names, and 401 without a token.
- `TasksModuleTests` (architecture): core does not map the tables, the module owns its schema and has no core context access, no layer project keeps task use cases, and other modules never use the module persistence.
- `TasksMigrationPostgreSqlTests` (PostgreSQL): Up and Down keep every synthetic row, and an event-log commit with a failing participant rolls back atomically.
- `ResponsibilityArchivePostgreSqlTests`: the archive and the Tasks and Routines clearing commit together through `TasksDbContext`, and a failing reaction rolls the Area change back.
- Application tests for the use cases against the module context, `ClearArchivedAreaReferencesTests`, `TaskReaderTests`, Family and Telegram tests seeding through the module context, and the MCP tests using `IRoutineQueries`.

## Checks

- `dotnet build DomusMind.slnx -c Release -m:1 --disable-build-servers -nodeReuse:false`: 0 warnings, 0 errors.
- `dotnet test DomusMind.slnx -c Release --no-build` against PostgreSQL (`DOMUSMIND_TEST_POSTGRES`), after merging `main` with the Responsibilities and Documents moves: 0 failures. Domain 257, Architecture 146, Analyzers 34, Node 136, Application 571, Agents Host 201 (1 skipped), AppHost 24, Knowledge 132 (1 skipped), Platform 60, Infrastructure 438 (10 skipped), Api 627 passed. The skips are existing conditional integration tests that need external services; none was disabled here. The first full run showed one Architecture failure (a path check for the Area id that still pointed at `DomusMind.Domain/Tasks`, fixed), eight AppHost failures from file modes of the dev PostgreSQL init files on this machine, and two Agents Host failures on a shared machine; AppHost and Agents Host passed on rerun.
- `prodshape validate`: 0 errors (four existing model warnings). `citations verify --provider openspec`: 1041 current, 0 stale, 0 unresolved; the only error is PRODUCT069, the OpenSpec CLI is not installed on `PATH`. `citations verify docs/architecture`: 190 current, 0 stale, 0 unresolved.
- `openspec validate --all`: 40 passed, 0 failed. `arcshape validate --links`: valid. `markdownlint-cli2` on the changed Markdown: 0 issues.

## Open gaps

- The schema move has not been rehearsed on a copy of production data (release gate for the operator, recorded in section 11).
- The module still references `DomusMind.Application` for the messaging, security and event-log abstractions (the compiler gap recorded for Languages).
- Inbox still has an executor that dispatches commands of other capabilities.
