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

The home nodes lost power and it has returned.

## Journey Narrative

1. Machines and services start.
2. An alert from outside the home says which services are still down. If there are none, a recovery notice says how long it took.
3. The group's audience is checked. A member asks "@bot qué toca hoy" and gets the answer.
4. The operator checks the services that agents use, with the time each was last seen.

## Variants and Branches

- Identity does not start: signed-out members cannot enter the web app. The alert names it.
- Specialist agents do not start: the Agenda and lists still answer, and the alert names the agents.
- A daily summary was missed: it is skipped if it is too late.

## Completion Conditions

Every service is either working or named as down, and nobody had to verify the family group again.
