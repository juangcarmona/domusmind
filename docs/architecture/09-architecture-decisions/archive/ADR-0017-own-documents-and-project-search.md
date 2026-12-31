---
id: ADR-0017
title: Own household documents and project only permitted search evidence
status: Proposed
date: "2026-12-21"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0017: Own household documents and project only permitted search evidence

Archived on 23 December 2026 when the ADRs were renumbered. Not carried over: a proposal that was never accepted. Numbers in this file use the old numbering.

> **Note, 23 December 2026.** The approved definition makes Nextcloud the owner of the family's files and of who can open them. This proposal gives that role to DomusMind, so [#445](https://github.com/juangcarmona/domusmind/issues/445) must replace or withdraw it.

## Context

The accepted Assets definition supports authorized document references. The owner wants both uploaded originals and external references, with a January school menu and contracts as distinct examples. DomusMind's Yaker client currently has split service grants and a synthetic development receipt. Yaker's current reader grant applies to a whole consumer and domain and does not encode household document permissions.

## Decision

Propose a Household Documents module inside the DomusMind deployment. Its PostgreSQL metadata owns document IDs, versions, provenance, explicit document grants, index enrollment and withdrawal status. Documents owns the typed Document association. Assets owns target meaning and independently authorizes access to its projection. The initial reference-only Asset Document behavior remains available under its accepted product scope. Store uploaded bytes on an application-managed private volume of the home server with opaque immutable keys and a storage port. Serve them only through an authorized application endpoint. Drive and other external references retain their originals and permission checks at the provider. Start with metadata-only external references and an allowlisted format such as PDF for uploads, subject to acceptance.

Use staged writes, validate type, enforce bounded size and safe download headers. Stage outside the web root on the same filesystem and quarantine until approved structural validation and scanning pass. Validate storage key, not client filename, when resolving a path. Keep requests bounded at ingress and while streaming. Persist an available revision only after the validated immutable file is durable, using an atomic promotion within the volume and a subsequent PostgreSQL transaction. A stable upload identity scopes retries to one member and operation. Reconcile orphans and interrupted uploads with a grace window covering live staging and concurrent retries. Keep the existing revision available after a failed replacement. Record withdrawal in the authoritative metadata before cleaning up bytes or projections. Agree on retention, protected backup, and recovery of database, files and revocation state before taking custody of sensitive originals.

Index only expressly enrolled text as a private derivative under a separate consumer/domain when required. Reuse persisted events and a bounded publisher with stable source keys, exact revisions, restart reconciliation and independent reader and writer grants. Use an authenticated application locator without expiring provider tokens. Compute authorized revisions before search and require filtering before ranking in a restricted Yaker collection. Recheck current permissions and revision before returning excerpts or serving originals. Exclude content when current external source authorization cannot be established. Present authorized metadata and original-download status independently of indexing.

## Candidate implementation

The synthetic pilot stages structurally valid PDFs into a private volume and keeps ownership, grants and revisions in PostgreSQL. It preserves superseded bytes and authorizes downloads of the current revision. Typed Asset links and exact-revision restricted Yaker search have synthetic evidence under their own eligibility checks. See [candidate readiness](../../../product/changes/superseded/chg-household-documents/change.md#candidate-readiness).

PdfPig parses synchronously in the web process. Internal isolation, malware scanning and the policy for protecting real originals and derived text at rest remain decisions before real custody. The encrypted backup and isolated restore of the synthetic pilot qualify its recovery procedure.

## Alternatives considered

- External links alone keep custody at the provider and leave the upload journey unserved.
- Yaker as file manager would move source custody, file download policy and household ACLs into the retrieval product.
- Storing bytes in PostgreSQL simplifies a consistent snapshot but puts file traffic, database growth and restore time on the household database. The private volume keeps that work scoped to file storage and needs a coordinated restore.
- A separate document or object-storage service adds an operating dependency. Revisit a storage backend when portability, multi-host writing or measured volume requires it.
- A uniform trial collection can use current Yaker behavior. Keep per-document datasets out of that trial until restricted search is qualified.

## Consequences

- DomusMind owns the recovery contract for originals and metadata. The operator owns the encrypted copies, recovery keys and restore drills. Record a consistent snapshot cut or stop writes while copying; include immutable bytes referenced by that database snapshot, including retained revisions. Restore must replay withdrawals and reconcile indexes before reopening access.
- Assets and document download remain available if the AI host or embeddings are unavailable. An interrupted or uncertain indexing result remains visible as pending or unavailable.
- The first proof uses a synthetic PDF menu and two household members with different explicit access, plus an external reference. Check app and proxy limits, scanner failure, replacement failure and restore before admitting real files. Real sensitive files require approved custody, permissions and recovery.

## References

- [Household Documents Product Change](../../../product/changes/superseded/chg-household-documents/change.md)
- [DomusMind Yaker development integration](../../../integrations/yaker-development.md)
- [Yaker candidate contract](../../../integrations/yaker-household-document-candidate.md)
- [Accepted modular monolith](../ADR-0004-build-a-domain-centric-modular-monolith.md)

<!-- pdac:cite id="FR-ASSETS-REFERENCE-DOCUMENTS" digest="sha256:2ef95bbcdf775970e41a84f2a8cee5356528aaea24d7dea1a111c9497c5af759" -->
<!-- pdac:cite id="CON-PRODUCT-HOUSEHOLD-ASSETS-BOUNDARIES" digest="sha256:cdc3766e60717f042d2a1c5b99f93b4e62ec710bfaa9fa7c4b7fe798d661a659" -->

## Proposed family-administration implementation, 22 December

New family-document scope is explicit and additive; old rows default to their existing private/explicit-grant policy. Family scope follows current membership until an existing Adult manager restricts readers. Upload commits per-revision indexing intent beside metadata; a bounded worker reuses exact Yaker enrollment, retries admission and observes operations without impersonating the uploader. The separate Telegram group approval and final evidence/audience fences remain mandatory.

Deletion has no user archive state. A private application-owned recovery ledger records deletion before the SQL mutation, denies reads even against older restored rows, and drives immutable-file purge and permanent Yaker source retirement. `PUT /v1/domains/{domain}/retired-sources/{key}` is confirmed only by a single `Yaker-Withdrawal-Semantics: source-retirement-v1` on 204; ordinary revision withdrawal remains for index disable/replacement. A missing/unsupported acknowledgement stays pending. Permission restrictions are likewise retained; a positive snapshot is written only after commit and cannot grant beyond the database policy or activate an older database version.

Configure `Documents:DeletionLedgerRoot` as a retained private recovery mount, independent of replacing a restored database/originals snapshot. Its default is `.deletions` below the private originals root for compatibility; restore must preserve/merge the latest ledger rather than overwrite it from an old backup. Losing that ledger loses the post-checkpoint recovery guarantee: keep a recovered deployment quarantined until reconciled. The current-DB authorization checks remain required. These are technical recovery records, not another household role, archive or restoration UI. The owner retains/export-saves the recovery key; a server-local fallback has not been selected.
