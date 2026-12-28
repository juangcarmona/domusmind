# Tasks

<!-- pdac-scope: none reason="Implementation checklist for an architecture move with unchanged behavior." -->

## 1. Boundary and contract

- [x] Characterize all thirteen HTTP operations and the existing OpenAPI contract (`ResponsibilitiesApiContractTests`).
- [x] Add architecture tests for the module, Contracts boundary, schema and registrations (`ResponsibilitiesModuleTests`).
- [x] Add Contracts Area read ports and the archived event; replace direct reads in Chats, Family, Household Assets, the MCP tools and the assistant router.
- [x] Keep `ResponsibilityDomainId` as a shared strongly typed identifier in `DomusMind.Domain` (ADR-0009; same rule as `FamilyId` and `MemberId`), so Calendar, Lists, Tasks and Household Assets keep typed Area links.
- [ ] Add a Family Contracts reader for household members. Family is not moved yet: the module owns the `IHouseholdMemberReader` port and Infrastructure implements it (recorded in section 11).
- [x] Move archive cleanup of Tasks and Routines into a domain-event reaction with a tested shared transaction and unchanged immediate result.

## 2. Module and endpoints

- [x] Create module projects, move domain types, events and handlers, and wire dispatchers.
- [x] Rewrite each use case as one file with its Minimal API endpoint; remove the controller.
- [x] Replace direct command and query references in the MCP tools and the assistant router with Contracts ports (Meal Planning only carries the Area id as a value).

## 3. Persistence

- [x] Add module DbContext and design-time factory; scaffold module migration with `dotnet ef`.
- [x] Scaffold a no-drop core migration and test the core then module startup order.
- [x] Test Up and Down with synthetic PostgreSQL rows and all affected foreign keys.

## 4. Documentation and verification

- [x] Remove Responsibilities from `architecture/modules-not-yet-moved.txt` after the move.
- [x] Update architecture sections 05 and 11 with the actual assembly, migration and remaining risks.
- [x] Run zero-warning Release build, full PostgreSQL solution tests, ProductShape, citations, OpenSpec and markdownlint.
- [x] Record check results and remaining obligations in evidence.md.

Release gate outside this worktree: rehearse the schema Up and Down on an operator-owned copy of production data before deployment.
