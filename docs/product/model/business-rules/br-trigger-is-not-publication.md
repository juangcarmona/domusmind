---
id: BR-TRIGGER-IS-NOT-PUBLICATION
type: business-rule
title: "Starting work does not allow reading or publishing"
status: draft
applies-to:
  - BC-AGENTS
uses-terms:
  - TERM-NOTICES-THREAD
  - TERM-WORK-TRIGGER
---

## Rule

- A new recurring trigger starts disabled. A preview shows its next occurrences and runs nothing.
- Enabling a trigger grants neither access to a source nor permission to publish the result. Each is decided separately.
- Each occurrence runs at most once, also after a restart or a change of owner. An occurrence that cannot run within its time limit does not run late by itself. The product tells the person responsible for the job that it did not run, says why or that the cause is not known, and offers to retry. Retrying runs it once, after the current permission is checked again. Two occurrences of one job never run together. A repeated local time runs once and a nonexistent one is skipped.
- "Nothing new", "source unavailable" and "not allowed" are different outcomes. When a source has nothing new, no model is called and no message is sent.
- If a delivery is uncertain, it is checked before anything is sent again.
- A result that a person has chosen to publish goes to the internal chat (Chats, the web app's household conversations) and to Telegram, and nowhere else. Each delivery reaches only the conversation that the existing rules allow for it: the family group for a family publication (BR-TELEGRAM-JOB-POLICY), or the private conversation of the person responsible for a personal agent's job (BR-TELEGRAM-CONVERSATIONS), in Telegram and in the matching household conversation of the internal chat. Closed-audience and delivery checks apply immediately before every send (BR-TELEGRAM-CLOSED-AUDIENCE, BR-TELEGRAM-DELIVERY).
- The result of an operator-only job, which has no family audience and no personal agent, goes only to the member who created the trigger, in that member's Notices thread in Chats (TERM-NOTICES-THREAD). It reaches nobody else: not another operator, not the family group and not another member's thread. Telegram does not deliver it for now. This limit is only for operator-only results. It does not apply to a personal agent's job, whose result can go to the private Telegram conversation of the person responsible.

## Rationale

A schedule can repeat a mistake every day, so starting, reading and publishing need separate decisions. The owner decided on 25 December 2026 that Telegram is a channel for published results, and refined the same day that the internal chat is one too. Who may receive them stays as the existing rules say; an operator-only job reaches only the member who created it. The owner decided the same day that DomusMind keeps one Notices thread per member, that the agent which ran the job writes the result there, that the creator of the trigger is the recipient, and that Telegram delivery for operator-only results waits for private Telegram pairing.

## Examples

- The Friday research could not run because the local model was down. The person responsible is told, and chooses Retry on Saturday.
- The weekly research draft is ready on Friday. It stays a draft until someone chooses to publish that edition. When they do, it is sent to the family group in Telegram, if the group's audience is currently verified, and appears in the household conversation of the internal chat.
- A source-health check that only the operator runs finishes. Its result appears in the Notices thread of the member who created the trigger, signed by the agent that ran it. No other operator and no family member sees it, and nothing is sent to Telegram.

## Exceptions

A recurring agent assignment may authorize future editions together through a separate explicit confirmation under BR-RECURRING-AGENT-ASSIGNMENT. The confirmed destination is the only one that receives its result. An explicitly requested daily Agenda assignment can publish a verified empty day. Every send retains its current authorization, occurrence and delivery checks. Family publications follow BR-TELEGRAM-JOB-POLICY.
