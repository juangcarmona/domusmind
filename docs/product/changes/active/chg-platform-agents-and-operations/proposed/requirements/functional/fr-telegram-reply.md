---
id: FR-TELEGRAM-REPLY
type: functional-requirement
title: "Answer requests in Telegram with information suitable for everyone there"
status: active
derived-from:
  - UC-TELEGRAM-ASK
  - BR-TELEGRAM-CLOSED-AUDIENCE
  - BR-TELEGRAM-DELIVERY
  - BR-AGENDA-ANSWER
  - BR-OWL-SPEAKS
verification:
  - scenario-ref: SB-TELEGRAM-GROUP-READ
  - scenario-ref: SB-TELEGRAM-ORDINARY-MESSAGE
  - scenario: A member asks for the household day member by member; each person appears once and a person with nothing scheduled is shown as free.
  - scenario: Specialist agents and models are stopped; an Agenda question and a shared-list question still receive correct answers.
  - scenario: Separate eligible invocations ask about group-shareable Tasks, a shared List and Area ownership; each uses its existing authorized read operation without modifying any record.
  - scenario: A person asks about their private List; no private content or revealing metadata enters model context or the group reply.
  - scenario-ref: SB-AGENDA-ANSWER-LOOKS-AHEAD
  - scenario-ref: SB-AGENDA-EXTERNAL-SHOWN-AS-BUSY
  - scenario: The text written by the agent lacks one entry of the day; the member receives the complete list instead.
  - scenario: A member asks what is in the Agenda without naming a day; the answer is about today.
  - scenario: A child-agenda-only integration grant refuses broader Tasks and Lists reads until separately expanded and explicitly issued.
  - scenario: An anonymous sender mentions the bot; no household capability or model invocation occurs.
  - scenario: A forwarded message mentions the bot; no household capability or model invocation occurs.
  - scenario: An unbound sender mentions the bot; no household capability or model invocation occurs.
  - scenario: Another bot mentions the paired bot; no household capability or model invocation occurs.
  - scenario: Mentioning a different bot does not invoke this bot. Neither does a reply without a mention in a conversation with several people, unless it answers a question, offer or earlier shopping result that the bot addressed to that member.
  - scenario: Duplicate delivery of an update does not repeat inference or produce another answer.
uses-terms:
  - TERM-TELEGRAM-GROUP-ANSWER
  - TERM-TELEGRAM-EXPLICIT-MENTION
  - TERM-TELEGRAM-ATTRIBUTION
---

## Requirement

The product MUST answer a linked member's request in any of the household's Telegram conversations, when the message contains an actual mention of the bot anywhere in it, or when that member is the only person in the conversation. It MUST answer in that same conversation, using only information that the member and everyone else in it may read. Supported reads cover the household Agenda, meals for the day, Tasks, Lists, Areas and the names and categories of current Household Assets, through existing authorized operations. Another accepted requirement may add a read, with its own consent. Nothing from another conversation may be disclosed, except remembered facts that are for the whole family (BR-REMEMBERED-FACTS). Answers about the Agenda follow BR-AGENDA-ANSWER, and personal calendars follow BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY.

A message that is not a request MUST NOT start a model or query household data. An agent that lacks context may open the recent messages of that conversation, under BR-RECENT-MESSAGES. Unknown, anonymous, forwarded and other-bot senders MUST NOT invoke household capabilities. Voice and attachments are not supported by this requirement.

Answers MUST be signed as BR-OWL-SPEAKS says, and Owl MUST name the agents that worked on one when a member asks. The answer MUST identify the requester, the provider that handled it when a model was used, and any fallback. Missing or unsupported information MUST be reported honestly rather than invented. A request to change a household record MUST follow FR-TELEGRAM-HOUSEHOLD-ACTIONS.

## Rationale

A request permits bounded help to the people in that conversation. It does not permit wider disclosure or a change nobody confirmed.
