# Evidence

<!-- pdac-scope: none reason="Implementation and verification record for a physical module move." -->

## Result

Calendar now lives in `DomusMind.Modules.Calendar` with its public ports and transport models in `DomusMind.Modules.Calendar.Contracts`. The module owns `CalendarDbContext` (schema `calendar`), its migration history in that schema, 27 one-file use cases with their Minimal API endpoints, the Microsoft Graph adapter, the external-calendar refresh worker and lease service, and the Agenda job source. The five Calendar controllers and the Application `Features/Calendar` folder are gone, and `Calendar` is removed from `architecture/modules-not-yet-moved.txt`. Product behavior, HTTP paths, verbs, authorization and models are unchanged.

## Migrations

- Core `20261225225048_MoveCalendarToCalendarModule`: releases EF ownership of the seven tables; the body is a deliberate no-op and no row is dropped.
- Module `20261225214908_MoveCalendarToCalendarSchema`: creates schema `calendar` and moves `calendar_events`, `calendar_subscriptions`, `calendar_timeline_notes`, `external_calendar_connections`, `external_calendar_feeds`, `external_calendar_entries` and `external_calendar_oauth_transactions` with `ALTER TABLE ... SET SCHEMA`; Down moves them back in reverse order.

## What changed outside the module

- Other modules use Contracts ports: `ICalendarPlanReader`, `ICalendarExternalEntryReader`, `ICalendarWriter`, `ICalendarQueries` and `ICalendarPlanTimes`. Family read models, Telegram, the assistant, MCP, Inbox and Lists no longer reference Calendar entities or its tables.
- `ICalendarHouseholdReader` (implemented in Infrastructure) lets Calendar read household members without a shared context. The Lists reference reader no longer reads Calendar events.
- `CalendarEventCommitParticipant` joins the core event-log transaction, like the Lists participant.
- Test helpers: `MigratedTestDatabase` migrates the Calendar schema in its template; Infrastructure and Application tests use companion contexts; the Telegram fixture registers the module context with the shared interceptors.

## Measured checks

Measured on the merge with main including Chats (#503), against PostgreSQL:

- Release build: 0 warnings, 0 errors.
- Tests passed: Domain 257, ArchitectureTests 175, ArchitectureAnalyzers 34, Node 136, Application 570, Platform 60, AppHost 24, Api 651, Agents.Host 201 (1 skipped), Knowledge 132 (1 skipped), Infrastructure 441 (10 skipped). No failures.
- ProductShape validate: 0 errors; citations (openspec): 1049 current, 0 stale, 0 unresolved (PRODUCT069 is environmental); citations (docs/architecture): 190 current; OpenSpec validate --all: 45 passed; arcshape validate --links: valid; markdownlint: 0 issues.

## Open gaps

- The production backup and migration and rollback rehearsal remain operator work.
- `ICalendarHouseholdReader` is implemented against the core context; Family must replace it with a Contracts port when it moves.
- `CalendarEventCommitParticipant` leaves the scoped `CalendarDbContext` bound to the core connection after the event-log commit.
- The ADR-0025 shared-transaction decorator is still pending; a Calendar use cases commits its own context with its event-log rows only.
- `DomusMind.Application` grants `InternalsVisibleTo` to the Calendar module so it can reuse the repeat-expansion helper; it should move into a shared Contracts home when Lists and Calendar are both settled.
- The module Minimal API endpoints use one union error mapper (`CalendarEndpoints.Error`) in place of five per-controller mappers; a test pins the routes and verbs but not every error status.
- `ICalendarWriter` and `ICalendarQueries` still dispatch through the in-process command and query dispatchers.
