---
id: SB-TELEGRAM-ONE-DECISION
type: structured-behaviour
title: "One decision is enough for the bot to help"
status: active
illustrates:
  - BR-TELEGRAM-JOB-POLICY
  - UC-TELEGRAM-CONFIGURE-JOB
given:
  - "the family group is verified and the installation uses a local model"
when: "the manager reads what the group will be able to see and which model processes it, and lets the bot help"
then:
  - "a member can ask about the Agenda, the tasks, the areas, the lists and the inventory"
  - "a member can ask for a Plan or for shopping, and confirms each change"
  - "no other permission is needed, except for the documents of the family"
  - "if the model changes, the bot stops and the manager is asked again"
uses-terms:
  - TERM-TELEGRAM-FAMILY-GROUP
  - TERM-FAMILY-ACTION-POLICY
---

## Intent

A family does not have to understand a system of permissions.

## Boundaries

None.
