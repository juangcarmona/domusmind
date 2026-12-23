---
id: CHG-HOUSEHOLD-DOCUMENTS-AND-ANSWERS
type: product-change
title: "Keep household documents and answer questions about them"
status: draft
base-revision: 120f779911d938e8dad292ef1e68b3168349ee78
operations:
  add:
    - BC-HOUSEHOLD-DOCUMENTS
    - BR-DOCUMENT-ACCESS-INTERSECTION
    - BR-DOCUMENT-ANSWER-EVIDENCE
    - BR-DOCUMENT-ASSOCIATION-DOES-NOT-TRANSFER-MEANING
    - BR-DOCUMENT-EXPIRY-DOES-NOT-CREATE-WORK
    - BR-DOCUMENT-HOUSEHOLD-BOUNDARY
    - BR-DOCUMENT-REPLACEMENT-PRESERVES-HISTORY
    - BR-DOCUMENT-SAVE-FROM-GROUP
    - CON-DOCUMENTS-OWNERSHIP-BOUNDARY
    - FR-DOCUMENTS-ANSWER-WITH-EVIDENCE
    - FR-DOCUMENTS-CONTEXTUAL-ASSOCIATIONS
    - FR-DOCUMENTS-METADATA-AND-ACCESS
    - FR-DOCUMENTS-SEARCH
    - FR-DOCUMENTS-UPLOAD-AND-RETRIEVE
    - FR-DOCUMENTS-VERSIONS-AND-LIFECYCLE
    - FR-TELEGRAM-IMPORT-DOCUMENT
    - JRN-DOCUMENTS-LOCATE-AND-USE-PAPERWORK
    - JRN-FAMILY-ASK-THE-PAPERWORK
    - LC-DOCUMENT-READINESS
    - QR-DOCUMENT-ANSWER-QUALITY
    - QR-DOCUMENTS-ACCESS-CONTROL
    - QR-DOCUMENTS-DURABILITY-AND-RECOVERY
    - QR-DOCUMENTS-SEARCH-AND-RESPONSIVE-USE
    - QR-DOCUMENTS-UPLOAD-SAFETY
    - SB-DOCUMENT-ANSWER-CITES-PAGE
    - SB-DOCUMENT-ANSWER-WITHHELD
    - SB-DOCUMENT-FROM-GROUP-NOT-SAVED
    - TERM-DOCUMENT
    - TERM-DOCUMENT-ACCESS-POLICY
    - TERM-DOCUMENT-ASSOCIATION
    - TERM-DOCUMENT-READINESS
    - TERM-DOCUMENT-SYNOPSIS
    - TERM-DOCUMENT-VERSION
    - TERM-EVIDENCE-CITATION
    - UC-DOCUMENTS-ASK-QUESTION
    - UC-DOCUMENTS-ASSOCIATE-WITH-CONTEXT
    - UC-DOCUMENTS-FIND-AND-RETRIEVE
    - UC-DOCUMENTS-MANAGE-ACCESS-AND-LIFECYCLE
    - UC-DOCUMENTS-UPLOAD-AND-DESCRIBE
    - UC-TELEGRAM-IMPORT-DOCUMENT
  modify:
    - BC-HOUSEHOLD-ASSETS
    - CON-PRODUCT-HOUSEHOLD-ASSETS-BOUNDARIES
    - TERM-ASSET-DOCUMENT
  remove: []
unaffected:
  - id: BC-CALENDAR
    cause: CON-PRODUCT-HOUSEHOLD-ASSETS-BOUNDARIES
    relationship: applies-to
    digest: sha256:a365941e30ed9ca7e5a897db9bfbf057484fb0f87caa0c7a2dc4fdb1275c771f
    cause-digest: sha256:43dbe54add3e3629b54b8e1861aba862b6db564b2d46108fbd3249ee3fea9e66
    reason: "The boundary with this area is unchanged. Only the owner of stored files is now named."
  - id: BC-FAMILY
    cause: CON-PRODUCT-HOUSEHOLD-ASSETS-BOUNDARIES
    relationship: applies-to
    digest: sha256:1b48c9a4b2eba0dfb34314f7afbe1b5801e4f8c41e0ab5a586a9e7da57f7ee4f
    cause-digest: sha256:43dbe54add3e3629b54b8e1861aba862b6db564b2d46108fbd3249ee3fea9e66
    reason: "The boundary with this area is unchanged. Only the owner of stored files is now named."
  - id: BC-LISTS
    cause: CON-PRODUCT-HOUSEHOLD-ASSETS-BOUNDARIES
    relationship: applies-to
    digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    cause-digest: sha256:43dbe54add3e3629b54b8e1861aba862b6db564b2d46108fbd3249ee3fea9e66
    reason: "The boundary with this area is unchanged. Only the owner of stored files is now named."
  - id: BC-RESPONSIBILITIES
    cause: CON-PRODUCT-HOUSEHOLD-ASSETS-BOUNDARIES
    relationship: applies-to
    digest: sha256:031c9bd3da1ee33bb97c7f5b66f5d37827db17703653d1b00013680d61c55e58
    cause-digest: sha256:43dbe54add3e3629b54b8e1861aba862b6db564b2d46108fbd3249ee3fea9e66
    reason: "The boundary with this area is unchanged. Only the owner of stored files is now named."
  - id: BC-TASKS
    cause: CON-PRODUCT-HOUSEHOLD-ASSETS-BOUNDARIES
    relationship: applies-to
    digest: sha256:30abcef1a1eaa3f38dfcb0ada4d54bb3a4f83b4b9c50f1ae3d68b0faa4f835d3
    cause-digest: sha256:43dbe54add3e3629b54b8e1861aba862b6db564b2d46108fbd3249ee3fea9e66
    reason: "The boundary with this area is unchanged. Only the owner of stored files is now named."
  - id: CON-PRODUCT-HOUSEHOLD-FIRST
    cause: BC-HOUSEHOLD-ASSETS
    relationship: applies-to
    digest: sha256:40c8628e2f44fba175c52ed382f24022d58756b9784aeb6d53fc21b0348a2792
    cause-digest: sha256:82904ffb4ca82be94cedc81bbda176051106fbb97218f2fd5a957e712bbd8995
    reason: "The obligation concerns asset records, access and history. Stored files belong to Household Documents."
  - id: QR-ASSETS-HOUSEHOLD-PRIVACY
    cause: BC-HOUSEHOLD-ASSETS
    relationship: applies-to
    digest: sha256:80c6fbbf71dfbd18480abf113773da8d4a9e053631b5c5a38a8851cd880fe10e
    cause-digest: sha256:82904ffb4ca82be94cedc81bbda176051106fbb97218f2fd5a957e712bbd8995
    reason: "Assets still handles no uploaded bytes. A linked household document is checked under its own audience as well."
  - id: QR-ASSETS-RECURRENCE-AND-HISTORY
    cause: BC-HOUSEHOLD-ASSETS
    relationship: applies-to
    digest: sha256:c75e6ace4dd9ba5c92566f7619e23b14c583c631921baa9d1d9b4a02fdc937a5
    cause-digest: sha256:82904ffb4ca82be94cedc81bbda176051106fbb97218f2fd5a957e712bbd8995
    reason: "The obligation concerns asset records, access and history. Stored files belong to Household Documents."
  - id: TERM-ASSET
    cause: BC-HOUSEHOLD-ASSETS
    relationship: defined-in
    digest: sha256:893ca63bf2743dca5c3cf4e67505c5da80f4dc8afe9e3b19726f2ff6d6ce0669
    cause-digest: sha256:82904ffb4ca82be94cedc81bbda176051106fbb97218f2fd5a957e712bbd8995
    reason: "The term does not depend on where files are stored."
  - id: TERM-ASSET-LOCATION
    cause: BC-HOUSEHOLD-ASSETS
    relationship: defined-in
    digest: sha256:f75a9a2eab31b3c3f9c5adcc3d62c36b67c7d6dc436a01bc1aa35ea05c099953
    cause-digest: sha256:82904ffb4ca82be94cedc81bbda176051106fbb97218f2fd5a957e712bbd8995
    reason: "The term does not depend on where files are stored."
  - id: TERM-ASSET-OBLIGATION
    cause: BC-HOUSEHOLD-ASSETS
    relationship: defined-in
    digest: sha256:ef2c9ff87db056a0f95d4c2afab9c5f02bbdbf6b761e1e5c325a130bba8e3883
    cause-digest: sha256:82904ffb4ca82be94cedc81bbda176051106fbb97218f2fd5a957e712bbd8995
    reason: "The term does not depend on where files are stored."
  - id: TERM-ASSET-OCCURRENCE
    cause: BC-HOUSEHOLD-ASSETS
    relationship: defined-in
    digest: sha256:19b46e911ef0a2c4e78552f9330312e51306576ba84096133729bf8b9c75e7ff
    cause-digest: sha256:82904ffb4ca82be94cedc81bbda176051106fbb97218f2fd5a957e712bbd8995
    reason: "The term does not depend on where files are stored."
  - id: TERM-ASSET-RECORD
    cause: BC-HOUSEHOLD-ASSETS
    relationship: defined-in
    digest: sha256:1ee83113f35f3abec2fc72510643703ed17e0ced0434c86aa011bc65daa97edd
    cause-digest: sha256:82904ffb4ca82be94cedc81bbda176051106fbb97218f2fd5a957e712bbd8995
    reason: "The term does not depend on where files are stored."
  - id: UC-ASSETS-ARCHIVE
    cause: BC-HOUSEHOLD-ASSETS
    relationship: bounded-context
    digest: sha256:c648445443bab21c8d35f67ef5d961478fe636c37ed7b7fc8fbb7d4007193c8b
    cause-digest: sha256:82904ffb4ca82be94cedc81bbda176051106fbb97218f2fd5a957e712bbd8995
    reason: "The flow uses document references at most. Showing a linked household document adds no step and grants no access."
  - id: UC-ASSETS-COMPLETE-OBLIGATION
    cause: BC-HOUSEHOLD-ASSETS
    relationship: bounded-context
    digest: sha256:d04e414ea5a1a70b050d8c5e1a42e0d56dc610f79e602a827ce18ecbe2a3bbe5
    cause-digest: sha256:82904ffb4ca82be94cedc81bbda176051106fbb97218f2fd5a957e712bbd8995
    reason: "The flow uses document references at most. Showing a linked household document adds no step and grants no access."
  - id: UC-ASSETS-MANAGE-OBLIGATION
    cause: BC-HOUSEHOLD-ASSETS
    relationship: bounded-context
    digest: sha256:9db6f4ab6a7706d3cde20a8de2d59f050d933357c2305236d295b1fb1d1683a7
    cause-digest: sha256:82904ffb4ca82be94cedc81bbda176051106fbb97218f2fd5a957e712bbd8995
    reason: "The flow uses document references at most. Showing a linked household document adds no step and grants no access."
  - id: UC-ASSETS-REGISTER-AND-ORGANIZE
    cause: BC-HOUSEHOLD-ASSETS
    relationship: bounded-context
    digest: sha256:47a81de28795ba9eb52e25f350e4d4da9b8227b9cae0947e8098c30348b2b94b
    cause-digest: sha256:82904ffb4ca82be94cedc81bbda176051106fbb97218f2fd5a957e712bbd8995
    reason: "The flow uses document references at most. Showing a linked household document adds no step and grants no access."
  - id: UC-ASSETS-RESTORE
    cause: BC-HOUSEHOLD-ASSETS
    relationship: bounded-context
    digest: sha256:903c70e3650f181b7cf1c480361bd04270afcdc64847bdbe2add302be095e97d
    cause-digest: sha256:82904ffb4ca82be94cedc81bbda176051106fbb97218f2fd5a957e712bbd8995
    reason: "The flow uses document references at most. Showing a linked household document adds no step and grants no access."
  - id: UC-ASSETS-REVIEW-HOUSEHOLD-ASSETS
    cause: BC-HOUSEHOLD-ASSETS
    relationship: bounded-context
    digest: sha256:05b5a4c5434549e01871a2fb52e282b19e76ca7841f6388b7c1faaeb3dce66f5
    cause-digest: sha256:82904ffb4ca82be94cedc81bbda176051106fbb97218f2fd5a957e712bbd8995
    reason: "The flow uses document references at most. Showing a linked household document adds no step and grants no access."
  - id: UC-ASSETS-REVIEW-HOUSEHOLD-ASSETS
    cause: TERM-ASSET-DOCUMENT
    relationship: uses-terms
    digest: sha256:05b5a4c5434549e01871a2fb52e282b19e76ca7841f6388b7c1faaeb3dce66f5
    cause-digest: sha256:ef7ec32b3c1e1577712a53bb24956d51bb6459110ec6deb52d71f3754f26acd5
    reason: "Members still review asset paperwork through authorized references."
---

## Problem

Menus, invitations and contracts reach the family, and later nobody remembers where they are or what they say. The accepted definition excludes documents as a product area, although the code on `main` already stores them. The previous platform draft reduced a precise proposal of 25 artifacts to two broad requirements and lost its rules on access, deletion and recovery.

## Intended Product Outcome

A member saves a document once. The family finds it, controls who may read it, and asks about it in the group. Every fact in an answer links to its page. A removed document stays removed.

## Rationale

This change restores the 25 artifacts that CHG-HOUSEHOLD-DOCUMENTS-001 proposed to add. Its edit to CON-PRODUCT-CURRENT-SCOPE is now part of [the platform change](../../completed/chg-platform-consolidation/change.md). It also covers the other document proposals; the [source map](../../completed/chg-platform-consolidation/source-map.md) lists them. Corrections made while restoring:

- **Malware scanning is no longer claimed (D10).** The proposal required it in one artifact and said in another that it did not exist.
- **Replacement is stated plainly.** Earlier bytes may be retained, but members have no history browser.
- **The initial sharing decision must survive a restore.** The [#443 inventory](../../../../engineering/platform-443-baseline.md#data-ownership-and-recovery) found that the current ledger records later restrictions and deletions, but not the decision made when a document arrives.
- **Storage is replaceable.** The rule says nothing about Nextcloud or any other provider. That comparison belongs to [#248](https://github.com/juangcarmona/domusmind/issues/248) and [#445](https://github.com/juangcarmona/domusmind/issues/445).

### Owner decisions, 23 December 2026

| ID | Question | Answer | What it changed |
| --- | --- | --- | --- |
| D8 | What happens to a PDF sent to the group without an instruction? | The bot asks whether to save it. Without an answer, nothing is downloaded or saved | BR-DOCUMENT-SAVE-FROM-GROUP. The current code saves it without asking, and the original proposal ignored forwarded files |
| D9 | Where can a member ask about a document in private? | "En chats, y esto incluye también telegrtam..." Then clarified: the family group answers about documents that the whole family may read, and restricted ones are asked about only in Chats in the web app | UC-DOCUMENTS-ASK-QUESTION, FR-DOCUMENTS-ANSWER-WITH-EVIDENCE. The question box in Documents is retired. **Widened by D18:** a conversation with only the people who may read a document can also ask about it |
| D10 | Is malware scanning required before real documents are used? | Not for now, and the product says so. Only PDF files are accepted, with checks on type, size and structure | QR-DOCUMENTS-UPLOAD-SAFETY, FR-DOCUMENTS-UPLOAD-AND-RETRIEVE |

## Affected Product Areas

A new Household Documents area, the family conversation, and the boundary with Household Assets. Tracking: [#438](https://github.com/juangcarmona/domusmind/issues/438) and [#248](https://github.com/juangcarmona/domusmind/issues/248).

This change relies on the platform change for BR-INTERPRETATION-HAS-NO-AUTHORITY, BR-HOUSEHOLD-CONTENT-PROCESSING and the scope statement. Apply that one first, then check the `unaffected` entries for BC-LISTS and CON-PRODUCT-HOUSEHOLD-FIRST again, because it edits both.

## Open Questions

No question blocks the review of this change. The details below are still open.

**Proposed thresholds.** These are candidates for the owner to accept, change or postpone until there is a measurement. None is agreed.

| Measure | Baseline | Proposal | Basis |
| --- | --- | --- | --- |
| Wrong facts in 50 reviewed Spanish questions | Not measured | At most 1 | A wrong fact is worse than "not found" |
| Citations that support their fact | Not measured | All | BR-DOCUMENT-ANSWER-EVIDENCE |
| Questions answered correctly when the fact is present | Not measured. Search finds at most 5 of 10 paraphrases in English | 40 of 50 | YAKER's approved trial target of 8 of 10 |
| Saving to ready, ten pages with text | Not measured | 2 minutes | Judgement |
| Saving to ready, ten scanned pages | A two-page synopsis takes about 5 s | 10 minutes | Judgement; reading full pages is slower than a synopsis |
| Longest document that must work | Files up to 200 pages are stored; text is read from at most 120 pages and 64 KiB | 120 pages, without the 64 KiB limit | A long school menu already exceeds other limits |
| File and household size | 10 MiB and 100 MiB, chosen for a synthetic trial | 20 MiB and 5 GiB | Telegram's download limit; several years of paperwork |

Please also confirm decisions that earlier drafts attribute to the owner on 22 December 2026: family documents are readable by current and future members; Adult managers administer them; deletion has no archive; and synopses are automatic and editable.

Still undecided: whether an answer kept in a private conversation is hidden when its document is restricted or deleted. The draft only forbids using it again.

Also undecided, and needed before real documents are moved: how long replaced files and backups are kept, how originals are protected at rest, and who keeps the recovery key. An earlier draft says that the owner keeps it.

Applying the definition does not deliver it. Today a PDF sent to the group is saved without asking once a manager enables it, Documents has its own question box, and Chats does not answer about documents.

## Product Acceptance

- A menu question resolves today, yesterday and an explicit date, across month and year boundaries, and cites the right page.
- An invitation answer gives the date, time and place it can support and names what it did not find.
- Restricting, replacing or deleting a document during an answer stops that answer.
- An older backup restores neither deleted nor restricted content.
- A file sent to the group is not downloaded until its sender decides.
- A question about a restricted document is answered in Chats to someone who may read it, and reveals nothing in the group.
- Old private documents stay private. No migration publishes them. Household managers can read a child's private documents, as decided in the platform change (D15).

## Out of Scope

- Choosing a storage provider, moving originals, or mirroring personal drives and photos.
- Folder hierarchies, collaborative editing and generic document management.
- Creating Tasks, Plans or reminders from a document.
- Reading a document's content through third-party assistants.
- Approving or applying this change.
