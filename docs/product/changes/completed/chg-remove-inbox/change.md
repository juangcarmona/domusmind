---
id: CHG-REMOVE-INBOX
type: product-change
title: Remove Inbox from the product definition
status: applied
base-revision: '107045c1'
operations:
  add: []
  modify:
    - CON-PRODUCT-CURRENT-SCOPE
    - BR-CHAT-MEMBER-ACCESS
    - LC-FAMILY-ACTION-OFFER
    - TERM-TELEGRAM-AUTOMATED-PUBLICATION
    - CON-PRODUCT-PHASED-ROADMAP
  remove:
    - SB-INBOX-APPLIED-PROPOSAL-CANNOT-EXECUTE-AGAIN
    - SB-INBOX-APPLY-PROPOSAL
    - SB-INBOX-APPROVE-PROPOSAL
    - SB-INBOX-CAPTURE-NOTE
    - SB-INBOX-INTERPRET-NOTE
    - SB-INBOX-INVALID-PROPOSAL
    - SB-INBOX-REAPPROVE-CORRECTED-PROPOSAL
    - SB-INBOX-RECOVER-UNAPPLIED-FAILURE
    - SB-INBOX-REJECT-PROPOSAL
    - SB-INBOX-UNAUTHORIZED-PROPOSAL
    - SB-TELEGRAM-ACTION-TO-INBOX
    - BR-INBOX-REVIEW-AND-EXECUTION
    - BC-INBOX
    - LC-INBOX-PROPOSAL
    - TERM-INBOX-ITEM
    - TERM-INBOX-PROPOSAL
    - FR-INBOX-CAPTURE
    - FR-INBOX-INTERPRET
    - FR-INBOX-REVIEW
    - QR-INBOX-PRIVATE-HOUSEHOLD-DATA
    - UC-INBOX-CAPTURE-AND-REVIEW
    - JRN-CHAT-REVIEW-HOUSEHOLD-ACTION
    - SB-CHAT-PRIVATE-ACTION-STAYS-PRIVATE
    - SB-CHAT-STAGE-PLAN-PROPOSAL
unaffected:
  - scope: product
    cause: CON-PRODUCT-CURRENT-SCOPE
    relationship: applies-to
    cause-digest: sha256:712cd316aac1fd24611302e73d6ea6188ac716501d36a7ecad9072f8bfc9d0c4
    reason: "Only the mention of Inbox goes away. The boundaries stay."
  - scope: product
    cause: CON-PRODUCT-PHASED-ROADMAP
    relationship: applies-to
    cause-digest: sha256:efbeae1004571e06fd5551ad3c9e94bb3d7c3aa21664734806fd01b5dc0ed653
    reason: "Only the text about Inbox goes away. The constraint is deprecated."
  - id: SB-FAMILY-ACTION-OVERLAP
    cause: LC-FAMILY-ACTION-OFFER
    relationship: covers-transition.lifecycle
    digest: sha256:fe6caaf2de58fe6d74cee0d2c2622cb6dc8fada515a17b9bf646dbba70f58729
    cause-digest: sha256:2bbe072936797fb8d48286ef172efc949360c81049bb7e0624f691e16cfc066e
    reason: "Only a comparison with Inbox goes away. The lifecycle stays."
  - id: FR-CHAT-MANAGE-THREADS
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: derived-from
    digest: sha256:059bf489e279d4155fa67822e9b92b16d0fa2d975ce96f80b94c6822d430ba35
    cause-digest: sha256:41ed2d8b4404d6b6fb176112dc2780c6d7fe38aec6db902ffded845ce899a287
    reason: "Only the mention of Inbox records goes away, because they no longer exist."
  - id: FR-TELEGRAM-CONVERSATIONS
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: derived-from
    digest: sha256:951711429dea5e19ae334836c24c0bace8a36a4e985f309a2d194e1dfc021f05
    cause-digest: sha256:41ed2d8b4404d6b6fb176112dc2780c6d7fe38aec6db902ffded845ce899a287
    reason: "Only the mention of Inbox records goes away, because they no longer exist."
  - id: UC-ASK-ABOUT-THE-HOME
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: governed-by
    digest: sha256:28bd4c5ef7012ce4833478d8f3b6b8d114f0565b010dae01cafd03a54ae2fb0e
    cause-digest: sha256:41ed2d8b4404d6b6fb176112dc2780c6d7fe38aec6db902ffded845ce899a287
    reason: "Only the mention of Inbox records goes away, because they no longer exist."
  - id: UC-CHAT-ASK-ASSISTANT
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: governed-by
    digest: sha256:5f53ac6b40fd33f19a6b63a1e27478e5b46756394a408bc00134639afaa6d151
    cause-digest: sha256:41ed2d8b4404d6b6fb176112dc2780c6d7fe38aec6db902ffded845ce899a287
    reason: "Only the mention of Inbox records goes away, because they no longer exist."
  - id: UC-CHAT-USE-CONVERSATIONS
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: governed-by
    digest: sha256:12e1a2b26668e20638db0d364e57ee0c210b5a26c23c99bab55fcbdd7e51f2c2
    cause-digest: sha256:41ed2d8b4404d6b6fb176112dc2780c6d7fe38aec6db902ffded845ce899a287
    reason: "Only the mention of Inbox records goes away, because they no longer exist."
  - id: UC-CONTROL-HOME-DEVICE
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: governed-by
    digest: sha256:681da9459d7587186568cdf873128f503205e80b8917de3f23ec65654c39d00e
    cause-digest: sha256:41ed2d8b4404d6b6fb176112dc2780c6d7fe38aec6db902ffded845ce899a287
    reason: "Only the mention of Inbox records goes away, because they no longer exist."
  - id: UC-DOCUMENTS-ASK-QUESTION
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: governed-by
    digest: sha256:a94fbf6070cce60fa1bff72b7cbfe137bd3a585f88ba63ee2c976f74959ee35c
    cause-digest: sha256:41ed2d8b4404d6b6fb176112dc2780c6d7fe38aec6db902ffded845ce899a287
    reason: "Only the mention of Inbox records goes away, because they no longer exist."
  - id: UC-TELEGRAM-START-CONVERSATION
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: governed-by
    digest: sha256:0b25e16abbd9815b29eb0dc17951787f3158fab8284420872be13861cf9ef040
    cause-digest: sha256:41ed2d8b4404d6b6fb176112dc2780c6d7fe38aec6db902ffded845ce899a287
    reason: "Only the mention of Inbox records goes away, because they no longer exist."
  - id: SB-CHAT-MANAGER-READS-CHILD
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: illustrates
    digest: sha256:a9a275060e7f484dd01ec46fac0aa69fc19bd18dc0c618dfc0efe36f35caee6f
    cause-digest: sha256:41ed2d8b4404d6b6fb176112dc2780c6d7fe38aec6db902ffded845ce899a287
    reason: "Only the mention of Inbox records goes away, because they no longer exist."
  - id: SB-CHAT-PRIVATE-STAYS-PRIVATE
    cause: BR-CHAT-MEMBER-ACCESS
    relationship: illustrates
    digest: sha256:455e22f402ff06d21ebb878dc734bb49759c030e4d4bdd55266da3b47f693318
    cause-digest: sha256:41ed2d8b4404d6b6fb176112dc2780c6d7fe38aec6db902ffded845ce899a287
    reason: "Only the mention of Inbox records goes away, because they no longer exist."
  - id: BR-TELEGRAM-JOB-POLICY
    cause: TERM-TELEGRAM-AUTOMATED-PUBLICATION
    relationship: uses-terms
    digest: sha256:690014c78686b72d837eb4bdb6f8d971ce44e0f4af64bc2e367d8a715b6ac6c3
    cause-digest: sha256:c215fe8cfce8ed0c7537dc61a0cea4d92be508f0f3370ad98a30d6d7274e16e1
    reason: "Only the mention of Inbox goes away. The meaning stays."
  - id: FR-TELEGRAM-PUBLICATION
    cause: TERM-TELEGRAM-AUTOMATED-PUBLICATION
    relationship: uses-terms
    digest: sha256:bc757f6fdf8ffe5ba15a383e654c3740511dd4485b5640fffbf61c9d244fb1e1
    cause-digest: sha256:c215fe8cfce8ed0c7537dc61a0cea4d92be508f0f3370ad98a30d6d7274e16e1
    reason: "Only the mention of Inbox goes away. The meaning stays."
  - id: QR-TELEGRAM-PRIVACY
    cause: TERM-TELEGRAM-AUTOMATED-PUBLICATION
    relationship: uses-terms
    digest: sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba
    cause-digest: sha256:c215fe8cfce8ed0c7537dc61a0cea4d92be508f0f3370ad98a30d6d7274e16e1
    reason: "Only the mention of Inbox goes away. The meaning stays."
  - id: SB-TELEGRAM-DAILY-AGENDA
    cause: TERM-TELEGRAM-AUTOMATED-PUBLICATION
    relationship: uses-terms
    digest: sha256:f985f8adff463c6801b5881dfc527552f58ee4bbd300d0ee74762576608ff96c
    cause-digest: sha256:c215fe8cfce8ed0c7537dc61a0cea4d92be508f0f3370ad98a30d6d7274e16e1
    reason: "Only the mention of Inbox goes away. The meaning stays."
  - id: UC-TELEGRAM-CONFIGURE-JOB
    cause: TERM-TELEGRAM-AUTOMATED-PUBLICATION
    relationship: uses-terms
    digest: sha256:ae7a7a6a0a869c234d6271513061d652bb01584304e5f3867727f864a6a36ef5
    cause-digest: sha256:c215fe8cfce8ed0c7537dc61a0cea4d92be508f0f3370ad98a30d6d7274e16e1
    reason: "Only the mention of Inbox goes away. The meaning stays."
  - id: UC-TELEGRAM-PUBLISH
    cause: TERM-TELEGRAM-AUTOMATED-PUBLICATION
    relationship: uses-terms
    digest: sha256:aa360614e29c6b9dea2fda727e7c1e84fbe0d1266fa115cd0c40e51d85929936
    cause-digest: sha256:c215fe8cfce8ed0c7537dc61a0cea4d92be508f0f3370ad98a30d6d7274e16e1
    reason: "Only the mention of Inbox goes away. The meaning stays."
---

## Problem

Inbox was retired on 23 December 2026, but its deprecated definition is still in the model, and other rules explain themselves by it.

## Intended Product Outcome

The model no longer describes Inbox. Members ask in Chats or Telegram, where BR-FAMILY-ACTION-CONFIRMATION governs changes, and write dated notes in the Agenda.

## Rationale

The owner approved removing the code, the records and the definition on 30 December 2026. A definition of something that does not exist makes the model longer and less clear.

## Affected Product Areas

Chats, Telegram and the scope of the product.

## Open Questions

None.

## Product Acceptance

- No artifact of the model defines or uses Inbox.
- The existing journeys work as before.

## Out of Scope

The earlier shared web threads and the retired `@dm` assistant, which belong to the Chats step of #612.
