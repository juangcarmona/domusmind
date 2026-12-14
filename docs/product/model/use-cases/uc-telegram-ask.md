---
id: UC-TELEGRAM-ASK
type: use-case
title: "Ask the bot a household question in the family group"
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors:
  - ACT-TELEGRAM-BOT
bounded-context: BC-CHATS
governed-by:
  - BR-TELEGRAM-CLOSED-AUDIENCE
  - BR-TELEGRAM-DELIVERY
uses-terms:
  - TERM-TELEGRAM-EXPLICIT-MENTION
  - TERM-TELEGRAM-GROUP-ANSWER
  - TERM-TELEGRAM-ATTRIBUTION
  - TERM-INBOX-PROPOSAL
---
## Goal

Get a useful answer visible to the closed family group without disclosing personal-only information or changing household records.

## Trigger

A bound, authorized person mentions the actual paired bot anywhere in an original text message in the paired group.

## Preconditions

The pairing, audience and integration grants are current. The sender is identifiable, not anonymous, forwarded, unbound or another bot. The operation and every disclosed datum are authorized for the sender, integration and entire audience.

## Main Flow

1. DomusMind identifies the bot mention and checks the update's identity before any model use.
2. It checks sender, integration and current closed-audience authority.
3. It reads relevant group-shareable household Agenda, Tasks, Lists or Areas using existing authorized operations and minimized context.
4. It produces an answer grounded only in those results.
5. It rechecks authority and sends the attributed result to the same group, exposing the delivery outcome without durable content history.
6. It erases transient invocation and reply content after completion, within the absolute retention limit.

## Alternative Flows

Ordinary messages cause no model invocation, domain read or history ingestion. Missing details require a new explicit text invocation that restates the necessary context; no cross-message Telegram conversation memory is retained. A request to change a household record directs the person to capture it in authenticated Inbox and approve any resulting proposal there; no Telegram content is automatically copied and no proposal is automatically staged.

## Failure Conditions

No answer is invented when authorized data is insufficient. Unsupported or unauthorized requests receive no household-data disclosure. Uncertain audience pauses data replies and publications. Definite transport failure may retry the same result within policy; an ambiguous send becomes uncertain without automatic resend.

## Postconditions

Only an eligible invocation can produce a group answer. No household record changed, and no Telegram conversation history exists in DomusMind. Web Chat history is unaffected.
