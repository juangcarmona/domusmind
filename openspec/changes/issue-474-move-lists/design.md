# Design

<!-- pdac-scope: none reason="Engineering move under accepted architecture decisions; product behavior is unchanged." -->

## Current shape

Lists currently spans `Domain/Lists`, `Application/Features/Lists`, core persistence configurations and `ListsController`. The shared `IDomusMindDbContext` exposes Lists to other modules. The Languages move in issue #474 supplies the assembly, DbContext, migration and host-composition pattern, but Lists has many more consumers and endpoints.

## Target shape

- `DomusMind.Modules.Lists` owns its domain, use cases, persistence, schema, migrations, event subscriber and endpoint mapping. `DomusMind.Modules.Lists.Contracts` exposes only ports and transport models needed across assemblies.
- Each existing controller action becomes a Minimal API endpoint beside its command or query and one handler. Binding, status codes, authorization, OpenAPI and notification effects must match the old action.
- The host composes the module, migrates core before Lists, then maps Lists endpoints. Its public surface is composition only.
- `ListsDbContext` maps only the `lists` schema. The core context ceases mapping both Lists tables. Migration Up transfers both tables with `ALTER TABLE ... SET SCHEMA`; Down transfers them to `public` in reverse dependency order. A no-drop core migration updates its snapshot without deleting data.
- The current EF configurations declare the list-to-item foreign key and no relationship from another configured aggregate to either Lists table. Confirm actual database constraints before migration; the intra-Lists key moves with both tables.
- Other modules call narrow Contracts ports for Lists reads and commands. The Meal Planning shopping-list request remains an event consumed by Lists. Contracts projections enforce the existing visibility rules for each caller.

## Verification

Capture the current OpenAPI operation and JSON shapes before changing endpoints. PostgreSQL tests insert synthetic list and item rows before Up, verify rows and constraints after Up, run Down, and verify restoration. Architecture tests check registration, references, endpoint ownership, schema ownership and the shrinking baseline. Run the full solution and docs checks required by the task.

## Rollback

Take a database backup, run Lists migration Down before restoring the previous release, and verify both tables and their rows in `public`. A live-data copy rehearsal remains an operator step.
