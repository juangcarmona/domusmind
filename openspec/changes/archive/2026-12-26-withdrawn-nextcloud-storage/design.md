# Design

<!-- pdac-scope: cited -->

Nextcloud documentation was read on 25 December 2026. Where a page is silent, this design says so and turns the point into a qualification test against a real Nextcloud (slice 3 and slice 6) instead of an assumption.

<!-- pdac:cite id="BR-DOCUMENT-WHO-MAY-ASK" digest="sha256:5a4a20175fb3c0429096db5e5f1571449c78ee3a235ee9bc48cebde8aa807d7a" -->
<!-- pdac:cite id="BR-DOCUMENT-FOLLOWS-ITS-FILE" digest="sha256:1243a42797df86f21f70cc0d6c5f968b629a6c646e6ae517996d14b4385c26f8" -->
<!-- pdac:cite id="FR-DOCUMENTS-ONE-ACCOUNT" digest="sha256:fcdf35abb6d8e23b0f36f3ce535c75ca9f4a8aa56bebc78f37fc3fe17d7d8a5e" -->

## Starting point in the code

- `IDocumentStorage` (Documents.Contracts) mixes four jobs: staging and opening PDFs (synchronous `OpenPdf`, `Promote`), purging, the deletion ledger and the access snapshots. `PrivateDocumentVolume` implements all four on a local directory and a second ledger directory.
- The aggregate `HouseholdDocument` owns grants and "share with whole family". Revisions carry a local revision id, length and digest.
- Registration saves bytes, then commits the aggregate, then queues indexing; the creation request id already makes a repeated registration idempotent.
- Telegram imports, group answers, the synopsis and index workers call the storage port directly.

## Resolved owner decisions (25 December 2026)

1. Web upload and DomusMind-side sharing stay during the transition, in the managed area.
2. Public link, e-mail, federated and Talk shares are not used.
3. The technical account carries out a member's save, move or rename when the computed audience allows it.
4. Nextcloud's default trash and version retention applies and is documented.
5. Capacity is an operator input in the private infrastructure repository.

## Fixed by the owner

Nextcloud holds the files and who can open them. DomusMind keeps identity, relationships, audience, revisions and processing state. No migration, private volume retired, empty start. Backups are encrypted and versioned and cover Nextcloud data, database and configuration, the DomusMind databases and the removals ledger, restored separately, with the copy going to the second home over the private network.

## Question 1: how DomusMind learns in time that a file or a permission changed

| Option | What the documentation says | Verdict |
| --- | --- | --- |
| A. Scan by `PROPFIND` and shares | WebDAV exposes `oc:fileid`, `getetag` and `oc:permissions` per file; `Depth: 0` limits a listing; shares of a folder, including nested ones, come from `GET /shares?path=...&subfiles=true`. ([WebDAV basics](https://docs.nextcloud.com/server/latest/developer_manual/client_apis/WebDAV/basic.html), [OCS Share API](https://docs.nextcloud.com/server/latest/developer_manual/client_apis/OCS/ocs-share-api.html)) | Authoritative, simple, needs no extra service. Delay is the scan interval |
| B. `webhook_listeners` to a DomusMind endpoint | A bundled app that posts node events (created, written, deleted, renamed, copied, restored) to an HTTP endpoint; registration needs an administrator; dispatch runs as background jobs, by default every 5 minutes, and can be sped up with dedicated workers. The page says nothing about authentication headers, retries, or share events. ([webhook_listeners](https://docs.nextcloud.com/server/latest/admin_manual/webhook_listeners/index.html)) | Useful as a hint. Not an authority: delivery guarantees are undocumented and share changes are not confirmed to be covered |
| C. `notify_push` | Notifications are "best effort"; an update may happen without a notification and a notification may arrive with no change; clients must still poll. Events go to the authenticated user, and `notify_file_id` carries file ids only when the server knows them. Needs Redis and a push daemon. ([notify_push](https://github.com/nextcloud/notify_push), [protocol](https://github.com/nextcloud/notify_push/blob/main/DEVELOPING.md)) | Rejected: per user, not for a service watching a household, and it guarantees nothing |
| D. Activity API | Per user, paginated with `since`; the page confirms `file_created` and `file_changed` and does not list deletions or shares. ([Activity v2](https://github.com/nextcloud/activity/blob/master/docs/endpoint-v2.md)) | Rejected as a source: incomplete for removals and shares |

**Recommendation: A as the authority, B as an optional hint.** A scan lists each root with one `PROPFIND`, compares `oc:fileid` and `getetag` with the provider references, and reads the shares of each root once. It runs on a schedule, at start and after a restore, and Documents reads stay closed until the first scan after a start has ended. A hint only schedules a targeted check of the named path. Correctness does not depend on B, so slice 7 ships B as a separate commit that can be removed.

"At once" in BR-DOCUMENT-FOLLOWS-ITS-FILE and BR-DOCUMENT-WHO-MAY-ASK is met by confirming on use, not by the scan: the core checks the file id, etag and audience of every document it is about to use (one `PROPFIND` and one cached-or-live share read), so a revocation is effective at the next question whatever the scan interval is. The scan keeps lists, search results and derived data fresh. The check count per answer is bounded by the evidence limit (about ten distinct documents); slice 6 measures the latency and sets the budget.

## Question 2: how files are saved and moved for the member who asks

| Option | Evidence | Verdict |
| --- | --- | --- |
| A. One technical account; DomusMind checks the member's right itself | The account owns a managed area and receives known-folder shares. Nextcloud has no documented call that returns another user's effective rights; the account only sees its own `oc:permissions` | Chosen by the owner for reads, intake, managed writes and a member's save, move or rename. Rights of a member are computed from shares (question 3) |
| B. Per-member app passwords through Login flow v2 | The member opens a login URL, approves, and the client receives an app password once; the member can revoke it. The page does not say whether it works for accounts that only use single sign-on. ([Login flow v2](https://docs.nextcloud.com/server/latest/developer_manual/client_apis/LoginFlow/index.html), [device passwords](https://docs.nextcloud.com/server/latest/user_manual/en/session_management.html)) | Gives Nextcloud's own answer, but asks every member to link an account, which FR-DOCUMENTS-ONE-ACCOUNT says to avoid, and needs a secret per member. Not chosen: the owner decided on the technical account |
| C. The member's own single sign-on token | `user_oidc` validates bearer tokens for API calls; the page does not say whether WebDAV is covered, whether tokens from another client are accepted, or anything about token exchange. Background work has no member token. ([user_oidc](https://github.com/nextcloud/user_oidc)) | Not recommended before a spike proves each of those points |

**Recommendation: A.** The technical account is a regular account, not an administrator. It is a group administrator only of the family groups that must be expanded (the Provisioning API lets group administrators query the groups they manage, [overview](https://docs.nextcloud.com/server/latest/admin_manual/configuration_user/user_provisioning_api.html)). Its app password is a deployment secret, rotated by creating a new one before deleting the old. DomusMind maps a member to a Nextcloud user through the same stable identity claim that [ADR-0013](../../../docs/architecture/09-architecture-decisions/ADR-0013-production-oidc-and-explicit-access-binding.md) binds, configured as the user id mapping of `user_oidc`; slice 6 verifies the mapping with a test user rather than computing the identifier.

Owner decision 3 applies: the technical account saves, moves or renames for a member only when the computed audience gives that member the right (`create` to save, `update` to rename or move) and the technical account holds the same right through a share. If either is missing, or the audience is unconfirmed, the request is refused and says why. The change must also be one the member confirms first (BR-DOCUMENT-FILE-CHANGES-CONFIRMED) and a move that changes who can open the file is announced before the confirmation. Deleting on request is not covered by the decision and stays out.

## Question 3: how Nextcloud permissions map to the DomusMind audience

The OCS Share API gives type (user, group, circle, public link, e-mail, federated, Talk), recipient, permission bits (read 1, update 2, create 4, delete 8, share 16) and, for a path, `reshares=true` (all shares of the file) and `subfiles=true` (shares of everything in a folder). Team folders (`groupfolders`) add advanced permissions with allow and deny per file and folder, listed through their own API and `occ`. ([groupfolders](https://github.com/nextcloud/groupfolders))

| Option | Verdict |
| --- | --- |
| A. Compute the audience from shares and group membership, as a versioned snapshot, and confirm on use | Recommended |
| B. Ask Nextcloud as each member every time | Needs question 2 option B; a group conversation would need every participant's credential |
| C. Keep DomusMind's own readers and push them to Nextcloud | It is the current model and contradicts the owner's decision for known folders. It is kept only for the managed area, where DomusMind is the owner of the files and writes the shares |

**Rules of the computation.**

1. A member's audience on a file is the union of the owner, the shares on the file and on each ancestor, with groups expanded to their current members. A share only adds readers, so nesting cannot narrow access; a deny can only come from Team folder rules.
2. Rights are the permission bits of the share. `create` is needed to save into a folder.
3. Public link, e-mail, federated and Talk shares are ignored as decided by the owner: a file whose audience includes one is not used. Any other share type that is not a user or a group, any attribute that blocks download, any Team folder rule that DomusMind cannot evaluate, and any error leave the audience unconfirmed. Unconfirmed means not used, and the screen says so.
4. The snapshot carries a version and the revision of the file it was computed for; the live check on use compares both.
5. For the managed area, the chosen readers are written as read-only user shares and read back; a difference between the written and the read set is an error, not a repair.

Known risk: the computation can disagree with Nextcloud's own evaluation. Slice 6 holds a table of cases run against a real server (user, group, nested, read-only, revoked, link, mail, Team folder deny, group membership change), and only cases in the table are accepted as confirmed.

## Question 4: provider outage, partial transfer and duplicate intake

| Case | Options | Recommendation |
| --- | --- | --- |
| Outage | (a) answer from remembered passages; (b) fail closed and say the files are unavailable; (c) queue the question | **(b)**, as BR-DOCUMENT-FOLLOWS-ITS-FILE says. Writes and intake are queued as durable work with retry and a deadline; the Documents screen shows "unavailable since ..." |
| Partial transfer | (a) upload straight to the final name; (b) stage and promote; (c) chunked upload | **(b)**: `PUT` to a staging name, verify the digest, `MOVE` to the final name with `Overwrite: F`, record the reference. The `MOVE` is the only step that makes a file visible. Chunked upload v2 (`MKCOL`, numbered chunks, `MOVE` of `.file`, abandoned folders expire after 24 hours) is used only above a threshold, which the 10 MiB pilot limit does not reach. ([chunking](https://docs.nextcloud.com/server/latest/developer_manual/client_apis/WebDAV/chunking.html)) A journal row written first lets restart tell "staged", "promoted" and "recorded" apart |
| Duplicate intake | (a) deduplicate by content digest; (b) deduplicate by provider identity and request; (c) no deduplication | **(b)**. The same creation request id saves once (already true in code); the same `oc:fileid` and etag is the same revision; the same content in two files is two documents, so nobody learns that another person has a file. A digest verifies a transfer and never merges documents |

`OC-Checksum` is stored on `PUT` without validation, and `X-Hash` asks the server to compute SHA-256 and return it in `X-Hash-SHA256`. ([WebDAV basics](https://docs.nextcloud.com/server/latest/developer_manual/client_apis/WebDAV/basic.html)) The adapter therefore compares its own digest with `X-Hash-SHA256` and, when the header is missing, downloads and hashes once before promoting. A qualification test records which of the two the pinned version supports.

## Data added to the Documents schema

| Table | Purpose |
| --- | --- |
| `file_refs` | `document_id`, `revision_id`, provider instance, `file_id`, etag, sha256, length, source generation, state (`present`, `suspended`, `gone`) |
| `file_operations` | Journal of saves and moves: idempotency key, kind, state (`planned`, `staged`, `promoted`, `recorded`, `failed`), staging name, final name, attempts, timestamps; written with the work item |
| `audience_snapshots` | `document_id`, version, file revision, members and rights, computed at, `confirmed` flag |

The access snapshots and the deletion ledger now in the storage port move here and to `IRemovalLedger`; the retired private ledger root disappears with the volume. No other module reads these tables ([ADR-0023](../../../docs/architecture/09-architecture-decisions/ADR-0023-own-assembly-and-schema-per-new-module.md)). Commands keep the decorator chain ([ADR-0025](../../../docs/architecture/09-architecture-decisions/ADR-0025-run-commands-and-queries-through-a-fixed-decorator-chain.md)); the Nextcloud call is made by a work item or after the transaction, never inside a database transaction.

## Removal and return

A file that disappears, enters the trash, leaves the known folders or loses its audience is moved to `suspended` in the same transaction that writes the removal record. Derived data is purged by the Knowledge module's own reconciliation ([ADR-0027](../../../docs/architecture/09-architecture-decisions/ADR-0027-keep-removals-in-a-core-wide-ledger.md)). If the same file id comes back, the document is the same and its source generation increases by one, so a record from before the removal cannot block it and an older restore cannot reuse it. Whether a file restored from the trash keeps its `oc:fileid` is not documented; slice 3 tests it, and if not the file returns as a new document.

## Backup and restore

The five sets are Nextcloud data, its database, its configuration, the DomusMind databases (core and agents) and the removals ledger on its own cluster. Backups are encrypted and versioned. The copy goes to the second home over the private network, and the keys are outside both machines ([QR-DOCUMENTS-RECOVERY](../../../docs/product/model/requirements/quality/qr-documents-recovery.md)). Restore order: ledger untouched, DomusMind databases, Nextcloud, then the scan, then Documents reads open. A backup of Nextcloud and one of DomusMind taken at different moments are inconsistent by design, and the scan is what makes that safe. Host-specific data stays in the private infrastructure repository.

## Retention

Trash and old versions follow Nextcloud's defaults (decision 4). Slice 8 writes the effective values of the pinned version into the deployment view, and the backup size estimate counts them. An older restore never exposes a trashed or older version as current, because the scan decides what is present.

## Malware scanning

[QR-DOCUMENTS-FILE-SAFETY](../../../docs/product/model/requirements/quality/qr-documents-file-safety.md) asks that a file that could not be scanned is never read. Nextcloud's antivirus app checks on upload; this design does not know a documented way for a client to learn that a particular file was scanned. This is recorded as a gap in section 11 and belongs to the known-folder work. In this change every managed file is validated by DomusMind's own PDF checks and bounded extraction limits, as today.

## Open technical qualifications

Run in slice 3 and 6 against a pinned Nextcloud: file id kept on rename and on move between folders; file id after restore from the trash; etag change on write; `X-Hash-SHA256` support; whether a recipient with the share right sees all reshares of a file; effect of Team folder deny rules on the share listing; behaviour of `Overwrite: F` as a 412; lock behaviour (423) during a scan; maximum `PROPFIND` size for a household.
