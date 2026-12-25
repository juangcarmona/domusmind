---
id: ADR-0029
title: Store family files in Nextcloud behind an asynchronous storage port
status: Proposed
date: "2026-12-25"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0029: Store family files in Nextcloud behind an asynchronous storage port

**Proposed. The owner has not accepted this record and it binds no change.** It refines [#248](https://github.com/juangcarmona/domusmind/issues/248) and answers row B5 of the [platform decision brief](../../engineering/platform-445-decision-brief.md). The options, evidence and cited Nextcloud pages are in the [design of the OpenSpec change](../../../openspec/changes/issue-248-nextcloud-storage/design.md).

## Context

The owner decided on 23 December 2026 that Nextcloud holds the family's files and who can open them. On 25 December 2026 the owner said that previous data does not matter: there is no migration of existing documents, the current private volume is retired and the new storage starts empty. DomusMind keeps document identity, household relationships, audience, revisions and processing state.

Today `IDocumentStorage` is synchronous for reads, owns a local directory and also carries the deletion ledger and the access snapshots, which sit in a separate volume. A restore of the Documents database cannot be trusted alone: the product requires that a restored backup never brings back a document whose file is gone or no longer shared. Nextcloud has no documented call that answers "may member X open file F" for a third party, its change notifications are best effort, and the product forbids a second set of file permissions in DomusMind.

## Owner answers of 25 December 2026

The owner answered the product questions of the refinement. They are inputs to this record, which stays Proposed until the owner accepts it separately.

1. Web upload and DomusMind-side sharing stay during the transition, in the managed area.
2. A file shared by public link, e-mail, federation or Talk is not used.
3. The technical account may carry out a member's save, move or rename when the computed audience allows it.
4. Nextcloud's default retention of the trash and of old versions applies and is written down in the deployment view.
5. The capacity budget is an operator input held in the private infrastructure repository.

## Decision

1. **One storage port, asynchronous, with two adapters.** `IFileStore` in `DomusMind.Modules.Documents.Contracts` stages, promotes, opens, moves and deletes a file and reports its provider identity. The production adapter speaks WebDAV and the OCS Share API to Nextcloud. An in-memory adapter serves tests. The local volume adapter is deleted with the volume; nothing in production writes originals to a local directory.
2. **A provider file is identified by the instance, the file id and the revision.** The identity is `oc:fileid`; the revision is the pair of `getetag` and a SHA-256 that DomusMind computed or verified. A document keeps its own id and gains a provider reference. Two files with identical content are two documents: no deduplication across people or folders.
3. **One technical account, never a member's credential.** DomusMind reaches Nextcloud as a dedicated account with an app password held as a secret of the deployment. It owns a managed area and receives known-folder shares. It is not an administrator; it is a group administrator only of the family groups it must expand. No member credential is stored, requested or used in this decision. It may save, move or rename a file for a member only when the computed audience gives that member the right (`create` to save, `update` to rename or move) and the account itself holds that right through a share.
4. **The audience is a derived, versioned snapshot of what Nextcloud says,** never an editable DomusMind record. For a managed document DomusMind writes the shares through the OCS Share API as the owner and then reads them back. For a known folder it reads the shares, including nested and group shares, and expands groups. A share type that cannot be resolved to members (public link, email, federated, Talk, an unknown type) makes the audience unconfirmed. An unconfirmed audience is never used, as BR-DOCUMENT-WHO-MAY-ASK requires.
5. **A document is confirmed live when it is used.** Before a document supports an answer, a citation or a download, the core checks with Nextcloud that the file id still exists at the expected revision and that the audience still contains the asking people. If Nextcloud does not answer, the document is not used and the answer says the files are unavailable. The snapshot only narrows lists and searches.
6. **Change is detected by reconciliation, with notifications as hints.** A scheduled scan of the known roots and the managed area, by file id, etag and shares, is the authority. The `webhook_listeners` app may trigger an early targeted check; `notify_push` is not used. A hint is never believed without a check, and a missing hint costs only delay. The scan also runs at every start and after every restore, and reads of Documents stay closed until it has finished once.
7. **Writes are journalled, staged and verified.** Every save or move has a durable operation row, written in the same transaction as the work item ([ADR-0018](ADR-0018-durable-work-in-postgresql.md)), with an idempotency key, before the first byte is sent. Bytes go to a staging name in the managed area and are promoted with `MOVE` and `Overwrite: F`; the digest is verified; the row then records the provider reference. A restart reconciles each open row by looking at the staging name and the final name. A name collision never overwrites.
8. **Provider-side loss follows the ledger.** A file that is deleted, in the trash, moved out of the known folders or no longer shared is blocked at once, its derived data is purged, and a removal record naming the source is written to the ledger ([ADR-0027](ADR-0027-keep-removals-in-a-core-wide-ledger.md)). If the file returns, the document is read again under a new source generation, so an old restore cannot reuse the withdrawn source. The Documents deletion ledger and access snapshots leave the storage port and the private volume.
9. **Backups are encrypted and versioned and cover five sets:** Nextcloud data, its database, its configuration, the DomusMind databases and the removals ledger, which is restored separately. The copy goes to the second home over the private network. Restore order: ledger untouched, then DomusMind databases, then Nextcloud, then the scan of decision 6 before reads open. Host data stays in the owner's private infrastructure repository.

## Alternatives considered

- **Per-member credentials for every operation.** It would give Nextcloud's own answer, but members would have to grant DomusMind access, which conflicts with FR-DOCUMENTS-ONE-ACCOUNT, and background work has no member session.
- **A shared folder on disk.** It bypasses Nextcloud's permissions and versions, and the brief's own rule is not to write into its data directory.
- **`notify_push` as the change feed.** It is per user, best effort and may notify without a change; it cannot be the authority.
- **DomusMind-owned grants with Nextcloud as bytes only.** It is the current model and contradicts the owner's decision that Nextcloud holds who can open a file.
- **Keep the private volume and add Nextcloud later.** Two providers writable at once is forbidden; the owner chose to start empty.

## Consequences

- The port, the adapter and the ledger move are three separate, testable changes; no behaviour changes until the cutover slice.
- Documents reads cost one or two Nextcloud calls per used document. The slice measures this at household volume and fixes a budget.
- Computed audience can differ from Nextcloud's own evaluation (ACL denies, nested shares, attributes). A qualification suite against a real Nextcloud pins each case, and unknown cases fail closed.
- Acting for a member (save, move, rename) is limited to what the technical account holds and what the computed audience allows. Deleting on request is not covered by the owner's answer and stays out.
- Nextcloud's default retention of trash and versions applies; the backup copies both, so they count in its size.
- The cutover is empty by decision: the private volume is retired and no document is migrated.
- A Nextcloud outage makes documents unavailable, not stale. Everything else in DomusMind keeps working.

## References

- [ADR-0017](ADR-0017-platform-containers.md), [ADR-0018](ADR-0018-durable-work-in-postgresql.md), [ADR-0023](ADR-0023-own-assembly-and-schema-per-new-module.md), [ADR-0025](ADR-0025-run-commands-and-queries-through-a-fixed-decorator-chain.md), [ADR-0027](ADR-0027-keep-removals-in-a-core-wide-ledger.md)
- [Proposed Nextcloud role](../03-context-and-scope/nextcloud-family-platform-proposal.md) and the [target context](../03-context-and-scope/platform-target-context.md)

<!-- pdac:cite id="BR-DOCUMENT-WHO-MAY-ASK" digest="sha256:5a4a20175fb3c0429096db5e5f1571449c78ee3a235ee9bc48cebde8aa807d7a" -->
<!-- pdac:cite id="BR-DOCUMENT-FOLLOWS-ITS-FILE" digest="sha256:1243a42797df86f21f70cc0d6c5f968b629a6c646e6ae517996d14b4385c26f8" -->
<!-- pdac:cite id="FR-DOCUMENTS-ONE-ACCOUNT" digest="sha256:fcdf35abb6d8e23b0f36f3ce535c75ca9f4a8aa56bebc78f37fc3fe17d7d8a5e" -->
<!-- pdac:cite id="QR-DOCUMENTS-RECOVERY" digest="sha256:b501f0f1eb2a0a10044df2d8863e75d1a60a6e8ddece0c5ab96b4a84ce8c7b56" -->
<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->
