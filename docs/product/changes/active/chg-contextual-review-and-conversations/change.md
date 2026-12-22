---
id: CHG-CONTEXTUAL-REVIEW-AND-CONVERSATIONS
type: product-change
title: Review household proposals in context and simplify conversation access
status: draft
base-revision: 'e7f70fb07949b4c3e4195138ce92a2f4245a445d'
operations:
  add: []
  modify:
    - UC-INBOX-CAPTURE-AND-REVIEW
    - UC-CHAT-ASK-ASSISTANT
    - UC-CHAT-USE-CONVERSATIONS
    - JRN-CHAT-REVIEW-HOUSEHOLD-ACTION
  remove: []
unaffected:
  - id: QR-ASSISTANT-PROVIDER-PRIVACY
    cause: UC-CHAT-ASK-ASSISTANT
    relationship: 'applies-to'
    digest: sha256:17c1d2b4e0e56c4edea6f365bf389d232ba0772e52dd327c8b9ae907b7e2d614
    cause-digest: sha256:08ae2c5047832fba35f43239da57c38cd74417608994328939db634e29b8fca3
    reason: "Privacy and disclosure continue to cover the same authorized content and participants."
  - id: QR-CHAT-PRIVATE-CONTENT
    cause: UC-CHAT-ASK-ASSISTANT
    relationship: 'applies-to'
    digest: sha256:b58936e309e9fea5898eddefd2c44a8c6eebdb25d268add2f59a3d2c3667baca
    cause-digest: sha256:08ae2c5047832fba35f43239da57c38cd74417608994328939db634e29b8fca3
    reason: "Privacy and disclosure continue to cover the same authorized content and participants."
  - id: FR-CHAT-ASK-ASSISTANT
    cause: UC-CHAT-ASK-ASSISTANT
    relationship: 'derived-from'
    digest: sha256:db3f154f813d074cac902e755f3af966bcf889ac6ddc7356927eeb79eedc3a11
    cause-digest: sha256:08ae2c5047832fba35f43239da57c38cd74417608994328939db634e29b8fca3
    reason: "The existing capability remains reachable and retains the same authorization and outcome."
  - id: SB-CHAT-PRIVATE-ACTION-STAYS-PRIVATE
    cause: UC-CHAT-ASK-ASSISTANT
    relationship: 'illustrates'
    digest: sha256:18482a9a56db0aa6adf66adccb7fb7297ccd6a8c6ddf7fb2eaad64eae3a2fda2
    cause-digest: sha256:08ae2c5047832fba35f43239da57c38cd74417608994328939db634e29b8fca3
    reason: "The existing scenario still uses the same proposal, invocation and authority."
  - id: SB-CHAT-STAGE-PLAN-PROPOSAL
    cause: UC-CHAT-ASK-ASSISTANT
    relationship: 'illustrates'
    digest: sha256:2f4cc65798d5c767e50e8814ccaba500477856b87427bc6bc5fa7dc5f766c15b
    cause-digest: sha256:08ae2c5047832fba35f43239da57c38cd74417608994328939db634e29b8fca3
    reason: "The existing scenario still uses the same proposal, invocation and authority."
  - id: QR-CHAT-PRIVATE-CONTENT
    cause: UC-CHAT-USE-CONVERSATIONS
    relationship: 'applies-to'
    digest: sha256:b58936e309e9fea5898eddefd2c44a8c6eebdb25d268add2f59a3d2c3667baca
    cause-digest: sha256:e79725dc251febaff403e3bfaaa811247c69424408e1411ab1c76e4649654a32
    reason: "Privacy and disclosure continue to cover the same authorized content and participants."
  - id: FR-CHAT-MANAGE-THREADS
    cause: UC-CHAT-USE-CONVERSATIONS
    relationship: 'derived-from'
    digest: sha256:ca38e0324cedc282b3ad87f3f482eb85bf0772b6aeb509468f9b18a4559a7418
    cause-digest: sha256:e79725dc251febaff403e3bfaaa811247c69424408e1411ab1c76e4649654a32
    reason: "The existing capability remains reachable and retains the same authorization and outcome."
  - id: QR-INBOX-PRIVATE-HOUSEHOLD-DATA
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'applies-to'
    digest: sha256:90b04c52585e12c8c0083b41322685067f69f32783fd280db0e895f7714debb3
    cause-digest: sha256:d4bf939c37e415776bc0796d27b7b576614d3b8cdb7e8586e801e24861417641
    reason: "Privacy and disclosure continue to cover the same authorized content and participants."
  - id: FR-INBOX-CAPTURE
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'derived-from'
    digest: sha256:522b9c28e76f8f2f7c113be168f53020be4cbd7abdbfaea52b28577d98a9e2db
    cause-digest: sha256:d4bf939c37e415776bc0796d27b7b576614d3b8cdb7e8586e801e24861417641
    reason: "The existing capability remains reachable and retains the same authorization and outcome."
  - id: FR-INBOX-INTERPRET
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'derived-from'
    digest: sha256:8655bde49845f4278b7ad37baeab11421c4ae263138f278a4a902d6aef1fcee8
    cause-digest: sha256:d4bf939c37e415776bc0796d27b7b576614d3b8cdb7e8586e801e24861417641
    reason: "The existing capability remains reachable and retains the same authorization and outcome."
  - id: FR-INBOX-REVIEW
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'derived-from'
    digest: sha256:38d5e9eae4b9ca17bf8f545451fc58bea64d06318c9d65e4ff3dd7d1385e8147
    cause-digest: sha256:d4bf939c37e415776bc0796d27b7b576614d3b8cdb7e8586e801e24861417641
    reason: "The existing capability remains reachable and retains the same authorization and outcome."
  - id: SB-CHAT-STAGE-PLAN-PROPOSAL
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:2f4cc65798d5c767e50e8814ccaba500477856b87427bc6bc5fa7dc5f766c15b
    cause-digest: sha256:d4bf939c37e415776bc0796d27b7b576614d3b8cdb7e8586e801e24861417641
    reason: "The existing scenario still uses the same proposal, invocation and authority."
  - id: SB-INBOX-APPLIED-PROPOSAL-CANNOT-EXECUTE-AGAIN
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:1648350c0aae8c7c8419cfe297fea3da7eea2f4197d46a1898d30c593974f704
    cause-digest: sha256:d4bf939c37e415776bc0796d27b7b576614d3b8cdb7e8586e801e24861417641
    reason: "The existing scenario still uses the same proposal, invocation and authority."
  - id: SB-INBOX-APPLY-PROPOSAL
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:3e4088750fb7da5d4ca71595e53ad7e5aee7d83f8a1ba89bf35ccd49051a762c
    cause-digest: sha256:d4bf939c37e415776bc0796d27b7b576614d3b8cdb7e8586e801e24861417641
    reason: "The existing scenario still uses the same proposal, invocation and authority."
  - id: SB-INBOX-APPROVE-PROPOSAL
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:089d5bad9e4c0cdbd7a78d761442bfaa43abf63ab70f1570e0338665ab9fc99f
    cause-digest: sha256:d4bf939c37e415776bc0796d27b7b576614d3b8cdb7e8586e801e24861417641
    reason: "The existing scenario still uses the same proposal, invocation and authority."
  - id: SB-INBOX-CAPTURE-NOTE
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:760150bc6aa3364ef8a325cea1c5a930535c0a548dfbc4e5aae8376439897d7c
    cause-digest: sha256:d4bf939c37e415776bc0796d27b7b576614d3b8cdb7e8586e801e24861417641
    reason: "The existing scenario still uses the same proposal, invocation and authority."
  - id: SB-INBOX-INTERPRET-NOTE
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:2e224a21b4ec2829332dcb5728389ee770b31ba4701a69f0a3ce290925878ba4
    cause-digest: sha256:d4bf939c37e415776bc0796d27b7b576614d3b8cdb7e8586e801e24861417641
    reason: "The existing scenario still uses the same proposal, invocation and authority."
  - id: SB-INBOX-INVALID-PROPOSAL
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:817471f2f741035a52442ae02ec71ed68c954ad6a86a6c729c09b4489ce735a5
    cause-digest: sha256:d4bf939c37e415776bc0796d27b7b576614d3b8cdb7e8586e801e24861417641
    reason: "The existing scenario still uses the same proposal, invocation and authority."
  - id: SB-INBOX-REAPPROVE-CORRECTED-PROPOSAL
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:006ae048f59dc44279436be42da03ccef19167c1e3172dd8cbde8641f9a50520
    cause-digest: sha256:d4bf939c37e415776bc0796d27b7b576614d3b8cdb7e8586e801e24861417641
    reason: "The existing scenario still uses the same proposal, invocation and authority."
  - id: SB-INBOX-RECOVER-UNAPPLIED-FAILURE
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:d29471982db39e2242bcfa80ead88d8be75256147350babdd540779a4e25c537
    cause-digest: sha256:d4bf939c37e415776bc0796d27b7b576614d3b8cdb7e8586e801e24861417641
    reason: "The existing scenario still uses the same proposal, invocation and authority."
  - id: SB-INBOX-REJECT-PROPOSAL
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:476c41edabc786729668b9c7f05a72c350b3465c3d598b079413fd9940a46100
    cause-digest: sha256:d4bf939c37e415776bc0796d27b7b576614d3b8cdb7e8586e801e24861417641
    reason: "The existing scenario still uses the same proposal, invocation and authority."
  - id: SB-INBOX-UNAUTHORIZED-PROPOSAL
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:c799f331deda3233b0c67382da1aa6d29ebdf2b6abf084ae30c0255f4378b8f6
    cause-digest: sha256:d4bf939c37e415776bc0796d27b7b576614d3b8cdb7e8586e801e24861417641
    reason: "The existing scenario still uses the same proposal, invocation and authority."
  - id: LC-INBOX-PROPOSAL
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'transitions[].realized-by'
    digest: sha256:6a279f3f478b30f7097d5ad9356fe3cd391905b302d9a7b82e88e0c47e494599
    cause-digest: sha256:d4bf939c37e415776bc0796d27b7b576614d3b8cdb7e8586e801e24861417641
    reason: "The same item undergoes the same approval, application, rejection and recovery rules."
---

## Problem

Juan does not see a reason to open Inbox or Chats in day-to-day use. The primary navigation presents both as general destinations. Inbox starts with a text box and a provider inventory. Chats starts with a second conversation list, an `@dm` instruction and another provider inventory. Both pages use hardcoded English in the surface. The product already gives each feature a more specific purpose.

In the current family trial, a note saved into Inbox while interpretation was unavailable. The UI should keep the note and show its interpretation and retry status. Telegram members should resolve routine actionable requests in the originating chat under [the proposed family action flow](../chg-telegram-family-actions/change.md). Contextual web review should link to the pending decision or committed result where that information is authorized.

| Surface | Accepted purpose | What the candidate shows |
| --- | --- | --- |
| Inbox | Capture household text and review one proposal at a time before an authorized domain action. Keep the note, decision, failure and applied result distinguishable. | Save and interpret, edit, approve and reject in a separate page. Provider names, models, hosting and protocols precede the work. [Model](../../../model/use-cases/uc-inbox-capture-and-review.md) · [Page](../../../../../src/web/app/src/features/inbox/pages/InboxPage.tsx) |
| Chats | Persistent household and selected-participant conversations. An explicit `@dm` invocation can answer or stage a supported household-thread action for review. | Separate threads with participant rules, history and provider disclosure. The page mixes member messaging, assistant invocation and operating details. [Model](../../../model/use-cases/uc-chat-use-conversations.md) · [Page](../../../../../src/web/app/src/features/chats/pages/ChatsPage.tsx) |
| Telegram and Herd | The household bot handles explicit requests in the verified group. The optional Herd specialist uses a separately permitted projection for Agenda or Lists. | One existing Telegram receiver. Telegram and web Chats have distinct audience and retention rules. [ADR-0014](../../../../architecture/09-architecture-decisions/ADR-0014-own-telegram-polling-and-publications-in-domusmind.md) · [Specialist candidate](../../../../integrations/herd-family-specialist-candidate.md) |

## Intended Product Outcome

Put each everyday job where the family expects to do it. The proposed mobile navigation has the following destinations.

| Entry | Reason to open it |
| --- | --- |
| Agenda | See today, the week and upcoming plans, tasks and routines. |
| Listas | Check what is left to buy or coordinate another shared list. |
| Comidas | Plan meals and open recipes from that context. |
| Documentos | Upload or find the paperwork you can access, then read the original. Questions about a document have their own proposal. |
| Mis cosas | Find an item the household owns and its authorized paperwork. |
| Más | Reach Áreas for responsibilities, Ajustes for access and integrations, Revisar propuestas for pending items and their history, and Conversaciones for household and private threads. |

Use **Revisar propuesta** from the originating screen when a proposal exists. A plan or shopping-list proposal opens in that context or links to the same review with the source, target, missing details and next action visible. Keep a single **Revisar propuestas** destination that can find pending items, recover a failed action and view decisions. Keep deliberate note capture available there and through any existing authenticated link. Show plain-language data-use disclosure at the moment of interpretation or assistant invocation. Keep effective provider attribution on results. Put provider choices, models and protocols in manager settings or details. Localize labels, errors and recovery paths in the household UI.

Use Telegram as the first conversational entry for the family when the verified integration is active. Keep **Conversaciones** reachable for existing threads, private participant conversations and households without Telegram. Existing `@dm` reads and supported proposals remain usable there. Provide a clear path from a staged item to its review. Herd remains a permitted processor behind DomusMind capabilities. A member can keep using the web without a Telegram account.

## Rationale

The two surfaces serve concrete jobs even when they are secondary in navigation. Reviewing a draft from its intended destination reduces the work of finding it. Keeping the standalone history and capture route gives people a stable way back to older and unresolved work.

## Affected Product Areas

Inbox, Chats, navigation, localization and links from Agenda, Lists and Telegram. The [accepted proposal lifecycle](../../../model/domain/lifecycles/lc-inbox-proposal.md) still owns the decide/apply distinction. The [private Shepherd proposal](../../../../architecture/09-architecture-decisions/ADR-0018-keep-family-agenda-and-qualify-private-agent-channel.md) remains separate. Current receiver ownership and the [Document questions proposal](../chg-document-questions/change.md) have their own decisions.

## Transition and Recovery

1. Keep the existing authenticated `/inbox` and `/chats` routes, sign-in return targets and stable item/thread identifiers. Contextual links open the existing authorized records. Show a safe message if the target has been removed or access has changed.
2. Add the contextual entry and the secondary destinations before promoting the revised navigation. Try it with an existing pending item, rejected item, applied item, household thread and private thread. Keep note capture, all proposal decisions and original conversation history under their current ACLs and retention rules.
3. Check that deep links in old Telegram messages and current disclosures still work. The Inbox capture URL also participates in the current Telegram disclosure and publication checks. Keep that URL stable in this cut. A future configuration rename needs a separately reviewed compatibility path.
4. Roll back navigation without a database migration. Restore the routes to primary navigation through the previous configuration or build. No copying of private messages to Inbox or Telegram, and no move or deletion of stored history in this proposal.

## Open Questions

1. Choose the top-level mobile labels and test whether a member with no Telegram can find a pending proposal and a private thread. Recommend keeping Conversaciones in Más until actual use and access needs are reviewed.
2. Decide whether pending work deserves a visible **Por revisar** shortcut on Agenda or whether contextual links and Más are enough. Review the empty-state path and avoid showing the content of inaccessible items in any count or preview.
3. Decide later whether any legacy conversation or capture capability can be retired. A future proposal would need usage evidence, a retention and access plan, and a migration or export decision from the owner.

## Product Acceptance

- A member reviews a staged Agenda or List action from its context and can return later from Revisar propuestas. Approval and domain result appear as separate states. A failed, unapplied action can be corrected and approved again. An applied action cannot run twice.
- A member without Telegram finds an existing authorized web thread and can still use `@dm`. A member outside a private thread cannot see its history, and a private request stays out of Inbox.
- Old authenticated links survive sign-in. A layout rollback restores discoverability with the same records, access and lifecycle.
- The mobile screens read naturally in Spanish. Members can see where a request sends data and which processor answered. Provider setup details are available to the manager through settings.

## Out of Scope

Removing or purging Chats or Inbox, moving Telegram ingress, importing chat history, expanding mutation permissions, and implementing this navigation or a conversational document answer in the currently served pilot.
