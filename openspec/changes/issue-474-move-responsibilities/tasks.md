# Tasks

<!-- pdac-scope: none reason="Implementation checklist for an architecture move with unchanged behavior." -->

## 1. Boundary and contract

- [ ] Characterize all thirteen HTTP operations and the existing OpenAPI contract.
- [ ] Add failing architecture tests for the module, Contracts boundary, schema and registrations.
- [ ] Add Contracts ID and Area read ports; replace direct reads in Calendar, Chats, Family, Household Assets, Lists and Tasks.
- [ ] Add Family contracts needed by Responsibilities; preserve member authorization and projections.
- [ ] Move archive cleanup of Tasks and Routines into a domain-event reaction with a tested shared transaction and unchanged immediate result.

## 2. Module and endpoints

- [ ] Create module projects, move domain types, events and handlers, and wire dispatchers.
- [ ] Rewrite each use case as one file with its Minimal API endpoint; remove the controller.
- [ ] Replace direct command and query references in Meal Planning and MCP with appropriate contracts or host composition.

## 3. Persistence

- [ ] Add module DbContext and design-time factory; scaffold module migration with `dotnet ef`.
- [ ] Scaffold a no-drop core migration and test the core then module startup order.
- [ ] Test Up and Down with synthetic PostgreSQL rows and all affected foreign keys.

## 4. Documentation and verification

- [ ] Remove Responsibilities from `architecture/modules-not-yet-moved.txt` after the move.
- [ ] Update architecture sections 05 and 11 with the actual assembly, migration and remaining risks.
- [ ] Run zero-warning Release build, full PostgreSQL solution tests, ProductShape, citations, OpenSpec and markdownlint.
- [ ] Record check results and remaining obligations in evidence.md.
