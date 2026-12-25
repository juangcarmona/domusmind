# Tasks

<!-- pdac-scope: none reason="Implementation checklist for a physical module move." -->

## 1. Baseline and contracts

- [x] Capture the Lists OpenAPI operations in a test: 22 path and verb pairs, schema keys and a 401 without credentials (`ListsOpenApiContractTests`).
- [x] Add architecture tests for the module, Contracts boundary and schema (`ListsModuleTests`); the module-scoped analyzers DMARCH001 to DMARCH006 apply to the new assembly.
- [x] Identify every direct Lists table and type consumer and move each behind a Contracts port: assistant, temporal, presence, count, catalog, proposal, household, shopping and write and query ports.
- [x] Move Agenda, family timeline and weekly-grid temporal reads behind a Lists-owned port; handler and PostgreSQL reader tests pass.
- [x] Move the shopping-list subscriber's Meal Planning reads behind its owner's Contracts port; the existing shopping-list tests pass.
- [x] Move Telegram shopping queries, mutations and row locks behind Lists-owned ports without changing grant filtering or transaction behavior; the Telegram PostgreSQL suites pass.
- [x] Move the MCP confirmed-write list lookup and write behind Lists-owned ports and verify its transaction after the context split.

## 2. Module and endpoints

- [x] Move the Lists domain and use cases to the module assembly.
- [x] Convert every Lists controller action to a one-file Minimal API use case.
- [x] Move registrations, validators, event reaction and realtime notification wiring.
- [x] Remove Lists from the unmoved baseline.

## 3. Persistence

- [x] Add `ListsDbContext`, design-time factory and module migration.
- [x] Add the no-drop core migration and update its snapshot through EF tooling.
- [x] Test Up and Down, rows and migration history on PostgreSQL.
- [x] Test that a module row and the core event log commit or roll back together.

## 4. Documentation and gates

- [x] Update architecture sections 05, 08 and 11.
- [x] Run zero-warning Release build and the complete PostgreSQL test suite.
- [x] Run ProductShape, citations, OpenSpec, arcshape and markdownlint checks.
- [x] Record measured evidence and the unresolved gaps.

## Operator follow-up

- [ ] Before production deployment, back up the Lists tables and rehearse the migration and rollback on a copy of real data.
