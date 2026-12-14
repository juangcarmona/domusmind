---
id: FR-TELEGRAM-REPLY
type: functional-requirement
title: "Answer actual bot mentions with audience-safe household information"
status: active
derived-from:
  - UC-TELEGRAM-ASK
  - BR-TELEGRAM-CLOSED-AUDIENCE
  - BR-TELEGRAM-DELIVERY
verification:
  - scenario-ref: SB-TELEGRAM-GROUP-READ
  - scenario-ref: SB-TELEGRAM-ORDINARY-MESSAGE
  - scenario-ref: SB-TELEGRAM-ACTION-TO-INBOX
  - scenario: Separate eligible invocations ask about group-shareable Tasks, a shared List and Area ownership; each uses its existing authorized read operation without modifying any record.
  - scenario: A person asks about their private List; no private content or revealing metadata enters model context or the group reply.
  - scenario: An imported personal calendar entry is excluded from the household Agenda answer despite the sender having private read access.
  - scenario: A child-agenda-only integration grant refuses broader Tasks and Lists reads until separately expanded and explicitly issued.
  - scenario: An anonymous sender mentions the bot; no household capability or model invocation occurs.
  - scenario: A forwarded message mentions the bot; no household capability or model invocation occurs.
  - scenario: An unbound sender mentions the bot; no household capability or model invocation occurs.
  - scenario: Another bot mentions the paired bot; no household capability or model invocation occurs.
  - scenario: Mentioning a different bot or replying without an actual mention does not invoke this bot.
  - scenario: Duplicate delivery of an update does not repeat inference or produce another answer.
uses-terms:
  - TERM-TELEGRAM-GROUP-ANSWER
  - TERM-TELEGRAM-EXPLICIT-MENTION
  - TERM-TELEGRAM-ATTRIBUTION
---
## Requirement

The product MUST answer eligible original text invocations containing an actual mention of the paired bot anywhere in the message, not only at its start. It MUST reply to the same verified group using only the intersection of sender access, integration scope and whole-audience disclosure permission. Initial supported reads cover group-shareable household Agenda, Tasks, Lists and Areas through existing authorized operations; no private Chat history, private List or owner-only external calendar entry may be disclosed. Ordinary conversation MUST NOT invoke models, query household data or enter history. Unknown, anonymous, forwarded and other-bot senders MUST NOT invoke household capabilities. No private-chat-first path, voice or attachments is supported in this slice.

The result MUST identify the requester and effective producer, including provider target and fallback when inference is used. Missing or unsupported information MUST be reported honestly rather than invented. Telegram action requests MUST direct the person to authenticated Inbox capture and normal proposal approval; the product MUST NOT automatically copy Telegram message content, stage proposals, accept group approval or invoke household commands.

## Rationale

A mention permits bounded assistance, not passive listening, broader disclosure or household changes.
