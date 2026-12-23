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
  - scenario: A member asks for the household day member by member; each person appears once and a person with nothing scheduled is shown as free.
  - scenario: Specialist agents and models are stopped; an Agenda question and a shared-list question still receive correct answers.
  - scenario: Separate eligible invocations ask about group-shareable Tasks, a shared List and Area ownership; each uses its existing authorized read operation without modifying any record.
  - scenario: A person asks about their private List; no private content or revealing metadata enters model context or the group reply.
  - scenario: An imported personal calendar entry is excluded from the household Agenda answer despite the sender having private read access.
  - scenario: A child-agenda-only integration grant refuses broader Tasks and Lists reads until separately expanded and explicitly issued.
  - scenario: An anonymous sender mentions the bot; no household capability or model invocation occurs.
  - scenario: A forwarded message mentions the bot; no household capability or model invocation occurs.
  - scenario: An unbound sender mentions the bot; no household capability or model invocation occurs.
  - scenario: Another bot mentions the paired bot; no household capability or model invocation occurs.
  - scenario: Mentioning a different bot does not invoke this bot. Neither does a reply without a mention, unless it answers a question, offer or earlier shopping result that the bot addressed to that member.
  - scenario: Duplicate delivery of an update does not repeat inference or produce another answer.
uses-terms:
  - TERM-TELEGRAM-GROUP-ANSWER
  - TERM-TELEGRAM-EXPLICIT-MENTION
  - TERM-TELEGRAM-ATTRIBUTION
---

## Requirement

The product MUST answer eligible original text invocations containing an actual mention of the paired bot anywhere in the message, not only at its start. It MUST reply to the same verified group using only the intersection of sender access, integration scope and whole-audience disclosure permission. Supported reads cover the group-shareable household Agenda, meals for the day, Tasks, Lists, Areas and the names and categories of current Household Assets, through existing authorized operations. No conversation from Chats, private List or owner-only external calendar entry may be disclosed. Ordinary conversation MUST NOT invoke models, query household data or enter history. Unknown, anonymous, forwarded and other-bot senders MUST NOT invoke household capabilities. Another accepted requirement may add a read to this list, with its own consent. No private-chat-first path, voice or attachment is supported by this requirement.

The result MUST identify the requester and effective producer, including provider target and fallback when inference is used. Missing or unsupported information MUST be reported honestly rather than invented. A request to change a household record MUST follow FR-TELEGRAM-HOUSEHOLD-ACTIONS.

## Rationale

A mention permits bounded assistance. It does not permit passive listening, broader disclosure or a change nobody confirmed.
