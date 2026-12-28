# Proposal

<!-- pdac-scope: none reason="Assembly and persistence ownership change; the Household Assets product behaviour remains unchanged." -->

## Why

Move the existing Household Assets bounded context under ADR-0023, ADR-0024, ADR-0025 and ADR-0026, using the Languages move in issue #474 as the implementation pattern. The product owner is `BC-HOUSEHOLD-ASSETS`; its existing behavior and HTTP contract remain authoritative. No Product Change or OpenSpec requirement is proposed.

## Scope

- Create `DomusMind.Modules.HouseholdAssets`, with a `DomusMind.Modules.HouseholdAssets.Contracts` assembly because Documents and Telegram consume asset reads.
- Move the asset and location domain code, ten existing HTTP actions, application handlers, configurations, and two tables to the `householdassets` schema with its own DbContext and migrations history.
- Preserve the exact existing routes, verbs, authorization, response shapes, concurrency handling, and event handling. Move events through their existing event mechanism.
- Replace Documents and Telegram direct asset-table reads with a Contracts port. Remove HouseholdAssets from `architecture/modules-not-yet-moved.txt` only after the assembly and tests work.
- Update architecture sections 05 and 11 with the resulting module and residual risks.

## Open gaps dependent on code not yet written

- A shared transaction must cover the module DbContext and the platform event log: the current asset mutation lock and event writer use the core DbContext. The implementation and PostgreSQL test must demonstrate atomic persistence and event dispatch.
- The module currently validates Family membership and Responsibilities areas through core tables. Contracts ports for those reads, or an equivalent existing public port, must be established without a cross-module DbContext read.
- Documents and Telegram currently query `Asset` through the core DbContext. Their replacement port must preserve authorization, filters, ordering, limits, and transaction-visible reads.
- The existing asset table has foreign keys to its parent asset and location; family references are validated by handlers. The migration must keep row data, preserve those constraints, and have a tested Down on PostgreSQL.
- The existing controllers use `ValidateBffAntiForgeryToken` and `CreatedAtAction`. Minimal API equivalents must preserve CSRF behavior and the Location header while keeping the same route and body.
- The ten actions need OpenAPI baseline assertions before conversion and architecture assertions after conversion.
- A production data-copy rehearsal requires an operator-owned backup and is outside this worktree; it remains an explicit deployment gate.
