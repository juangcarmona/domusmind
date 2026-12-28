# Design

<!-- pdac-scope: none reason="Engineering assessment only; product behavior is unchanged." -->

The Languages move in `issue-474-first-module-move` and commit `0d3fbfc3` is the structural template. ADR-0023 governs assembly, Contracts, schema and DbContext ownership; ADR-0024 governs analyzers and architecture tests; ADR-0025 governs the dispatcher chain; ADR-0026 governs one-file endpoints. Architecture sections 05 and 08 describe module composition and crosscutting behavior.

Inbox has two owned tables, `public.inbox_items` and `public.inbox_proposals`, with a proposal-to-item foreign key. Its handlers also read Chats, Calendar and Lists data and dispatch commands in other modules. Moving only the aggregate and table mapping would leave those direct dependencies in place. The intended boundary needs explicit ports for those reads and commands, plus event-based reactions. The module migration would move both tables with `ALTER TABLE ... SET SCHEMA inbox` and reverse both moves in dependency order.

For writes with domain events, `EventLogWriter` obtains the core transaction and asks an Inbox commit participant to enlist `InboxDbContext` on the same connection and transaction. The module saves its tracked aggregate before the core event log is saved and events are dispatched. Failure rolls back both writes. The participant is selected by aggregate type; unrelated event writes keep their existing path.

The current product model excludes Inbox. The owner's follow-up directs this engineering move to preserve the legacy API while retirement work remains separate. No spec delta is added because the move changes no behavior.
