# Design

<!-- pdac-scope: none reason="Engineering move under accepted architecture decisions; product behavior is unchanged." -->

## Current shape

Calendar currently spans `Domain/Calendar`, `Application/Features/Calendar`, the Microsoft Graph adapter and refresh worker in Infrastructure, core persistence configurations and five controllers. The shared `IDomusMindDbContext` exposes Calendar to other modules, and the Family timeline, week grid and member activity read models, Telegram, the assistant, Inbox and Lists read Calendar tables directly.

## Target shape

- `DomusMind.Modules.Calendar` owns its domain, use cases, persistence, schema, migrations, integrations, worker, job source and endpoint mapping. `DomusMind.Modules.Calendar.Contracts` exposes only ports, transport models and `CalendarException`.
- Each existing controller action becomes a Minimal API endpoint beside its command or query and one handler. Binding, status codes, authorization and OpenAPI must match the old action; the union of the old controllers' error mapping lives in one `CalendarEndpoints` helper.
- The host composes the module, migrates core before Calendar, then maps Calendar endpoints.
- `CalendarDbContext` maps only the `calendar` schema. The core context ceases mapping the seven tables. Migration Up transfers them with `ALTER TABLE ... SET SCHEMA`; Down transfers them to `public`. A no-drop core migration updates its snapshot without deleting data.
- The only foreign key between the moved tables is feed to connection; it moves with them. No other aggregate's configuration references a Calendar table.
- Other modules call narrow Contracts ports. The cross-module Agenda read models stay under `Features/Family` and read Plans through `ICalendarPlanReader` and `ICalendarExternalEntryReader`. Calendar reads Family facts through `ICalendarHouseholdReader`, implemented by the host until Family moves, and Lists temporal items through the existing Lists port.
- Calendar commands and queries that other modules request (Telegram, the assistant, MCP, Inbox) are exposed as `ICalendarWriter` and `ICalendarQueries`, which dispatch to the same handlers.

## Verification

Pin the current OpenAPI operations in a test before relying on the move. PostgreSQL tests insert synthetic rows in all seven tables before Up, verify rows, history and the feed foreign key after Up, run Down, and verify restoration. Architecture tests check registration, references, endpoint ownership, schema ownership and the shrinking baseline. Run the full solution and docs checks required by the task.

## Rollback

Take a database backup, run Calendar migration Down before restoring the previous release, and verify the tables and their rows in `public`. A live-data copy rehearsal remains an operator step.
