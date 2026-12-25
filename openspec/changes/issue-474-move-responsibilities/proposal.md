# Proposal

<!-- pdac-scope: cited -->

## Why

Move the existing Responsibilities bounded context into its own assembly under ADR-0023, ADR-0024, ADR-0025 and ADR-0026. This is an engineering move under issue #474; Area behavior and the web contract remain unchanged.

<!-- pdac:cite id="BR-AREAS-ONE-HOUSEHOLD" digest="sha256:91515f7d6b7fd63353017cdcb60be50936b5a7ab7ca31ad50a12ebfac3259808" -->

When an Area is archived, referenced Tasks and Routines must lose their Area reference. The current archive handler updates them in the same core context. The move must preserve the observable result through an event reaction and a tested shared transaction.

<!-- pdac:cite id="BR-TASKS-ARCHIVED-AREA-CLEARED" digest="sha256:3334e78310889e51497c45b324544bef1b473b448e751656b8f5ddcc1ff2a43d" -->

## Scope

- Move the Area aggregate, events, use cases, persistence, and thirteen HTTP operations to `DomusMind.Modules.Responsibilities`.
- Introduce `DomusMind.Modules.Responsibilities.Contracts` for the Area ID and read ports used by other modules.
- Move `public.responsibility_domains` to `responsibilities.responsibility_domains` with `ALTER TABLE SET SCHEMA`, preserving rows and a tested Down.
- Keep paths, verbs, authorization, error mapping, and JSON request and response models.
- Remove Responsibilities from the not-yet-moved list only when the move builds and passes tests.

## Open gaps at proposal time

- All thirteen controller actions must become one-file Minimal API use cases, including exact OpenAPI equivalence.
- The core and module EF migrations, schema history, synthetic-row Up and Down tests, and startup ordering do not yet exist.
- Chats, Family, and Household Assets read the core Area table directly; they need Contracts read ports. Calendar, Lists, and Tasks store Area IDs through the shared domain type and need a Contracts ID. Meal Planning and the MCP host also reference Responsibilities command and query types.
- Calendar, Household Assets, Lists, and Tasks persist `ResponsibilityDomainId` in their own aggregates. The stable ID must live in Contracts without leaking the Area aggregate.
- Responsibilities handlers read Family aggregates and members from the shared context. A Family contract port is required before the new module can comply with ADR-0023.
- The cross-schema foreign-key inventory and migration behavior need to be tested before selecting keep or drop for each relationship.
- Architecture analyzer, schema, registration, domain-folder and endpoint tests still need implementation.
- ADR-0025 transaction decorator and platform event-log obligations remain open where a command writes across contexts.
- The archive handler currently writes Tasks and Routines directly. An event-based Tasks reaction and atomic cross-context save are required to keep the archived-Area clearing rule.
- The production backup and copy rehearsal remain operator work.

## Impact

The API host, Application, Domain, Infrastructure, module projects, core migrations, tests, architecture baseline, and architecture sections 05 and 11 change in this move. No product rule or OpenSpec requirement changes, so no spec delta is proposed.
