---
id: SB-QUIET-HOURS-EXCEPTION
type: structured-behaviour
title: "One early call before a trip"
status: draft
illustrates:
  - UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS
  - BR-QUIET-HOURS
given:
  - Quiet hours are 22:00 to 08:00
  - Juan asked Owl to call them at 06:00 tomorrow because of a trip, and Owl shows the exception
when: Juan confirms
then:
  - The message is sent at 06:00 tomorrow
  - The day after, quiet hours apply as before
uses-terms:
  - TERM-QUIET-HOURS
---

## Intent

Allow a special day without changing the setting.

## Boundaries

An agent cannot decide an exception by itself.
