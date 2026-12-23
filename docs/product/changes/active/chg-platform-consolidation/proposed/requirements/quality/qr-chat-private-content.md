---
id: QR-CHAT-PRIVATE-CONTENT
type: quality-requirement
title: Protect private conversation content
status: active
quality-attribute: confidentiality
applies-to:
  - UC-CHAT-USE-CONVERSATIONS
verification:
  - scenario: An authenticated member outside a private thread cannot retrieve its thread metadata, messages or assistant responses.
  - scenario: A member whose household access ended cannot read any retained thread.
uses-terms:
  - TERM-CHAT-THREAD
  - TERM-CHAT-MESSAGE
  - TERM-ASSISTANT-RESPONSE
  - TERM-ASSISTANT-PROVIDER-TARGET
---
## Requirement

Private conversation content and assistant responses MUST be available only to authorized thread participants. Retained private content MUST NOT be used to answer the family group, given to an agent or copied to another household record.

## Measurement

For every private-thread read path, automated authorization scenarios verify that nonparticipants and members without household access receive no conversation content. A search of group answers, agent requests and agent memory after a marked test finds no private-thread text.
