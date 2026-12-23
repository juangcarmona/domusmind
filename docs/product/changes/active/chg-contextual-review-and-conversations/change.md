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
    cause-digest: sha256:fa5ef92b757548998c4b623ef78f19f325ecc4714a6df4a058e52e178bbc9f51
    reason: "The existing privacy rules still protect authorized historical records and any retained API access."
  - id: QR-CHAT-PRIVATE-CONTENT
    cause: UC-CHAT-ASK-ASSISTANT
    relationship: 'applies-to'
    digest: sha256:b58936e309e9fea5898eddefd2c44a8c6eebdb25d268add2f59a3d2c3667baca
    cause-digest: sha256:fa5ef92b757548998c4b623ef78f19f325ecc4714a6df4a058e52e178bbc9f51
    reason: "The existing privacy rules still protect authorized historical records and any retained API access."
  - id: FR-CHAT-ASK-ASSISTANT
    cause: UC-CHAT-ASK-ASSISTANT
    relationship: 'derived-from'
    digest: sha256:db3f154f813d074cac902e755f3af966bcf889ac6ddc7356927eeb79eedc3a11
    cause-digest: sha256:fa5ef92b757548998c4b623ef78f19f325ecc4714a6df4a058e52e178bbc9f51
    reason: "The web archive changes navigation and affordances. The retained API keeps its existing authorization and behavior."
  - id: SB-CHAT-PRIVATE-ACTION-STAYS-PRIVATE
    cause: UC-CHAT-ASK-ASSISTANT
    relationship: 'illustrates'
    digest: sha256:18482a9a56db0aa6adf66adccb7fb7297ccd6a8c6ddf7fb2eaad64eae3a2fda2
    cause-digest: sha256:fa5ef92b757548998c4b623ef78f19f325ecc4714a6df4a058e52e178bbc9f51
    reason: "The scenario remains valid for the retained API. The web archive does not initiate or execute these actions."
  - id: SB-CHAT-STAGE-PLAN-PROPOSAL
    cause: UC-CHAT-ASK-ASSISTANT
    relationship: 'illustrates'
    digest: sha256:2f4cc65798d5c767e50e8814ccaba500477856b87427bc6bc5fa7dc5f766c15b
    cause-digest: sha256:fa5ef92b757548998c4b623ef78f19f325ecc4714a6df4a058e52e178bbc9f51
    reason: "The scenario remains valid for the retained API. The web archive does not initiate or execute these actions."
  - id: QR-CHAT-PRIVATE-CONTENT
    cause: UC-CHAT-USE-CONVERSATIONS
    relationship: 'applies-to'
    digest: sha256:b58936e309e9fea5898eddefd2c44a8c6eebdb25d268add2f59a3d2c3667baca
    cause-digest: sha256:2b70795a117927240201011cb6bf60bf28813f63e843e1a204507ec2ebdc352b
    reason: "The existing privacy rules still protect authorized historical records and any retained API access."
  - id: FR-CHAT-MANAGE-THREADS
    cause: UC-CHAT-USE-CONVERSATIONS
    relationship: 'derived-from'
    digest: sha256:ca38e0324cedc282b3ad87f3f482eb85bf0772b6aeb509468f9b18a4559a7418
    cause-digest: sha256:2b70795a117927240201011cb6bf60bf28813f63e843e1a204507ec2ebdc352b
    reason: "The web archive changes navigation and affordances. The retained API keeps its existing authorization and behavior."
  - id: QR-INBOX-PRIVATE-HOUSEHOLD-DATA
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'applies-to'
    digest: sha256:90b04c52585e12c8c0083b41322685067f69f32783fd280db0e895f7714debb3
    cause-digest: sha256:7790bbf787af21c226bd52132681278d76781b820f683f72e7954b2418c2430f
    reason: "The existing privacy rules still protect authorized historical records and any retained API access."
  - id: FR-INBOX-CAPTURE
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'derived-from'
    digest: sha256:522b9c28e76f8f2f7c113be168f53020be4cbd7abdbfaea52b28577d98a9e2db
    cause-digest: sha256:7790bbf787af21c226bd52132681278d76781b820f683f72e7954b2418c2430f
    reason: "The web archive changes navigation and affordances. The retained API keeps its existing authorization and behavior."
  - id: FR-INBOX-INTERPRET
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'derived-from'
    digest: sha256:8655bde49845f4278b7ad37baeab11421c4ae263138f278a4a902d6aef1fcee8
    cause-digest: sha256:7790bbf787af21c226bd52132681278d76781b820f683f72e7954b2418c2430f
    reason: "The web archive changes navigation and affordances. The retained API keeps its existing authorization and behavior."
  - id: FR-INBOX-REVIEW
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'derived-from'
    digest: sha256:38d5e9eae4b9ca17bf8f545451fc58bea64d06318c9d65e4ff3dd7d1385e8147
    cause-digest: sha256:7790bbf787af21c226bd52132681278d76781b820f683f72e7954b2418c2430f
    reason: "The web archive changes navigation and affordances. The retained API keeps its existing authorization and behavior."
  - id: SB-CHAT-STAGE-PLAN-PROPOSAL
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:2f4cc65798d5c767e50e8814ccaba500477856b87427bc6bc5fa7dc5f766c15b
    cause-digest: sha256:7790bbf787af21c226bd52132681278d76781b820f683f72e7954b2418c2430f
    reason: "The scenario remains valid for the retained API. The web archive does not initiate or execute these actions."
  - id: SB-INBOX-APPLIED-PROPOSAL-CANNOT-EXECUTE-AGAIN
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:1648350c0aae8c7c8419cfe297fea3da7eea2f4197d46a1898d30c593974f704
    cause-digest: sha256:7790bbf787af21c226bd52132681278d76781b820f683f72e7954b2418c2430f
    reason: "The scenario remains valid for the retained API. The web archive does not initiate or execute these actions."
  - id: SB-INBOX-APPLY-PROPOSAL
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:3e4088750fb7da5d4ca71595e53ad7e5aee7d83f8a1ba89bf35ccd49051a762c
    cause-digest: sha256:7790bbf787af21c226bd52132681278d76781b820f683f72e7954b2418c2430f
    reason: "The scenario remains valid for the retained API. The web archive does not initiate or execute these actions."
  - id: SB-INBOX-APPROVE-PROPOSAL
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:089d5bad9e4c0cdbd7a78d761442bfaa43abf63ab70f1570e0338665ab9fc99f
    cause-digest: sha256:7790bbf787af21c226bd52132681278d76781b820f683f72e7954b2418c2430f
    reason: "The scenario remains valid for the retained API. The web archive does not initiate or execute these actions."
  - id: SB-INBOX-CAPTURE-NOTE
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:760150bc6aa3364ef8a325cea1c5a930535c0a548dfbc4e5aae8376439897d7c
    cause-digest: sha256:7790bbf787af21c226bd52132681278d76781b820f683f72e7954b2418c2430f
    reason: "The scenario remains valid for the retained API. The web archive does not initiate or execute these actions."
  - id: SB-INBOX-INTERPRET-NOTE
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:2e224a21b4ec2829332dcb5728389ee770b31ba4701a69f0a3ce290925878ba4
    cause-digest: sha256:7790bbf787af21c226bd52132681278d76781b820f683f72e7954b2418c2430f
    reason: "The scenario remains valid for the retained API. The web archive does not initiate or execute these actions."
  - id: SB-INBOX-INVALID-PROPOSAL
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:817471f2f741035a52442ae02ec71ed68c954ad6a86a6c729c09b4489ce735a5
    cause-digest: sha256:7790bbf787af21c226bd52132681278d76781b820f683f72e7954b2418c2430f
    reason: "The scenario remains valid for the retained API. The web archive does not initiate or execute these actions."
  - id: SB-INBOX-REAPPROVE-CORRECTED-PROPOSAL
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:006ae048f59dc44279436be42da03ccef19167c1e3172dd8cbde8641f9a50520
    cause-digest: sha256:7790bbf787af21c226bd52132681278d76781b820f683f72e7954b2418c2430f
    reason: "The scenario remains valid for the retained API. The web archive does not initiate or execute these actions."
  - id: SB-INBOX-RECOVER-UNAPPLIED-FAILURE
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:d29471982db39e2242bcfa80ead88d8be75256147350babdd540779a4e25c537
    cause-digest: sha256:7790bbf787af21c226bd52132681278d76781b820f683f72e7954b2418c2430f
    reason: "The scenario remains valid for the retained API. The web archive does not initiate or execute these actions."
  - id: SB-INBOX-REJECT-PROPOSAL
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:476c41edabc786729668b9c7f05a72c350b3465c3d598b079413fd9940a46100
    cause-digest: sha256:7790bbf787af21c226bd52132681278d76781b820f683f72e7954b2418c2430f
    reason: "The scenario remains valid for the retained API. The web archive does not initiate or execute these actions."
  - id: SB-INBOX-UNAUTHORIZED-PROPOSAL
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'illustrates'
    digest: sha256:c799f331deda3233b0c67382da1aa6d29ebdf2b6abf084ae30c0255f4378b8f6
    cause-digest: sha256:7790bbf787af21c226bd52132681278d76781b820f683f72e7954b2418c2430f
    reason: "The scenario remains valid for the retained API. The web archive does not initiate or execute these actions."
  - id: LC-INBOX-PROPOSAL
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: 'transitions[].realized-by'
    digest: sha256:6a279f3f478b30f7097d5ad9356fe3cd391905b302d9a7b82e88e0c47e494599
    cause-digest: sha256:7790bbf787af21c226bd52132681278d76781b820f683f72e7954b2418c2430f
    reason: "The proposal lifecycle remains authoritative for retained API operations and historical decisions shown in the archive."
---

## Problem

The web Inbox and Chats sections interrupted household work. Routine Telegram requests could send a member to Inbox to repeat work already started in the group.

## Intended Product Outcome

On 22 December 2026 Juan explicitly retired Inbox and Chats from normal DomusMind navigation and directed routine Telegram writes to finish in the group. Existing authenticated links open read-only notes, proposal decisions and conversation history. Agenda, Lists and the existing Telegram receiver remain the everyday surfaces for this slice.

## Rationale

Members can finish list and self Plan requests in the conversation where they started. Keeping read-only archive access protects existing history and the ability to review earlier decisions.

## Affected Product Areas

Desktop and mobile navigation, historical notes and threads, and [the family Telegram action flow](../chg-telegram-family-actions/change.md). Notes, proposal decisions, messages, provider attribution and existing audit records stay under their current access rules.

## Open Questions

Any later changes to archival retention or access beyond the existing authenticated deeplinks need a separate decision.

## Product Acceptance

- Desktop and mobile navigation omit Inbox and Chats. The existing authenticated URLs still show authorized historical records without forms for new captures or messages.
- Routine Telegram named-list and self Plan requests finish in the group. An unavailable action or blocked time explains its status there.
- Existing records and audit remain accessible under the same authorization. Release requires the usual review and merge of this Product Change.

## Out of Scope

Storage deletion, backend API retirement, migration of conversation history, and changes to the web Agenda.


## Tracking

<https://github.com/juangcarmona/domusmind/issues/439>
