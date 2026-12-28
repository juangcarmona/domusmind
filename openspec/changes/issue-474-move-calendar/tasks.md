# Tasks

<!-- pdac-scope: none reason="Implementation checklist for a physical module move." -->

## 1. Baseline and contracts

- [x] Capture the Calendar OpenAPI operations in a test: 27 path and verb pairs and a 401 without credentials (`CalendarOpenApiContractTests`).
- [x] Add architecture tests for the module, Contracts boundary and schema (`CalendarModuleTests`); the module-scoped analyzers DMARCH001 to DMARCH006 apply to the new assembly.
- [x] Identify every direct Calendar table and type consumer and move each behind a Contracts port: plan reader, external-entry reader, writer, queries and plan-time validation.
- [x] Move the Family timeline, week-grid and member-activity reads behind the Calendar ports; handler tests pass.
- [x] Move Telegram, assistant, Inbox, Lists and MCP reads and writes behind Calendar ports; the Telegram PostgreSQL suites pass.
- [x] Give Calendar its household facts through `ICalendarHouseholdReader`.

## 2. Module and endpoints

- [x] Move the Calendar domain and use cases to the module assembly.
- [x] Convert every Calendar controller action to a one-file Minimal API use case (27 use cases).
- [x] Move registrations, the Microsoft Graph adapter, the refresh worker and lease service, and the Agenda job source.
- [x] Remove Calendar from the unmoved baseline.

## 3. Persistence

- [x] Add `CalendarDbContext`, design-time factory and module migration.
- [x] Add the no-drop core migration and update its snapshot through EF tooling.
- [x] Test Up and Down, rows, the feed foreign key and migration history on PostgreSQL.
- [x] Test that a module row and the core event log commit or roll back together.

## 4. Documentation and gates

- [x] Update architecture sections 03, 05, 06, 08, 10 and 11.
- [x] Run zero-warning Release build and the complete PostgreSQL test suite.
- [x] Run ProductShape, citations, OpenSpec, arcshape and markdownlint checks.
- [x] Record measured evidence and the unresolved gaps.

## Operator follow-up

- [ ] Before production deployment, back up the Calendar tables and rehearse the migration and rollback on a copy of real data.
