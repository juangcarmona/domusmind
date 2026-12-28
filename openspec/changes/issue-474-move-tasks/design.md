# Design

<!-- pdac-scope: none reason="Engineering design for a behaviour-preserving module move." -->

The Languages move in `issue-474-first-module-move` is the structural template; HouseholdAssets and Inbox are the templates for cross-module reads and the shared transaction. ADR-0023 governs assembly, Contracts, schema and DbContext ownership, ADR-0024 the analyzers and architecture tests, ADR-0026 the one-file endpoints, ADR-0010 the identifiers and ADR-0008 the event reactions.

## Module and ports

`DomusMind.Modules.Tasks` owns the domain (`HouseholdTask`, `Routine` and `RoutineTargetMember` are internal; value objects, enums and events stay public because events carry the schedule), the use-case files, `TasksDbContext` (schema `tasks`) and the reader implementations. `TaskId` and `RoutineId` remain GUID-backed strongly typed identifiers inside the module; other modules see plain `Guid` values in the read models, as ADR-0010 allows for a Contracts boundary.

`DomusMind.Modules.Tasks.Contracts` holds `TasksException` and `TasksErrorCode`, and three ports:

- `ITaskReader`: lists tasks with a filter (pending only, assignee, inclusive due window, undated, identifiers, order, limit), lists routines with their schedule and target members, and checks which task identifiers exist in a family. `RoutineItem` evaluates its own schedule (`OccursOn`) and member scope (`AppliesTo`) with the same rules as the domain value object.
- `ITaskCreator`: creates a task for Inbox approval and returns its identifier.
- `IRoutineQueries`: the authorized routine list used by the MCP `routines_get` tool.

Family timeline, enriched timeline, weekly grid and member activity, and the Telegram resource, scope and agenda projections read through `ITaskReader`. The commands and queries stay internal to the module (DMARCH001); the ports dispatch them through the existing dispatcher chain.

## Persistence

The core migration `MoveTasksToModule` removes the mappings with empty Up and Down bodies. The module migration `MoveTasksIntoModuleSchema` creates schema `tasks` and moves the three tables with `ALTER TABLE ... SET SCHEMA` (indexes and the foreign key between routines and their target members move with them); Down returns them to `public` in reverse order. A PostgreSQL test runs Up and Down with synthetic rows.

`TasksEventCommitParticipant` enlists `TasksDbContext` on the event log connection and transaction, so a task or routine write and its event log rows commit or roll back together. The module registers it from `AddTasksPersistence`.

## Area archive reaction

`ResponsibilityDomain.Archive` raises `ResponsibilityDomainArchived`. Tasks handles it (`ClearArchivedAreaReferences`), clears `AreaId` on the family's tasks and routines and writes `TaskAreaCleared` and `RoutineAreaCleared`. `ArchiveResponsibilityDomainCommandHandler` no longer references task types. Event dispatch runs inside the core transaction of the event writer, so the archive and the clearing are one unit of work, as before (BR-TASKS-ARCHIVED-AREA-CLEARED).

## Endpoints

Each use-case file holds the command, the handler and `MapEndpoint`. Errors map through `TasksEndpointErrors` to the same status codes and `{ "error": message }` bodies the controllers produced. The old `[Authorize]` becomes `RequireAuthorization()`.
