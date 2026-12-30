---
id: SB-HOME-NEW-ACTION-DISCOVERED
type: structured-behaviour
title: "A newly described device action works through the existing gateway"
status: draft
illustrates:
  - UC-CONTROL-HOME-DEVICE
  - BR-HOME-ACCESS
given:
  - A connected home is open under consent that covers direct actions of known scope
  - A classified device publishes a new action with a required duration in minutes and a verifiable effect limited to that device
  - The DomusMind version used before the action was published is still running
  - A linked member asked for the new action for 15 minutes and the offer shows the home, device, action and duration
  - No action has been sent
when: The member who asked confirms the offer
then:
  - The integration receives the new action for the shown target with a duration of 15 minutes once
  - The member receives the reported outcome
uses-terms:
  - TERM-INTEGRATION-CONNECTION
---

## Intent

A connected home can expose a newly published action through the same product version.

## Boundaries

This example assumes the effect and required parameter constraints can be verified.
