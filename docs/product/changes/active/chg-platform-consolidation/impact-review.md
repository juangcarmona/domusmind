# Impact review

This page records what the three platform changes mean for the accepted definition. The baseline is `main` at `120f7799`, with 709 artifacts. A clean validator does not show that the meaning is right, so the second section lists effects that it cannot detect.

## Files and home readings in the group

Two changes cannot edit the same artifact while both are open. The Telegram rules therefore change only here, and they stay closed by default:

- **Files.** Attachments remain excluded. The rules say that only an accepted Household Documents rule can allow a sender to save one. BR-DOCUMENT-SAVE-FROM-GROUP is that rule, if the owner accepts D8.
- **Home readings.** The list of group reads does not include them. FR-HOME-READINGS adds them with separate consent, if the owner accepts D16.

If the owner rejects either, nothing in this change has to be undone.

## Validator findings

| Finding | Before | Now | Resolution |
| --- | --- | --- | --- |
| PRODUCT029, unexplained impact | 15 | 0 | See below |
| PRODUCT111, low-confidence artifact | 4 | 4 | One belongs to this change and three do not |
| PRODUCT061, stale citation | 5 | 5 | Kept as history |
| Errors | 0 | 0 | |

**The 15 impacts.** Three needed new text: BC-CHATS and BC-LISTS here, and BC-HOUSEHOLD-ASSETS in the documents change. One came from a scope constraint that applies to the whole product; its real reach is the next section. The other 11 need no change, now that the explicit exclusions are back and no automatic policy can change household records. Each `change.md` gives the reason beside the exact content that was checked, under `unaffected`. Rewriting more artifacts raised further impacts; those are explained in the same way, 109 entries in total. If the owner chooses option (c) for D1, the reasons for the household areas stop being valid and need a new review.

**The four low-confidence artifacts.** CON-PRODUCT-PHASED-ROADMAP is deprecated here, pending D6; its warning ends when this change is applied. QR-AREAS-GAPS-AT-A-GLANCE, QR-MEALS-LOW-EFFORT-PLANNING and UC-MEALS-UPDATE-TEMPLATE come from the original recovery and are unrelated to the platform. They stay drafts for a separate review.

**The five stale citations.** All are in `openspec/changes/archive/2026-12-14-issue-392-product-change/proposal.md`. That archived proposal cites the text it was written against, and updating it would falsify the record. The checks for live documents, `--provider openspec` and `docs/architecture`, report no stale citation. Applying these changes will make more archived citations stale, for the same reason.

## Effects the validator does not detect

Every accepted artifact that mentions Inbox, Chats, Telegram, documents, the assistant or roadmap phases was read.

| Artifact | Conflict with the selected direction | Outcome |
| --- | --- | --- |
| CON-PRODUCT-CURRENT-SCOPE, CON-PRODUCT-NO-MAGIC-AUTOMATION, CON-PRODUCT-NON-GOALS | Every change needs Inbox approval; Telegram is read-only | Rewritten. Exclusions kept |
| BC-CHATS, BC-INBOX, BC-LISTS | Requests are staged in Inbox | Rewritten |
| UC-TELEGRAM-ASK, FR-TELEGRAM-REPLY, ACT-TELEGRAM-BOT, TERM-TELEGRAM-EXPLICIT-MENTION, TERM-TELEGRAM-GROUP-ANSWER | Change requests are sent to Inbox; a reply never counts | Rewritten. Only the person who asked may answer or confirm |
| SB-TELEGRAM-ACTION-TO-INBOX, JRN-CHAT-REVIEW-HOUSEHOLD-ACTION | The detour itself | Deprecated and replaced |
| UC-INBOX-CAPTURE-AND-REVIEW, FR-INBOX-REVIEW, BR-INBOX-REVIEW-AND-EXECUTION, UC-CHAT-USE-CONVERSATIONS, FR-CHAT-MANAGE-THREADS, BR-CHAT-MEMBER-ACCESS and their four terms | New input | Rewritten as archives |
| FR-INBOX-CAPTURE, FR-INBOX-INTERPRET, LC-INBOX-PROPOSAL, UC-CHAT-ASK-ASSISTANT, FR-CHAT-ASK-ASSISTANT, BR-CHAT-ASSISTANT-READ-ONLY and ten examples | New input, web assistant | Deprecated |
| BR-TELEGRAM-CLOSED-AUDIENCE | An outage needs a manager | Rewritten for technical recovery only |
| UC-TELEGRAM-CONFIGURE-JOB | No step for a missing time zone | Rewritten |
| QR-TELEGRAM-PRIVACY | Does not mention open offers or the current list | Narrow addition. The ordinary-message rule is unchanged |
| QR-CHAT-PRIVATE-CONTENT, QR-INBOX-PRIVATE-HOUSEHOLD-DATA, QR-ASSISTANT-PROVIDER-PRIVACY, TERM-ASSISTANT-PROVIDER-TARGET | Refer to retired flows | Rewritten without weakening access |
| CON-PRODUCT-HOUSEHOLD-ASSETS-BOUNDARIES, TERM-ASSET-DOCUMENT | Presume that no document store exists | Rewritten in the documents change |
| BR-TELEGRAM-JOB-POLICY, BR-TELEGRAM-DELIVERY, UC-TELEGRAM-PUBLISH, UC-TELEGRAM-PAIR-GROUP, FR-TELEGRAM-PAIRING, FR-TELEGRAM-PUBLICATION, BR-ASSISTANT-PROVIDER-FALLBACK, FR-ASSETS-REFERENCE-DOCUMENTS | None | Kept |
| Agenda artifacts | None. Household and member scopes with Day, Week and Month already describe the chosen views | Kept |

## Current code that no accepted artifact allows

These need a decision or a correction, whichever way the owner decides. The code was read at `120f7799`.

| Behaviour on `main` | Accepted text | Proposed |
| --- | --- | --- |
| Shopping changes and own Plans are confirmed in the group | FR-TELEGRAM-REPLY forbids it | Allowed (D1) |
| Replies and buttons work without a mention | TERM-TELEGRAM-EXPLICIT-MENTION forbids it | Allowed for the person who asked |
| Once a manager enables it, any eligible PDF in the group is saved for the family and indexed, including forwarded files | QR-TELEGRAM-PRIVACY and CON-PRODUCT-NON-GOALS forbid it | **Changed: the sender decides (D8)** |
| An overlapping Plan is refused | Nothing | **Changed: shown, and may be confirmed (D3)** |
| Inbox and Chats are archives on screen, but their API accepts new input | FR-INBOX-CAPTURE and FR-CHAT-MANAGE-THREADS allow it | **Changed: closed everywhere (D2)** |
| Receiving a document from the group does not write its sharing decision to the ledger that survives a restore | Nothing | **Changed: recorded** |

**A capability would be lost.** Inbox can create timeline notes and Plan reminders. The API for both exists, but no screen that creates them was found. Another way to create them is therefore a condition for [applying the change](change.md#before-applying).

**One accepted note is out of date.** BR-LISTS-PRIVATE-LIST says that the code has no privacy field on lists. The code now stores visibility and leaves private lists out of group reads. Members still cannot make a list private. The rule itself is right, so this change does not edit it.

## What replaced the previous draft

The previous draft of this change added 19 artifacts. None had been accepted, so none leaves a gap in the model.

| Previous draft artifact | Now |
| --- | --- |
| UC-USE-FAMILY-PLATFORM | The two family journeys and their use cases |
| UC-OPERATE-INTEGRATED-PLATFORM | UC-RECOVER-PLATFORM, UC-INSPECT-PLATFORM-NODES, UC-MANAGE-INTEGRATION-CONNECTION, UC-MANAGE-WORK-TRIGGER, UC-CHANGE-AGENT-SKILL |
| UC-CONTINUE-PLATFORM-AGENT-WORK | UC-CONTINUE-AGENT-WORK |
| FR-PLATFORM-FAMILY-JOURNEYS | FR-TELEGRAM-HOUSEHOLD-ACTIONS, FR-TELEGRAM-RESUME-AFTER-OUTAGE |
| FR-PLATFORM-EVIDENCE-AND-RETRIEVAL, FR-PLATFORM-FILE-ACCESS | The documents change, BR-SEARCH-ONLY-WITHIN-SCOPE, FR-RETRIEVAL-READINESS |
| FR-PLATFORM-LIVING-MEMORY | FR-AGENT-MEMORY, BR-MEMORY-IS-NOT-AUTHORITY, BR-REMOVAL-SURVIVES-RESTORE |
| FR-PLATFORM-GOVERNED-SKILLS | FR-AGENT-SKILL-CHANGES, LC-AGENT-SKILL |
| FR-PLATFORM-AGENT-COLLABORATION | FR-AGENT-COLLABORATION, BR-AGENT-WORK-IS-GRANTED |
| FR-PLATFORM-MANAGED-INTEGRATIONS | FR-INTEGRATION-CONNECTIONS, FR-HOME-READINGS |
| FR-PLATFORM-TRIGGER-OWNERSHIP | FR-WORK-TRIGGERS, LC-WORK-TRIGGER |
| FR-PLATFORM-NODE-AND-NETWORK-ACCESS | FR-NODE-OBSERVATIONS |
| FR-PLATFORM-OPERATIONS-AND-QUALITY | QR-PLATFORM-RECOVERY, QR-PLATFORM-TELEMETRY-PRIVACY, QR-KNOWLEDGE-RELEVANCE, QR-FAMILY-REQUEST-RELIABILITY, QR-DOCUMENT-ANSWER-QUALITY |
| FR-PLATFORM-PRODUCT-AND-REPOSITORY, FR-PLATFORM-COMPOSITION-AND-ARTIFACTS | Architecture: [#445 decision brief](../../../../engineering/platform-445-decision-brief.md). "One product" is in CON-PRODUCT-CURRENT-SCOPE |
| FR-PLATFORM-MIGRATION-AND-ARCHIVAL | [#455](https://github.com/juangcarmona/domusmind/issues/455) and the [refinement agreement](../../../../engineering/platform-442-refinement.md) |
| FR-PLATFORM-INTENT-GOVERNED-DELIVERY | [#456](https://github.com/juangcarmona/domusmind/issues/456) and the refinement agreement. BR-NO-CIRCULAR-AUTOMATION keeps the product rule |
| ACT-PLATFORM-OPERATOR, ACT-AGENT-WORKLOAD | Kept, with different text for each |

## Work when the changes are applied

The three changes were applied in order in a throwaway clone on 23 December 2026. Nothing was applied in this repository. The first and third applied cleanly. The second was refused, as it should be: it had checked BC-LISTS and CON-PRODUCT-HOUSEHOLD-FIRST before the first change edited them. **After applying the first change, review those two entries again and refresh them before applying the second.**

Applying the first change makes 78 OpenSpec citations and 37 architecture citations stale. None becomes unresolved, because superseded artifacts are deprecated and not removed.

- **OpenSpec:** `telegram`, `inbox`, `chats`, `lists`, `web-app`, `calendar` and `family` need updated requirements. There is no `documents`, agent, integration or memory spec yet.
- **Architecture:** the sections that present Inbox and Chats as primary, and every citation of a changed artifact.
- **Design and public site:** the Chats and Settings surfaces, a new Documents surface, and public pages that promote Inbox.
- The 23 drift markers already in OpenSpec predate this work and should not be mixed with it.
