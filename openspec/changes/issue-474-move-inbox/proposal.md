# Proposal

<!-- pdac-scope: none reason="Engineering assessment; no product behaviour is changed." -->

## Why

Issue #474 calls for moving one existing module at a time under ADR-0023 and ADR-0026. This change assesses Inbox against the Languages move in `issue-474-first-module-move` and commit `0d3fbfc3`.

## Product model drift

`CON-PRODUCT-CURRENT-SCOPE` says Inbox is not part of the product and its stored records are not shown or used. `BC-INBOX` is deprecated and says Inbox is retired. The running `InboxController` and `openspec/specs/inbox/spec.md` still describe the legacy API. The owner's follow-up explicitly directs this engineering move to continue, preserving the existing behavior. This move does not change the product model or authorize new Inbox behavior; the drift remains for the separate retirement work.

## Intended engineering scope, pending resolution

- Move the Inbox aggregate, handlers, interpreter adapters and persistence into `DomusMind.Modules.Inbox`.
- Introduce `DomusMind.Modules.Inbox.Contracts` for cross-module ports and events; stop direct access through the shared DbContext.
- Move `inbox_items` and `inbox_proposals` into schema `inbox` with a tested reverse migration and module history table.
- Keep the existing paths, verbs, authorization and JSON models through one-file Minimal API use cases if preserving the legacy API is authorized.
- Remove Inbox from `architecture/modules-not-yet-moved.txt` only when the move is complete.

## Open gaps at proposal time

- Product authority: the owner has directed preservation of the legacy API for this engineering move. Retirement work remains separate.
- Chats stages assistant proposals through an Inbox event handler that reads Chats, Calendar and Lists tables. Contract ports are needed before its handler can move.
- Approved Inbox proposals dispatch Calendar, Tasks and Lists commands. Their public Contracts ports and event reaction location need to preserve the existing order and failure semantics.
- Inbox commands currently use the shared DbContext and event log writer. `EventLogWriter` saves only the shared DbContext; an Inbox handler using its own DbContext would leave aggregate changes unsaved unless both contexts enlist in one transaction. The ADR-0023 and ADR-0025 obligation remains open until code and atomicity tests exist.
- Two tables, their ownership relationship, indexes and any later foreign keys require a PostgreSQL Up/Down test with synthetic rows.
- Endpoint and OpenAPI parity, analyzer rules DMARCH001-006, architecture tests, zero-warning build and full PostgreSQL test suite remain unverified.
- A production backup and rollback rehearsal remain operator work.
