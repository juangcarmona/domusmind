# Tasks

<!-- pdac-scope: none reason="Engineering checklist; no product behavior is changed." -->

- [x] Read `AGENTS.md`, the Languages move, ADR-0023 through ADR-0026, and the product model.
- [x] Identify the product authority conflict and map the principal code dependencies.
- [x] Record the owner's follow-up direction to preserve the legacy HTTP behavior during this engineering move.
- [x] Move the four Inbox HTTP contract types into `DomusMind.Modules.Inbox.Contracts`; update current callers and build the full solution with zero warnings.
- [x] Create the Inbox project, schema-mapped DbContext and EF-generated module migration; test Up and Down with synthetic item and proposal rows on PostgreSQL.
- [x] Move the two provider interpreter adapters and interpretation protocol into the Inbox project; move their DI registration to the module composition entry point.
- [x] Add an Inbox event-log commit participant and PostgreSQL test proving an Inbox row and core event entry commit or roll back together.
- [x] Move Inbox handler implementations, router and mapping into the module project; register them through `InboxModule` and keep current command dispatch working.
- [x] Move the Inbox aggregate and the capture HTTP use case into the module assembly; preserve its OpenAPI operation.
- [x] Pin the current Inbox OpenAPI paths, verbs and request schema names in a passing test.
- [x] Pin that anonymous Inbox requests receive 401 before replacing the controller.
- [x] Add module and Contracts projects; move the domain, use cases and adapters in small slices.
- [x] Replace Inbox handlers' cross-module table and command access with Contracts ports while keeping event reactions.
- [x] Generate the core no-op ownership migration through EF CLI after removing the old mapping; preserve the module migration and its passing PostgreSQL Up/Down test.
- [x] Wire startup, remove the old controller and registrations, and update the module baseline.
- [x] Update architecture sections 05 and 11 and migration operator instructions.
- [x] Run zero-warning Release build, full PostgreSQL tests, architecture checks, ProductShape, OpenSpec and Markdown checks.

## Operator follow-up

- [ ] Before production deployment, back up Inbox tables and rehearse the migration and rollback on a copy of real data.
