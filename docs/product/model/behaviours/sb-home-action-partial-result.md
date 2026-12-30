---
id: SB-HOME-ACTION-PARTIAL-RESULT
type: structured-behaviour
title: "A multi-device response separates verified and unknown results"
status: draft
illustrates:
  - UC-CONTROL-HOME-DEVICE
  - BR-HOME-ACCESS
given:
  - A linked member confirmed the heat settings for two authorized air conditioners
  - The first unit reports the requested mode and setpoint
  - The second unit provides no evidence of the outcome after the call
when: DomusMind reports the outcome
then:
  - The first unit is shown as verified
  - The second unit is shown with an unknown result
  - The action on the second unit is not automatically repeated
uses-terms:
  - TERM-INTEGRATION-CONNECTION
---

## Intent

Members can tell which equipment confirmed the change.

## Boundaries

A response from Home Assistant that only accepts a call does not confirm the requested device state.
