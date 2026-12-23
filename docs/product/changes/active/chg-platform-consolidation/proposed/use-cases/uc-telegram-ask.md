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
  - BR-DIRECT-READS-WITHOUT-AGENTS
  - BR-HOUSEHOLD-CONTENT-PROCESSING
uses-terms:
  - TERM-TELEGRAM-EXPLICIT-MENTION
  - TERM-TELEGRAM-GROUP-ANSWER
  - TERM-TELEGRAM-ATTRIBUTION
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

Ordinary messages cause no model invocation, domain read or history ingestion. When a detail is missing, the product asks and the same person answers by replying to that question. The product keeps no conversation text between requests; it may remember which list a member is using (TERM-CURRENT-LIST). A request to change a household record follows UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION in the same chat. The group's answer for a day uses the same household Agenda scope as the scheduled summary, and it may present that day member by member, showing a member with nothing scheduled as free.

## Failure Conditions

No answer is invented when authorized data is insufficient. Unsupported or unauthorized requests receive no household-data disclosure. Uncertain audience pauses data replies and publications. Definite transport failure may retry the same result within policy; an ambiguous send becomes uncertain without automatic resend.

## Postconditions

Only an eligible invocation can produce a group answer. No household record changed, and no Telegram conversation history exists in DomusMind. Web Chat history is unaffected.
