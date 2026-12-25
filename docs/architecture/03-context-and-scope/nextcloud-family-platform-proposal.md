---
title: Proposed Nextcloud role in the family platform
description: One operational original, household authorization in DomusMind and derived knowledge in Yaker and Herd.
---

# Proposed Nextcloud role

> **Note, 23 December 2026.** The approved definition makes Nextcloud the owner of the family's files and of who can open them. This proposal gives that role to DomusMind, so [#445](https://github.com/juangcarmona/domusmind/issues/445) must replace or withdraw it.

Proposal for owner review. No installation, migration, original deletion or architecture acceptance is implied. Tracking: [DomusMind #248](https://github.com/juangcarmona/domusmind/issues/248), [Product Change](../../product/changes/superseded/chg-document-storage-provider/change.md) and [infra #29](https://github.com/juangcarmona/infra.homelab/issues/29).

## Proposed ownership

Nextcloud would store managed document originals and provide personal files, photos and videos on Node-Home. DomusMind would retain document identity, household relationships, current audience, revisions, processing state and lifecycle. Yaker would store derived searchable content. Herd would receive admitted evidence rather than general Drive credentials.

Each managed document would have one operational original. There would be no mirrored original directory in DomusMind. Recovery backups, retained versions, user downloads, Telegram's external copy and bounded processing temporaries are separate, explicit copies; universal physical deduplication is not promised.

Managed originals would remain private to a technical account and be opened through authenticated DomusMind operations. Personal Nextcloud files and media would retain Nextcloud's permissions and would not automatically enter Yaker. A shared Keycloak login would not grant either application access to the other's files.

## Logical and physical boundaries

```mermaid
flowchart LR
    accTitle: Logical and physical boundaries of the proposed Nextcloud-backed document storage
    User[Family member] --> Telegram[Telegram]
    User --> Web[DomusMind web]
    User --> Personal[Nextcloud personal files and media]
    subgraph Home[Node-Home]
        DM[DomusMind: rules, permissions and document identity]
        Adapter[Documents module: private storage adapter and intake jobs]
        NC[Nextcloud: managed original bytes]
        Ledger[Independent access and deletion history]
        DM --> Adapter --> NC
        DM --> Ledger
    end
    subgraph Bastion[Bastion]
        Y[Yaker: derived retrieval]
        H[Herd: admitted page processing and answers]
    end
    Telegram <--> DM
    Web --> DM
    DM <--> Y
    DM <--> H
    NC -. coherent encrypted backup .-> Backup[Second home: proposed recovery target]
    Ledger -. current denial history .-> Backup
```

The adapter would belong to DomusMind's Documents module, not a new microservice. Nextcloud would need its supported database, background work and cache/locking configuration, with logical accounts and tables separate from DomusMind. No direct writes into its internal data directory or synchronization of that directory are proposed. Version, image, exposure and capacity must be qualified during implementation.

## Intake, questions and failure handling

| Entry or operation | Proposed behavior |
| --- | --- |
| Telegram or DomusMind upload | Save the admitted immutable original through the adapter before inference. Record durable identity/revision and processing state, then extract/index under current permissions. |
| Linked per-person Nextcloud intake | Bind a stable provider identity and a private intake location to an explicit destination audience. A deposit is not inferred consent to disclose to the household. |
| Intake inside the same technical account/storage | Use a supported move where possible; accepted input leaves the intake location. A rejected file stays there with an inspectable result. Cross-account/provider moves require an explicit transfer or reference decision. |
| External Drive reference | Keep an explicit external reference and provider access limitations. Do not silently download another person's files or claim local recoverability. |
| Document question | DomusMind selects current authorized revisions; Yaker retrieves admitted evidence; Herd processes bounded evidence. DomusMind rechecks audience/revision and builds authenticated original/page links. |
| Replacement or access change | Fence jobs and answers by exact document/file revision, provider version/ETag and current policy. A synopsis cannot become citation evidence. |
| Restriction or deletion | Current policy and independent denial history block reads and indexing while provider cleanup/retrieval retirement completes. An old database restore cannot grant access before reconciliation. |
| Provider or database failure | Report unavailable or pending work and reconcile durable receipts. Never mark intake complete merely because one side of a move/SQL operation succeeded. |

Intake identity must include provider instance, bound intake location, file identity and revision. Repeated notifications/scans must not duplicate documents. A digest helps verify transfer integrity; it does not authorize deduplication across people. The adapter needs asynchronous remote I/O; replacing a local path in `DocumentStorage.cs` is insufficient.

## Capacity and recovery

The source discussion considered an initial 80 GiB personal/media budget, conditional on measured Node-Home capacity and a coherent backup in the second home. This is a proposed operating budget, not an increase to the current document pilot's 10 MiB/file and 100 MiB/household limits. Format expansion and larger extraction budgets need separate product decisions.

Recovery must coordinate Nextcloud data/database/configuration, DomusMind metadata and the latest independent denial/retirement history. Use encrypted, versioned backup over the existing private network and qualify actual restore, current access and original digests. A backup copy is deliberately separate from the single operational original. Provider versions and trash must have explicit retention; none should be mistaken for completed physical erasure.

Camera recording, universal OCR, visual/media search and video indexing are separate deliveries. Adding Nextcloud does not supply these capabilities or solve school-menu extraction.

## Proposed migration

1. Inventory active document IDs, revisions, audience, size, digest and retained denials without exporting household text into reports.
2. Take a coherent checkpoint and bound the document-write interruption. Keep unrelated household operations available where independent.
3. Transfer admitted originals to the private managed area and verify size/digest. The temporary transfer-copy window is explicit.
4. Commit durable provider receipts while preserving document IDs, revisions and citations. Reconcile or roll back partial transfers; never enable two writable original providers.
5. Verify authorized reads from the new provider before retiring operational local copies. Retain the declared recovery backup; reverting after local retirement requires restoring it.
6. Reconcile current restrictions, deletions and published revisions before reopening writes. A storage move alone does not require reindexing unchanged content/revisions.

## Review before implementation

Approve provider selection, managed versus personal access, linked intake, quotas, backup capacity and migration boundaries in the canonical Product Change and an ArcShape decision. Demonstrate duplicate intake, a substituted revision, provider outage, revocation during processing and an older restore that does not revive deleted data. The current local volume remains the production provider until a separately qualified migration.

## Source proposal

The original discussion was preserved without loss at [DomusMind `1b1dcab7`](https://github.com/juangcarmona/domusmind/blob/1b1dcab755cb2386943040f8a8dcc8a96c941aa0/docs/architecture/03-context-and-scope/nextcloud-family-platform-proposal.md). This English review keeps its provider, access, capacity, migration and recovery boundaries; implementation remains proposed.
