---
id: SB-FAMILY-SETTINGS-NON-MANAGER-REJECTED
type: structured-behaviour
title: "Only a manager changes the settings of the household"
status: active
illustrates:
  - UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS
  - BR-FAMILY-MANAGERS-ADMINISTER
given:
  - "a person who is not a manager"
when: "they change the name or the first day of the week"
then:
  - "it is refused"
  - "the settings are the same"
uses-terms:
  - TERM-HOUSEHOLD-SETTINGS
  - TERM-MANAGER
---

## Intent

The settings affect everyone.

## Boundaries

None.
