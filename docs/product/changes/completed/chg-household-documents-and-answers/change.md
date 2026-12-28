---
id: CHG-HOUSEHOLD-DOCUMENTS-AND-ANSWERS
type: product-change
title: "Keep the files in Nextcloud and let DomusMind understand them"
status: applied
base-revision: cc150a55822fed616c489a789476c6954dd7c024
operations:
  add:
    - BC-HOUSEHOLD-DOCUMENTS
    - BR-DOCUMENT-ANSWER-EVIDENCE
    - BR-DOCUMENT-DATES-PROPOSED
    - BR-DOCUMENT-DESCRIBED
    - BR-DOCUMENT-FILE-CHANGES-CONFIRMED
    - BR-DOCUMENT-FOLLOWS-ITS-FILE
    - BR-DOCUMENT-SAVE-FROM-GROUP
    - BR-DOCUMENT-WHO-MAY-ASK
    - FR-DOCUMENTS-ANSWER-WITH-EVIDENCE
    - FR-DOCUMENTS-FIND-BY-SUBJECT
    - FR-DOCUMENTS-KNOW-FOLDERS
    - FR-DOCUMENTS-ONE-ACCOUNT
    - FR-DOCUMENTS-ORGANIZE-ON-REQUEST
    - FR-DOCUMENTS-SCREEN
    - FR-TELEGRAM-IMPORT-DOCUMENT
    - JRN-FAMILY-ASK-THE-PAPERWORK
    - QR-DOCUMENT-ANSWER-QUALITY
    - QR-DOCUMENTS-FILE-SAFETY
    - QR-DOCUMENTS-RECOVERY
    - SB-DOCUMENT-ANSWER-CITES-PAGE
    - SB-DOCUMENT-ANSWER-WITHHELD
    - SB-DOCUMENT-FROM-GROUP-NOT-SAVED
    - SB-DOCUMENT-SHARED-WITH-TWO
    - TERM-DOCUMENT
    - TERM-DOCUMENT-DESCRIPTION
    - TERM-DOCUMENT-READINESS
    - TERM-EVIDENCE-CITATION
    - TERM-HOUSEHOLD-FILES
    - TERM-KNOWN-FOLDER
    - UC-DOCUMENTS-ASK-QUESTION
    - UC-DOCUMENTS-CHOOSE-FOLDERS
    - UC-TELEGRAM-IMPORT-DOCUMENT
  modify:
    - BR-AGENT-INITIATIVE
    - CON-PRODUCT-CURRENT-SCOPE
    - CON-PRODUCT-NON-GOALS
    - FR-ASSETS-REFERENCE-DOCUMENTS
    - TERM-ASSET-DOCUMENT
  remove: []
unaffected:
  - id: BC-CHATS
    cause: BR-AGENT-INITIATIVE
    relationship: applies-to
    digest: sha256:ced7850c9ed41092e605a7efdd01e1bcc7b099f499abc19aac48ba4e8833926b
    cause-digest: sha256:e689fe85d54fba8ccbf5e346a093433367a00b605c49894bd5c44b46268babc0
    reason: "Notices keep their rules. One exception is added for the date of a paper in a family folder."
  - scope: product
    cause: CON-PRODUCT-CURRENT-SCOPE
    relationship: applies-to
    cause-digest: sha256:df23ed5a94e78cb1a8e47fe970fdd768746efb4dc05a46cb4bf00c33533574be
    reason: "One line of the scope changes: the files stay in Nextcloud. Nothing else in the scope moves."
  - scope: product
    cause: CON-PRODUCT-NON-GOALS
    relationship: applies-to
    cause-digest: sha256:1ce845e34e28d9882db7dcbac6d7fa88da01d91d00d3e27f22417e4050cc0341
    reason: "Saving a file is allowed from any of the Telegram conversations and not only the group. The other limits stay."
  - id: FR-TELEGRAM-NOTICES
    cause: BR-AGENT-INITIATIVE
    relationship: derived-from
    digest: sha256:f59d3c3a5cadaa7e09e0c8b406007fdcc1d0269b708d6a4c204eb127a2e2fb0a
    cause-digest: sha256:e689fe85d54fba8ccbf5e346a093433367a00b605c49894bd5c44b46268babc0
    reason: "Notices keep their rules. One exception is added for the date of a paper in a family folder."
  - id: UC-TELEGRAM-GIVE-NOTICE
    cause: BR-AGENT-INITIATIVE
    relationship: governed-by
    digest: sha256:73319e74bc7ed297d3c7dd38065cb7e9e1a034818ffedc6379f0b6172fe206b8
    cause-digest: sha256:e689fe85d54fba8ccbf5e346a093433367a00b605c49894bd5c44b46268babc0
    reason: "Notices keep their rules. One exception is added for the date of a paper in a family folder."
  - id: SB-NOTICE-PROPOSES
    cause: BR-AGENT-INITIATIVE
    relationship: illustrates
    digest: sha256:4d75c07a416bd3ffe990517f7fe6102ddc7a233380ee448a96ee4e61556e1077
    cause-digest: sha256:e689fe85d54fba8ccbf5e346a093433367a00b605c49894bd5c44b46268babc0
    reason: "Notices keep their rules. One exception is added for the date of a paper in a family folder."
  - id: UC-ASSETS-REVIEW-HOUSEHOLD-ASSETS
    cause: TERM-ASSET-DOCUMENT
    relationship: uses-terms
    digest: sha256:05b5a4c5434549e01871a2fb52e282b19e76ca7841f6388b7c1faaeb3dce66f5
    cause-digest: sha256:18ec493738300f3c631dba399567860f4ed1d9d507d6de2d4e2808f5437aa44b
    reason: "Household Assets still owns its Assets and stores no files. The change says who sees a paper that DomusMind knows."
---

## Problem

Menus, invitations and contracts reach the family, and later nobody remembers where they are or what they say. The earlier draft made DomusMind the owner of the files, with its own upload, permissions, versions and deletion. The owner wants to keep all the family's files in Nextcloud, on their own server, so two places would have managed the same papers.

## Intended Product Outcome

The family keeps and shares its files in Nextcloud. DomusMind understands the ones it is allowed to read, answers with the page that supports each fact, and warns about dates that matter. Nobody files a paper twice or sets a permission twice.

## Rationale

One place decides where a file is and who sees it. DomusMind adds what Nextcloud does not do: answers in the conversation where the question comes up.

### Owner decisions, 23 December 2026

| ID | Topic | Decision |
| --- | --- | --- |
| D8 | A file sent to a conversation | The bot asks before saving it. Kept |
| D9, D18 | Where to ask | In the conversations whose people can all open the file, and in Chats. Kept |
| D10 | Malware | **Replaced by D40.** It accepted no scanning because only PDF files came in |
| D28 | What Nextcloud is for | Household paperwork, each member's own files, photos and videos. More uses may come |
| D29 | A new file in a chosen family folder | DomusMind knows it without any other step |
| D30 | A file saved through the bot | A normal file in Nextcloud. The bot chooses the folder and says which |
| D31 | Who may ask about a file | The people it is shared with in Nextcloud |
| D32 | Personal files | Only the folders that their owner chooses, answered only to that owner |
| D33 | A child's files | Household managers can read them, and the child knows |
| D34 | Changes and deletions | DomusMind follows Nextcloud |
| D35 | Moving, renaming and deleting by the bot | On request, with a confirmation. Deleted files go to the bin |
| D36 | Kinds of file | PDF with scans, photos of paper, Word, Excel and similar, notes and text |
| D37 | Dates found in a file | Proposed for the Agenda, never added without a yes |
| D38 | Documents screen | A simple one, to see what DomusMind knows |
| D39 | Photos and videos | DomusMind does nothing with them for now |
| D40 | Malware | Nextcloud checks every file, if it can. It can: its [antivirus app](https://docs.nextcloud.com/server/latest/admin_manual/configuration_server/antivirus_configuration.html) uses ClamAV |
| D41 | Signing in | The household's existing Keycloak, and one local Nextcloud administrator for emergencies |
| D42 | Away from home | Every phone uses the private network. Nextcloud is not opened to the internet |
| D43 | People outside the family | No access |
| D44 | Copies | Synchronised once a day with a server in a second home, without keeping a series of old copies |
| D45 | Summary | DomusMind keeps a short one of each document, to help search |
| D46 | Photos in a conversation | Saved only when somebody asks, for example "save this last photo" |
| D47 | Dates in papers that only some can open | They are announced in the family group anyway. A finer permission may come later |
| D48 | Papers and things | A paper can be connected to an Asset. DomusMind works out what each paper is about, so that it is easy to find |
| D49 | Recovery keys | In the owner's password manager and on paper. The copy at the second home needs no special encryption |

## Affected Product Areas

A new Household Documents area, the family conversation and the web app. Tracking: [#248](https://github.com/juangcarmona/domusmind/issues/248) and [#438](https://github.com/juangcarmona/domusmind/issues/438).

This draft replaces the earlier 40 artifacts with 32 shorter ones. It drops the rules about uploads, permissions, versions and lifecycle inside DomusMind.

## Open Questions

- **How papers are connected.** The owner suggested a graph or a small vocabulary of the home, and is not sure of the form. What it must achieve is in FR-DOCUMENTS-FIND-BY-SUBJECT. How it is done belongs to [#448](https://github.com/juangcarmona/domusmind/issues/448) and [#445](https://github.com/juangcarmona/domusmind/issues/445).
- **The bin.** How long Nextcloud keeps deleted files and earlier versions. It is the only protection against a mistake, so it should be long.
- **What a child shares with one parent.** The draft lets every household manager ask about a child's files.
- **Photos of paper.** They are read only inside known folders. A photo of a letter left in the camera folder stays unknown.
- **Who can open a saved file.** The draft saves it for the people in the conversation and nobody else.
- **Files that the scanner cannot check,** such as long videos. DomusMind never reads them. Whether Nextcloud keeps them is open.
- **Old answers.** Whether an answer already given is hidden when its file is deleted or no longer shared. The draft only forbids using it again.
- **The one document stored today** in DomusMind. Proposal: move it by hand.

**Proposed thresholds.** None is agreed.

| Measure | Baseline | Proposal |
| --- | --- | --- |
| Wrong facts in 50 reviewed questions | Not measured | At most 1 |
| Questions answered correctly when the fact is there | Not measured. In English, search finds at most 5 of 10 paraphrases | 40 of 50 |
| From a new file to ready, ten pages with text | Not measured | 5 minutes, including the time to notice it |
| From a new file to ready, ten scanned pages | Not measured | 15 minutes |

### Before Applying

The owner approved this definition on 23 December 2026, with its open questions as they are and without agreeing the proposed thresholds. Nextcloud is not installed yet, and nothing here is built. Today DomusMind stores its own PDF files, has its own upload screen and permissions, and saves a PDF from the group without asking once a manager enables it. How Nextcloud and DomusMind talk to each other belongs to [#445](https://github.com/juangcarmona/domusmind/issues/445).

## Product Acceptance

- Ana drops a contract in a family folder from her computer. Juan asks about it from the group minutes later and gets the page.
- Juan shares a folder only with Ana. The family group never learns that it exists.
- A file is changed, deleted and recovered in Nextcloud, and the answers follow each time.
- Ana saves an invoice from the chat and finds it in Nextcloud, in the folder that the bot named.
- An infected file is refused, whoever brings it.
- Juan asks for the papers of the car and gets them all, from different folders.
- The files are restored from the second home on another machine.

## Out of Scope

- Searching or recognising photos and videos.
- Calendar and contacts in Nextcloud.
- Sharing with people outside the family.
- Editing documents from DomusMind.
- Recordings from cameras, which need to leave the house at once and belong to [#451](https://github.com/juangcarmona/domusmind/issues/451) and [#454](https://github.com/juangcarmona/domusmind/issues/454).
