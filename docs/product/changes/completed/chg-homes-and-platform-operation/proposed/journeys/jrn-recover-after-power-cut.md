---
id: JRN-RECOVER-AFTER-POWER-CUT
type: journey
title: "Return to normal after a power cut"
status: draft
primary-actor: ACT-PLATFORM-OPERATOR
steps:
  - use-case: UC-RECOVER-PLATFORM
  - use-case: UC-INSPECT-PLATFORM-NODES
  - use-case: UC-TELEGRAM-ASK
---

## Intended Outcome

The family uses DomusMind again after a power cut without setting anything up, and the operator knows what did not come back.

## Entry Conditions

The home nodes lost power, it has returned and the server has started.

## Journey Narrative

1. Machines and services start.
2. The operator sees which services are still down, if any.
3. The group's audience is checked. A member asks "@bot qué toca hoy" and gets the answer.
4. The operator checks the services that agents use, with the time each was last seen.

## Variants and Branches

- Identity does not start: signed-out members cannot enter the web app. The operator sees it named as down.
- Specialist agents do not start: the Agenda and lists still answer, and the operator sees the agents named as down.
- A daily summary was missed: if it is more than 30 minutes overdue it is not sent by itself. The manager responsible is told and can retry it (BR-TELEGRAM-JOB-POLICY).

## Completion Conditions

Every service is either working or named as down, and nobody had to verify the family group again.
