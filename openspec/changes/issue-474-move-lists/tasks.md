# Tasks

<!-- pdac-scope: none reason="Implementation checklist for a physical module move." -->

## 1. Baseline and contracts

- [ ] Capture current OpenAPI and endpoint responses in tests. Paths and verbs are pinned; authorization, responses and JSON shapes still need coverage.
- [ ] Add failing architecture tests for the module, Contracts boundary and schema.
- [ ] Identify every direct Lists table and type consumer; add narrow Contracts ports. The assistant read and target-check port is in place; other consumers remain.
- [x] Move Agenda, family timeline and weekly-grid temporal reads behind a Lists-owned port; handler and PostgreSQL reader tests pass.
- [x] Move the shopping-list subscriber's Meal Planning reads behind its owner's Contracts port; the existing shopping-list tests pass.
- [ ] Move Telegram shopping queries, mutations and row locks behind Lists-owned ports without changing grant filtering or transaction behavior.
- [ ] Move the MCP confirmed-write list lookup behind a Lists-owned port and verify its shared transaction after the context split. The lookup port is in place; transaction verification remains.

## 2. Module and endpoints

- [ ] Move Lists domain and use cases to the module assembly.
- [ ] Convert every Lists controller action to a one-file Minimal API use case.
- [ ] Move registrations, validators, event reaction and realtime notification wiring.
- [ ] Remove Lists from the unmoved baseline.

## 3. Persistence

- [ ] Add ListsDbContext, design-time factory and module migration.
- [ ] Add no-drop core migration and update its snapshot through EF tooling.
- [ ] Test Up and Down, rows, constraints and migration history on PostgreSQL.

## 4. Documentation and gates

- [ ] Update architecture sections 05, 08 and 11.
- [ ] Run zero-warning Release build and complete PostgreSQL test suite.
- [ ] Run ProductShape, citations, OpenSpec and markdownlint checks.
- [ ] Record measured evidence and any precise unresolved blocker.
