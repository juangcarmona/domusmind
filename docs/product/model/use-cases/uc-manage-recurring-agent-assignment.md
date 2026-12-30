---
id: UC-MANAGE-RECURRING-AGENT-ASSIGNMENT
type: use-case
title: Ask an agent for a recurring result
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
bounded-context: BC-AGENTS
governed-by: [BR-RECURRING-AGENT-ASSIGNMENT, BR-NAMED-AGENT-INSTANCES, BR-TRIGGER-IS-NOT-PUBLICATION, BR-TELEGRAM-JOB-POLICY, BR-TELEGRAM-CONVERSATIONS, BR-AGENDA-ANSWER, BR-WEB-LOOKUP]
uses-terms: [TERM-RECURRING-AGENT-ASSIGNMENT]
---

## Goal

Give a chosen agent an editable prompt to run repeatedly and see when it runs, what it reads, where it publishes and what happened.

## Trigger

A member asks their chosen agent in Chats or Telegram to repeat work. They may specify their own selection criteria, format and different times on different days.

## Preconditions

The requester is a current linked member and may use that conversation. The requested sources, schedule and destination are supported and can be verified before activation. A family-group assignment requires the requester's current manager authority and the current group grants.

## Main Flow

1. The selected agent interprets the request and asks for any material detail still missing, such as a vague weekend time.
2. DomusMind shows the exact editable prompt, source scopes and detail, concrete timing rules with their time zone, and the verified destination and audience.
3. The requester reviews or edits the prompt and confirms the displayed assignment.
4. Each eligible occurrence runs the saved prompt with the selected agent, reads only authorized evidence and publishes one result to the confirmed destination under its current rules.
5. The requester can inspect recent occurrences and their separate delivery outcomes, try a private preview, pause, edit, resume or delete the assignment in Agents.

## Alternative Flows

- If the Agenda was read successfully but the model fails or its summary cannot be verified, publish the complete simple Agenda.
- An edit outside the confirmed scope produces a new disabled preview. The requester confirms the new scope before it can run.
- Quiet hours postpone an eligible occurrence under the destination's policy. A duplicate occasion remains one occurrence and one logical delivery.

## Failure Conditions

- The requester cannot enable family-group delivery, or the destination or sources cannot be verified. No assignment is enabled.
- Authority or the verified group audience changes during a run. Suppress the result and stop the assignment if the requester or group loses the required authority.
- The occurrence cannot run. Record the cause if known and send a permitted private notice. An unclear delivery stays uncertain and does not trigger an automatic repeat.

## Postconditions

The requester can see the assignment and recent result and delivery statuses in Agents. The assignment retains authority only for its confirmed scope and while its sources and audience remain authorized.
