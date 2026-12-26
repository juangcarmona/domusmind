---
id: ADR-0027
title: Keep every removal in a core-wide ledger that outlives a restore
status: Accepted
date: "2026-12-24"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0027: Keep every removal in a core-wide ledger that outlives a restore

The owner decided this on 24 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445), after an independent review found that a ledger kept only by the knowledge module could not keep a restored document removed.

## Context

The product requires that a deletion, restriction, withdrawal, expiry or revocation stays in effect after an older backup is restored: "A contract is deleted on Tuesday and Monday's backup is restored on Wednesday. The contract does not appear." A restore brings back the module's own record, not only the passages derived from it. Today domain events between modules are written to the event log but never dispatched ([ADR-0008](ADR-0008-collaborate-across-modules-through-persisted-domain-events.md)).

## Decision

1. **One removal ledger for the whole core,** in its own database with its own logical backup, never restored together with the core database. A cluster-level or point-in-time restore of the core database server must not roll the ledger back: the ledger runs on a separate PostgreSQL cluster, or that kind of restore is not used.
2. **A removal takes effect at once.** The owning module stops serving the content in the same transaction that removes it, and every derived read, such as knowledge search, checks the owning module's current permitted versions through its contracts on each request.
3. **The command that removes writes the ledger first,** then commits its own change. If the commit fails, the extra record only keeps something closed that should be open; the next reconciliation reopens nothing by itself and reports it to the operator.
4. **Every module that holds removable content reconciles against the ledger** when the core starts, after a restore and after an index rebuild: it purges or blocks every record named in the ledger. Reads of that module stay closed until it has applied the latest record; if the ledger cannot be read, they stay closed and the operator is told.
5. **A ledger record names what was removed, never its content.** It grants no access.
6. **Derived data follows its source.** The knowledge module purges passages, summaries and memory derived from a removed source as part of its reconciliation ([ADR-0021](ADR-0021-build-knowledge-on-dotnet-libraries.md)).
7. **Cross-module reactions travel through the queue** in the core database, written in the same transaction as the change ([ADR-0018](ADR-0018-durable-work-in-postgresql.md)), not through in-memory dispatch.
8. **Restore order:** ledger untouched, then the core database, then the agents database. After the agents database is restored, a skill version that waits for a person is checked against the approvals recorded in the core before it is activated.

## Alternatives considered

- **A ledger per module.** Each module would need its own separate store and backup; one ledger with one reconciliation contract is simpler.
- **A ledger inside the core database.** A restore would bring back an older ledger together with the data it protects.
- **Rely on domain events alone.** An event written before a restore is lost with it.

## Consequences

- Removing anything costs one extra write to a second database.
- Every module with removable content implements reconciliation, and an architecture test lists them.
- Starting after a restore takes as long as reconciliation; until it finishes, the affected reads say they are not available.

## Amendments

### Amendment 1 (26 December 2026): restrictions and revocations are member-scoped records

This clarifies decisions 3 to 5; it does not change them. The ledger already lists `restricted` and `revoked` among its reasons, but a record that names only a source closes that source for everyone, so a narrowing of one member's access had no honest way to be written.

1. **A restriction names a source and the member whose access was removed.** It carries the source kind, the source id, the member id and the reason `restricted` or `revoked`. It never names content and never grants access. A restriction that is not about a member, such as the Telegram group-search audience of a document, names a reserved subject in place of the member id.
2. **Restoring access writes a `lifted` record** for the same source and member. The ledger stays append-only; nothing is updated or deleted.
3. **Reconciliation replays a source's records in ledger order.** The net effect is the member's denial: denied when the latest restriction is newer than the latest lift.
4. **A deletion still closes the source for everyone, and a lift never reopens a deleted source.**
5. **Decision 3 applies unchanged.** The command writes the ledger, then commits. If the commit fails, the extra record only keeps a member out; reconciliation reports it and reopens nothing by itself. The member is let back in by a manager listing them again, which writes a lift.
6. **After a restore, reconciliation narrows and never widens.** It narrows every audience the ledger denies. A lift only stops the ledger from denying; the owning module's own restored audience decides the rest.
7. **A derived read still checks the owning module** (decision 2), so a restricted member gets no passage through a derived read: the owning module does not offer them the version. Knowledge ignores member-scoped records when it blocks sources, because they close nothing for anybody else.

## References

- [ADR-0008](ADR-0008-collaborate-across-modules-through-persisted-domain-events.md), [ADR-0018](ADR-0018-durable-work-in-postgresql.md), [ADR-0021](ADR-0021-build-knowledge-on-dotnet-libraries.md), [ADR-0022](ADR-0022-agents-pull-work-and-use-typed-core-tools.md)

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->
<!-- pdac:cite id="QR-PLATFORM-RECOVERY" digest="sha256:71c71b3216c6f51bfeb8a98b26119192a4eb4cd04b648b0ca9f478658ddbc943" -->
