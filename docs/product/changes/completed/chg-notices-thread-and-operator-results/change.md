---
id: CHG-NOTICES-THREAD-AND-OPERATOR-RESULTS
type: product-change
title: 'Deliver work results to a Notices thread and keep operator-only results with their creator'
status: applied
base-revision: '3defab0c0a04899c4a96896f5346968f0d817d6a'
operations:
  add:
    - TERM-NOTICES-THREAD
  modify:
    - BR-TRIGGER-IS-NOT-PUBLICATION
    - TERM-ASSISTANT-RESPONSE
    - TERM-CHAT-THREAD
  remove: []
unaffected:
  - id: BC-AGENTS
    cause: BR-TRIGGER-IS-NOT-PUBLICATION
    relationship: applies-to
    digest: sha256:b5e11ce0d85204011e5be0bdb31efb0ab6718be411e1f2fdef1e126581e74cde
    cause-digest: sha256:d7a4bcf25e48bd66612f2a9be8792ece17af7be6da1280416325ef25bf1eae40
    reason: "The decision does not change what this artifact says or requires."
  - id: FR-WORK-TRIGGERS
    cause: BR-TRIGGER-IS-NOT-PUBLICATION
    relationship: derived-from
    digest: sha256:3c5becd708e018ce126d92bd17ac9b6b3986d99d035ce8ce8660c0df7a67cf52
    cause-digest: sha256:d7a4bcf25e48bd66612f2a9be8792ece17af7be6da1280416325ef25bf1eae40
    reason: "The decision does not change what this artifact says or requires."
  - id: UC-MANAGE-WORK-TRIGGER
    cause: BR-TRIGGER-IS-NOT-PUBLICATION
    relationship: governed-by
    digest: sha256:399ce276b70612f2fb707d42a58e95cc60763f755e555047ae17139812868583
    cause-digest: sha256:d7a4bcf25e48bd66612f2a9be8792ece17af7be6da1280416325ef25bf1eae40
    reason: "The decision does not change what this artifact says or requires."
  - id: LC-WORK-TRIGGER
    cause: BR-TRIGGER-IS-NOT-PUBLICATION
    relationship: transitions[].governed-by
    digest: sha256:ed9596817a2a9efc410245f7e22e150b6c4c77588c328d925c197f43125fe81d
    cause-digest: sha256:d7a4bcf25e48bd66612f2a9be8792ece17af7be6da1280416325ef25bf1eae40
    reason: "The decision does not change what this artifact says or requires."
  - id: BR-CHAT-ASSISTANT-READ-ONLY
    cause: TERM-ASSISTANT-RESPONSE
    relationship: uses-terms
    digest: sha256:448795bb447986548ba1c0cf9e9aa432ab4a1779885f831273a34b8b64e1a3b6
    cause-digest: sha256:260d7b76f983b758021a5159b367a63db057b994c5e3f31be456888cdd5319fa
    reason: "The decision does not change what this artifact says or requires."
  - id: FR-CHAT-ASK-ASSISTANT
    cause: TERM-ASSISTANT-RESPONSE
    relationship: uses-terms
    digest: sha256:efe823ebbcd4108fc6dd783f61f9833c0400645f6736c59e2756a8ffd08b659d
    cause-digest: sha256:260d7b76f983b758021a5159b367a63db057b994c5e3f31be456888cdd5319fa
    reason: "The decision does not change what this artifact says or requires."
  - id: QR-ASSISTANT-PROVIDER-PRIVACY
    cause: TERM-ASSISTANT-RESPONSE
    relationship: uses-terms
    digest: sha256:53c54e57872a7a64589fc061ad86f73f462ff8e234652657ed0b76d068c86b1d
    cause-digest: sha256:260d7b76f983b758021a5159b367a63db057b994c5e3f31be456888cdd5319fa
    reason: "The decision does not change what this artifact says or requires."
  - id: QR-CHAT-PRIVATE-CONTENT
    cause: TERM-ASSISTANT-RESPONSE
    relationship: uses-terms
    digest: sha256:5edf8e45690acc32381890ef05c78bb36a1b32441fec357922108dd477635c85
    cause-digest: sha256:260d7b76f983b758021a5159b367a63db057b994c5e3f31be456888cdd5319fa
    reason: "The decision does not change what this artifact says or requires."
  - id: UC-CHAT-ASK-ASSISTANT
    cause: TERM-ASSISTANT-RESPONSE
    relationship: uses-terms
    digest: sha256:e66df42eb85e087fea2b76508e54a34508dd8ac39bbefc902e9d03a6a7faf19d
    cause-digest: sha256:260d7b76f983b758021a5159b367a63db057b994c5e3f31be456888cdd5319fa
    reason: "The decision does not change what this artifact says or requires."
  - id: BR-CHAT-MEMBER-ACCESS
    cause: TERM-CHAT-THREAD
    relationship: uses-terms
    digest: sha256:df8c2e1717f2b8bfff34d56dd17fd6457390a5a94149635661183c6d2103cfae
    cause-digest: sha256:9954626c74011f96b4129073b401a4b0cc83f95b66c2b8eddae9bd6b31434fce
    reason: "The decision does not change what this artifact says or requires."
  - id: FR-CHAT-MANAGE-THREADS
    cause: TERM-CHAT-THREAD
    relationship: uses-terms
    digest: sha256:059bf489e279d4155fa67822e9b92b16d0fa2d975ce96f80b94c6822d430ba35
    cause-digest: sha256:9954626c74011f96b4129073b401a4b0cc83f95b66c2b8eddae9bd6b31434fce
    reason: "The decision does not change what this artifact says or requires."
  - id: QR-CHAT-PRIVATE-CONTENT
    cause: TERM-CHAT-THREAD
    relationship: uses-terms
    digest: sha256:5edf8e45690acc32381890ef05c78bb36a1b32441fec357922108dd477635c85
    cause-digest: sha256:9954626c74011f96b4129073b401a4b0cc83f95b66c2b8eddae9bd6b31434fce
    reason: "The decision does not change what this artifact says or requires."
  - id: SB-CHAT-MANAGER-READS-CHILD
    cause: TERM-CHAT-THREAD
    relationship: uses-terms
    digest: sha256:a9a275060e7f484dd01ec46fac0aa69fc19bd18dc0c618dfc0efe36f35caee6f
    cause-digest: sha256:9954626c74011f96b4129073b401a4b0cc83f95b66c2b8eddae9bd6b31434fce
    reason: "The decision does not change what this artifact says or requires."
  - id: SB-CHAT-PRIVATE-ACTION-STAYS-PRIVATE
    cause: TERM-CHAT-THREAD
    relationship: uses-terms
    digest: sha256:342ecfe2071ab26cb9a13b9032677e5d5aa25492ddbd0eae61188ea9cc7cb838
    cause-digest: sha256:9954626c74011f96b4129073b401a4b0cc83f95b66c2b8eddae9bd6b31434fce
    reason: "The decision does not change what this artifact says or requires."
  - id: SB-CHAT-PRIVATE-STAYS-PRIVATE
    cause: TERM-CHAT-THREAD
    relationship: uses-terms
    digest: sha256:455e22f402ff06d21ebb878dc734bb49759c030e4d4bdd55266da3b47f693318
    cause-digest: sha256:9954626c74011f96b4129073b401a4b0cc83f95b66c2b8eddae9bd6b31434fce
    reason: "The decision does not change what this artifact says or requires."
  - id: SB-CHAT-STAGE-PLAN-PROPOSAL
    cause: TERM-CHAT-THREAD
    relationship: uses-terms
    digest: sha256:76b97ca77e8e4e67b81b0852024dcefd5f32d52855c164c7771616d38f6f61ee
    cause-digest: sha256:9954626c74011f96b4129073b401a4b0cc83f95b66c2b8eddae9bd6b31434fce
    reason: "The decision does not change what this artifact says or requires."
  - id: TERM-CHAT-MESSAGE
    cause: TERM-CHAT-THREAD
    relationship: uses-terms
    digest: sha256:38f6565f9927a43bcd3c6da52be95191a64d5421fdaecd8429c2e9eaacadda4c
    cause-digest: sha256:9954626c74011f96b4129073b401a4b0cc83f95b66c2b8eddae9bd6b31434fce
    reason: "The decision does not change what this artifact says or requires."
  - id: UC-CHAT-ASK-ASSISTANT
    cause: TERM-CHAT-THREAD
    relationship: uses-terms
    digest: sha256:e66df42eb85e087fea2b76508e54a34508dd8ac39bbefc902e9d03a6a7faf19d
    cause-digest: sha256:9954626c74011f96b4129073b401a4b0cc83f95b66c2b8eddae9bd6b31434fce
    reason: "The decision does not change what this artifact says or requires."
  - id: UC-CHAT-USE-CONVERSATIONS
    cause: TERM-CHAT-THREAD
    relationship: uses-terms
    digest: sha256:12e1a2b26668e20638db0d364e57ee0c210b5a26c23c99bab55fcbdd7e51f2c2
    cause-digest: sha256:9954626c74011f96b4129073b401a4b0cc83f95b66c2b8eddae9bd6b31434fce
    reason: "The decision does not change what this artifact says or requires."
---

## Problem

The owner's decision of 25 December 2026 said that the result of an operator-only job goes to "the operator's own conversation in Chats", but the model has no such conversation. A Chat thread is a private conversation started by a member, an assistant response always answers a member's message, and nothing says which operator receives the result. The decision also assumed a private Telegram conversation can be paired, which is not yet possible.

## Intended Product Outcome

DomusMind keeps one Notices thread for each member. The agent that ran a job writes a published result into it, signed with the agent's name, and the result answers no member message. The result of an operator-only job goes only to the member who created the trigger. For now it is not delivered in Telegram: private Telegram pairing is a later, separate piece of work.

## Rationale

The owner answered on 25 December 2026:

| Question | Answer | What it changed |
| --- | --- | --- |
| Which conversation is "the operator's own"? | A Notices thread that DomusMind creates for each member, where the agent writes the result and names itself | TERM-NOTICES-THREAD, TERM-CHAT-THREAD, TERM-ASSISTANT-RESPONSE |
| Which operator receives an operator-only result? | The member who created the trigger | BR-TRIGGER-IS-NOT-PUBLICATION |
| What happens in Telegram for operator-only results? | Nothing for now; private Telegram pairing comes later | BR-TRIGGER-IS-NOT-PUBLICATION |

## Affected Product Areas

Chats (threads and agent messages) and Agents (work triggers).

## Open Questions

None.

## Product Acceptance

- A published operator-only result appears in the Notices thread of the member who created the trigger, signed by the agent, and in no other thread.
- No other operator, no family member and no Telegram conversation receives it.
- A member has at most one Notices thread, created the first time it is needed.

## Out of Scope

- Linking a private Telegram conversation to one person, and delivering operator-only results there.
- Family and personal-agent publications, which keep the audiences of BR-TELEGRAM-JOB-POLICY and BR-TELEGRAM-CONVERSATIONS.
- Delivery: code, screens and the Chats API are not part of this definition.
