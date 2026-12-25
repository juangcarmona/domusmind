# Proposal

<!-- pdac-scope: cited -->

## Why

Move the existing Responsibilities bounded context into its own assembly under ADR-0023, ADR-0024, ADR-0025 and ADR-0026. This is an engineering move under issue #474; Area behavior and the web contract remain unchanged.

<!-- pdac:cite id="BR-AREAS-ONE-HOUSEHOLD" digest="sha256:91515f7d6b7fd63353017cdcb60be50936b5a7ab7ca31ad50a12ebfac3259808" -->

When an Area is archived, referenced Tasks and Routines must lose their Area reference. The current archive handler updates them in the same core context. The move must preserve the observable result through an event reaction and a tested shared transaction.

<!-- pdac:cite id="BR-TASKS-ARCHIVED-AREA-CLEARED" digest="sha256:3334e78310889e51497c45b324544bef1b473b448e751656b8f5ddcc1ff2a43d" -->

## Scope

- Move the Area aggregate, events, use cases, persistence, and thirteen HTTP operations to `DomusMind.Modules.Responsibilities`.
- Introduce `DomusMind.Modules.Responsibilities.Contracts` for the Area read ports, the exception and the archived event used by other modules. The Area ID stays a shared strongly typed identifier in `DomusMind.Domain` (ADR-0009).
- Move `public.responsibility_domains` to `responsibilities.responsibility_domains` with `ALTER TABLE SET SCHEMA`, preserving rows and a tested Down.
- Keep paths, verbs, authorization, error mapping, and JSON request and response models.
- Remove Responsibilities from the not-yet-moved list only when the move builds and passes tests.

## Open gaps

- The production backup and copy rehearsal remain operator work.
- Family has no Contracts assembly yet, so household members are read through a module-owned port implemented by Infrastructure (section 11).
- The ADR-0025 transaction decorator does not exist; the archive reaction relies on the event log writer sharing one transaction between the module and core contexts, which is tested (section 11).

## Impact

The API host, Application, Domain, Infrastructure, module projects, core migrations, tests, architecture baseline, and architecture sections 05 and 11 change in this move. No product rule or OpenSpec requirement changes, so no spec delta is proposed.
