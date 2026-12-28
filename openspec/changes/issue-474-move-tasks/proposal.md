# Proposal

<!-- pdac-scope: none reason="Assembly and persistence ownership change; the Tasks product behaviour remains unchanged." -->

## Why

Move the existing Tasks bounded context (household tasks and routines) under ADR-0023, ADR-0024, ADR-0025 and ADR-0026, using the Languages, Setup, HouseholdAssets and Inbox moves of issue #474 as the pattern. The product owner is `BC-TASKS`; its behaviour and HTTP contract remain authoritative. No Product Change or OpenSpec requirement is proposed.

## Scope

- Create `DomusMind.Modules.Tasks` and `DomusMind.Modules.Tasks.Contracts`. Family timelines, the weekly grid and member activity, Telegram reads, MCP and Inbox consume Tasks data, so the Contracts assembly holds the ports they use.
- Move the `HouseholdTask` and `Routine` aggregates, their value objects, enums and events, thirteen use cases (seven task actions, five routine actions, one routine list), the EF mappings and the three tables `household_tasks`, `routines` and `routine_target_members` into the `tasks` schema with `TasksDbContext` and its own migration history.
- Keep the routes, verbs, authorization, request and response models and error bodies of `/api/tasks` and `/api/routines`; the two controllers become one-file Minimal API use cases.
- Replace the direct task and routine table reads of Family, Telegram, MCP and Inbox with the Contracts ports `ITaskReader`, `ITaskCreator` and `IRoutineQueries`.
- Move the reaction to an archived Area into Tasks as an event handler on `ResponsibilityDomainArchived` (ADR-0008), so Responsibilities no longer loads tasks.
- Remove `Tasks` from `architecture/modules-not-yet-moved.txt` and update architecture sections 05, 08 and 11.

## Open gaps at proposal time

- A shared transaction must cover `TasksDbContext` and the core event log. `IEventLogCommitParticipant` (added by the Inbox move) enlists the module context on the event log connection and transaction; a PostgreSQL test must show commit and rollback together.
- The archived-Area reaction used to run in the same unit of work as the archive. It now runs inside the event dispatch, which `EventLogWriter` executes inside the same core transaction; a test must show the handler and the archive commit together.
- Family and Telegram readers filter and order tasks in SQL today. The port must keep filters, ordering, limits and undated-task handling.
- Responsibilities is still in the core. Tasks keeps `ResponsibilityDomainId` from the shared domain project for the optional Area reference; the open Responsibilities move (#496) changes that reference and conflicts with this change on the same core snapshot, the shared domain project and `ArchiveResponsibilityDomainCommandHandler`. The moves must be merged one at a time.
- The moved tables keep their historical column names; no column or data change is made.
- A production data-copy rehearsal needs an operator-owned backup and stays an explicit deployment gate.
