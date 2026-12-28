# Proposal

<!-- pdac-scope: cited -->

## Why

Release readiness ([release-readiness](../release-readiness/proposal.md)) recorded two gaps in section 11 that the first household release should not ship with. A document deleted after a backup came back when that backup was restored, because the Documents module kept its deletion ledger in its own volume and never wrote the core-wide removal ledger of ADR-0027. And the core trusted the whole Compose subnet for forwarded headers, so any container on that network could present itself as the public origin.

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->

No Product Change is needed: the product model already states the behaviour. Part of epic [#442](https://github.com/juangcarmona/domusmind/issues/442).

## What Changes

- Deleting a document writes a `documents` / document id / `deleted` / retired record to the removal ledger through `IRemovalLedger`, before the module commits (ADR-0027 decision 3). A ledger that cannot be written refuses the deletion.
- The Documents module reconciles against the ledger when the core starts, after a restore and while running (`DocumentRemovalGuard`, `DocumentRemovalReconciler`). A document the ledger names is closed to every read through `DocumentAccess`; one that an older restored database or volume brought back is deleted again and its private-volume deletion marker is rewritten, so the existing withdrawal purges its originals and retires its index source. Reads stay closed until the first full pass has applied the whole ledger, and close again if the ledger cannot be read (`IDocumentReadGate`).
- `DeferredObligationTests` lists Documents among the reconciling modules, with its own gate.
- Compose gives `agents-host` a fixed address on the network (`AGENTS_HOST_ADDRESS`) and the network a fixed gateway (`DOMUSMIND_GATEWAY`). The core trusts forwarded headers only from those two addresses, not from the subnet. The release smoke test proves that a throwaway container on the network is refused.

## Open gaps

- Restrictions and withdrawals other than deletion are not written to the ledger. The ledger has no record that narrows an audience or lifts a withdrawal, and a record naming a source closes it for everyone. A reader narrowing (`SetDocumentReaders`) and a Telegram search revocation therefore stay in the access snapshots of the private volume, which an older restored volume brings back. The documents do not say how such a record is written; this needs a decision (a restriction kind in the ledger, or the move of the snapshots with the Nextcloud work, [ADR-0029](../../../docs/architecture/09-architecture-decisions/ADR-0029-store-family-files-in-nextcloud-behind-a-storage-port.md) decision 8).
- A document the restored database does not know (created after the backup) is kept closed by identity, but its files in a volume restored from the same older backup are not there to purge.
- The core still reaches the agents host and a local proxy by fixed addresses; changing `DOMUSMIND_SUBNET` needs the gateway and the agents host address changed with it.
