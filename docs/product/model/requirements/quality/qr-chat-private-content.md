---
id: QR-CHAT-PRIVATE-CONTENT
type: quality-requirement
title: Protect private conversation content
status: active
quality-attribute: confidentiality
applies-to:
  - UC-CHAT-USE-CONVERSATIONS
  - UC-CHAT-ASK-ASSISTANT
verification:
  - scenario: Another authenticated member, including a manager, cannot retrieve the metadata, messages or assistant responses of an adult's thread.
  - scenario: A member who is not a manager cannot retrieve a child's thread.
  - scenario: The assistant's household queries for a response are limited by the invoking member's existing access.
uses-terms:
  - TERM-CHAT-THREAD
  - TERM-CHAT-MESSAGE
  - TERM-ASSISTANT-RESPONSE
  - TERM-ASSISTANT-PROVIDER-TARGET
---
## Requirement

Private conversation content and assistant responses MUST be available only to the member who owns the thread and, when that member is a child, to household managers. Assistant queries MUST respect the invoking member's existing household-data permissions. Text from a private conversation MUST NOT reach the family group, any other member, another conversation, agent operating history, telemetry or logs. A change made from it appears in its own area without the conversation.

## Measurement

For every private-thread read and write path, automated authorization scenarios verify that nobody outside BR-CHAT-MEMBER-ACCESS receives conversation content. Assistant-query scenarios verify that provider context includes only information the invoking member may access. A search of group answers, agent records and logs after a marked test finds no private text.
