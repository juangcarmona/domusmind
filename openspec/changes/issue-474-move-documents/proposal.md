# Proposal

<!-- pdac-scope: cited -->

## Why

Move the Household Documents bounded context to the assembly and schema required by ADR-0023, using the Languages move in issue #474 as the implementation pattern. This is a physical move; product behaviour and the existing HTTP contract stay the same.

<!-- pdac:cite id="BC-HOUSEHOLD-DOCUMENTS" digest="sha256:395583149e6ee3081b35d7b479f34b58a50a848823531323797a78651c3324b6" -->

<!-- pdac:cite id="BR-DOCUMENT-WHO-MAY-ASK" digest="sha256:6537e18bd6d475fc4e7d33f18452678b78e332e1052a3d13137a2cd2f2cdf50d" -->

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->

## What changes

- Move the Documents domain, application and persistence implementation into `DomusMind.Modules.Documents`, with its own `DocumentsDbContext`, `documents` schema and migrations history.
- Put only interfaces and data types consumed by other modules into `DomusMind.Modules.Documents.Contracts`; remove direct cross-module access to Documents implementation and tables.
- Replace Documents controller actions with Minimal API mappings in the owning use-case files while preserving every path, verb, authorization rule and request and response shape.
- Move existing Documents tables with `ALTER TABLE ... SET SCHEMA`, preserving rows and constraints, and provide and test a reverse migration.
- Remove Documents from the unmoved-modules list and update arc42 sections 05, 08 and 11.

No product model or OpenSpec behavioural requirement changes. No spec delta is proposed.

## Gaps recorded at proposal time

The move closes all of these except the operator rehearsal, the shared-connection lock and fence, the Application-hosted adapters and the ADR-0025 decorator, which `tasks.md` and section 11 keep open:

- Inventory every Documents-owned table and every foreign key to another module. Decide and test the cross-schema relationship for each one.
- Replace Telegram and other modules' direct Documents implementation references with Contracts ports or events. Keep Knowledge's version-source and removal-ledger collaborations behind Contracts or events.
- Move the Documents aggregate and all use cases without exposing handlers, commands or domain types across the assembly boundary; make DMARCH001-006 and architecture tests pass without suppression.
- Split multi-handler files into one handler and endpoint per use case, retaining OpenAPI paths, models and authorization.
- Move all Documents persistence and background work to its own DbContext without cross-module table reads.
- Generate the core model removal migration and the Documents schema migration using EF tooling; test Up and Down with synthetic rows on PostgreSQL.
- Run the Release build, full solution tests, ProductShape, citation, OpenSpec and Markdown checks. A real-data backup and migration rehearsal is an operator step.
- ADR-0025 transaction decorator is an existing platform gap. Documents commands must preserve current behaviour while that decision's transaction work remains tracked in section 11.
