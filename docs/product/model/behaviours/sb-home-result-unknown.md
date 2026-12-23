---
id: SB-HOME-RESULT-UNKNOWN
type: structured-behaviour
title: "A device that does not answer is not told twice"
status: draft
illustrates:
  - UC-CONTROL-HOME-DEVICE
  - BR-HOME-ACCESS
given:
  - A member confirmed turning on the heating
  - The action was sent
when: The home does not report the new state in time
then:
  - The product says that the result is unknown
  - It does not send the action again
uses-terms:
  - TERM-INTEGRATION-CONNECTION
---

## Intent

Be honest about physical results.

## Boundaries

The member can ask for the current state or make a new request.
