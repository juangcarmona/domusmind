---
id: ADR-0030
title: Store family files on a configured filesystem
status: Accepted
date: "2026-12-26"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0030: Store family files on a configured filesystem

The owner selected an operating-system filesystem for family files in [#515](https://github.com/juangcarmona/domusmind/issues/515).
This decision supersedes the proposed [ADR-0029](ADR-0029-store-family-files-in-nextcloud-behind-a-storage-port.md) and updates the file-storage placement in [ADR-0017](ADR-0017-platform-containers.md).

## Decision

- The deployment supplies one family-files root. DomusMind provisions `common`, `input`, `output` and `users` only after it finds the marker on the configured filesystem. The deployment provisions the marker after confirming the intended mount.
- In a single-household installation, a household manager can choose the mounted root or an empty folder within it. DomusMind journals the move of the four directories on that filesystem and resumes an interrupted move before serving files from the new location. The mount itself remains deployment configuration.
- Managed PDFs keep their household and revision IDs. Paths are derived relative to `common`. The Documents module and its existing authorization rules determine who can read the bytes.
- The Family module owns member identity and display names. Documents reconciles one directory per adult or child member from committed Family state. The leaf name combines a normalized display name and the stable member ID. Directory moves preserve contents and never merge two identities. An interrupted case-only move is recoverable from the ID suffix.
- PostgreSQL, application keys and document access snapshots stay in the internal volumes. Recovery keeps the removal ledger independent, as required by [ADR-0027](ADR-0027-keep-removals-in-a-core-wide-ledger.md). The off-host file and database backup qualification belongs to [#454](https://github.com/juangcarmona/domusmind/issues/454). The external family-files installation uses no storage or backup encryption.

## Consequences

The filesystem may be case insensitive. The managed PDF API keeps its current authorization, and an unavailable mount leaves its file operations unavailable. Arbitrary intake from `input`, browsing personal folders through the app and general file administration require later delivery.
