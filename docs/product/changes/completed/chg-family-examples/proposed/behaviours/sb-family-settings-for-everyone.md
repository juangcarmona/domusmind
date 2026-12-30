---
id: SB-FAMILY-SETTINGS-FOR-EVERYONE
type: structured-behaviour
title: "The settings of the household are for everyone"
status: active
illustrates:
  - UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS
  - BR-FAMILY-MANAGERS-ADMINISTER
given:
  - "a household with a manager and another person"
when: "the manager changes its name and sets Sunday as the first day of the week"
then:
  - "the other person sees the new name"
  - "the week of the Agenda starts on Sunday for them too"
uses-terms:
  - TERM-HOUSEHOLD-SETTINGS
---

## Intent

Everybody at home sees the same week.

## Boundaries

None.
