# Proposal

<!-- pdac-scope: cited -->

## Why

The release gaps change ([release-gaps](../release-gaps/proposal.md)) made a deleted document stay deleted after an older backup is restored, and left one gap open: a reader narrowing and a Telegram search revocation were not in the removal ledger. They lived only in the access snapshots of the private volume, so an older restored volume brought back a wider audience. [ADR-0027](../../../docs/architecture/09-architecture-decisions/ADR-0027-keep-removals-in-a-core-wide-ledger.md) requires that a deletion, restriction, withdrawal, expiry or revocation stays in effect after an older backup is restored.

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->

No Product Change is needed: the product model already states the behaviour. Part of epic [#442](https://github.com/juangcarmona/domusmind/issues/442).

## What Changes

- ADR-0027 gets an Accepted clarification (amendment 1), not a new direction: a restriction is a ledger record that names a source and the member whose access was removed, with the reason `restricted` or `revoked`. Restoring access writes a `lifted` record. Reconciliation replays a source's records in ledger order and the net effect is the member's denial.
- The ledger record and port carry an optional member id and a new reason `lifted`; the `removals.records` table gets a nullable `member_id` column and a check constraint that keeps a lift tied to a member and a member record away from retirement. Migration `AddMemberScopedRecords`.
- `SetDocumentReaders` writes `restricted` for every removed reader and `lifted` for every listed reader the ledger denies. The Telegram search revocation writes `revoked` for the reserved subject `telegram-search`. Both write the ledger first.
- `DocumentRemovalReconciler` replays the member-scoped records into `DocumentRemovalState`; `DocumentAccess` narrows every read, list, download, search, group search and the access snapshots by the net denial, with the owner and manager bypass of a snapshot. It never widens an audience.
- The Knowledge reconciler ignores member-scoped records, because they close nothing for anybody else.

## Knowledge check

A derived read reaches only the versions the owning module permits to the caller (`IPermittedVersionSource`, ADR-0027 decision 2), so a restricted member is never offered the version. Tests prove that a restricted member gets no passage through knowledge search while another member still does. In production no module registers `IPermittedVersionSource` yet, so the scope of knowledge search is empty; the Documents module must apply the same denial when it registers one.

## Open gaps

- No command re-grants Telegram group search after a revocation, so the `lifted` record for `telegram-search` has no writer yet.
- The access snapshots and the deletion marker still live in the internal Documents volume. [ADR-0030](../../../docs/architecture/09-architecture-decisions/ADR-0030-store-family-files-on-a-configured-filesystem.md) keeps them apart from the configured family filesystem.
- `IPermittedVersionSource` has no production registration (see section 11), so the Knowledge check is proved with the contract, not with a Documents implementation.
