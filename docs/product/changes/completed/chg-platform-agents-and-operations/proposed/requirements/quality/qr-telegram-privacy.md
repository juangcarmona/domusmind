---
id: QR-TELEGRAM-PRIVACY
type: quality-requirement
title: "Keep little Telegram content and say what is kept"
status: active
quality-attribute: confidentiality
applies-to:
  - UC-TELEGRAM-PAIR-GROUP
  - UC-TELEGRAM-ASK
  - UC-TELEGRAM-CONFIGURE-JOB
  - UC-TELEGRAM-PUBLISH
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - UC-TELEGRAM-START-CONVERSATION
  - UC-TELEGRAM-REMIND
  - UC-TELEGRAM-GIVE-NOTICE
verification:
  - scenario-ref: SB-TELEGRAM-ORDINARY-MESSAGE
  - scenario: The text of a publication, reminder or notice is erased after it is sent and never survives 24 hours; a request and its answer stay only in the conversation history.
  - scenario: Exhausted and uncertain deliveries retain only redacted metadata and no invocation or generated message body.
  - scenario: Delivery metadata is automatically deleted after 30 days, without enabling old updates or occurrences to be replayed as current work.
  - scenario: Pairing, grant and schedule security audits contain actor, action, time and binding identifiers only and are deleted 90 days after revocation.
  - scenario: Before pairing, invocation use and job enablement, people can inspect what Telegram and each hosted or local producer receive, their retention boundary and Telegram deletion instructions.
  - scenario: Operational logs and retained diagnostics contain no Telegram message bodies, provider context, bot tokens or credentials.
  - scenario: An unapproved audience or private-only source is excluded before any provider context is constructed.
uses-terms:
  - TERM-TELEGRAM-GROUP-ANSWER
  - TERM-TELEGRAM-AUTOMATED-PUBLICATION
  - TERM-TELEGRAM-DELIVERY-OUTCOME
  - TERM-ASSISTANT-PROVIDER-TARGET
---

## Requirement

DomusMind MUST keep only two kinds of text from Telegram: conversation history, which is what members asked the bot and what it answered, and the last 100 messages of each conversation. BR-CHAT-MEMBER-ACCESS and BR-RECENT-MESSAGES say who can read or use them and when they are deleted. A remembered fact is a short statement and not a message; BR-REMEMBERED-FACTS governs it. Any other message content MUST be erased when the work that needed it ends, and always within 24 hours. That includes the text of reminders, notices and publications.

A message that is not addressed to the bot MUST NOT start a model, read household data or produce an answer. Operational records MUST NOT contain message content, embeddings, model transcripts, provider context or credentials.

Delivery metadata is limited to opaque update and occurrence identifiers, destination binding, status, timestamps, retry count and redacted error category, and is deleted after 30 days. Security audit metadata for pairing, conversations, grants and schedules records actor, action, time and binding identifiers, and expires 90 days after the binding or authorization is revoked. An open offer keeps only the change it proposes until it is decided or expires. Undo keeps only what is needed to reverse one change and is removed when it is used or expires. A current-list hint keeps only references to the member, the conversation and the list. To recognise a reply to an earlier result, the product uses the message identifier in its delivery record.

Replay protection MUST NOT rely on keeping message bodies or extending these metadata lifetimes; expired work is stale and cannot execute again.

Before the bot is used in a conversation, the product MUST say there what it keeps, for how long, who can read it, which hosted or local providers may receive it, and that Telegram keeps its own copy under its own policy. It MUST explain how to delete messages in Telegram and MUST NOT promise to delete them there. Credentials MUST remain secret and MUST NOT enter ordinary member views, issues or logs.

## Measurement

Marked test messages are sent, some addressed to the bot and some not. After 100 newer messages, none of the unaddressed ones can be found in DomusMind. Before that, they are found only among the recent messages of their conversation, and never in another conversation, a log, a metric, a trace or agent memory. After a conversation is deleted or the bot is removed, neither its history nor its recent messages can be found. Checks at 24 hours, 30 days and 90 days after revocation find no expired content or metadata. These are acceptance obligations, not claims of performed runtime tests.
