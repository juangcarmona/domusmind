---
id: SB-HOME-ACTION-SCOPE-CHANGED
type: structured-behaviour
title: "A changed action scope invalidates an existing confirmation"
status: draft
illustrates:
  - UC-CONTROL-HOME-DEVICE
  - BR-HOME-ACCESS
given:
  - A linked member received a confirmation offer for a device action
  - Before confirmation, the integration changes the published effect to include an additional device
when: The member who asked confirms the original offer
then:
  - No action from the original offer is sent
  - The response says the offer changed and requires a new request or offer
uses-terms:
  - TERM-INTEGRATION-CONNECTION
---

## Intent

An offer is tied to what the member saw before confirmation.

## Boundaries

The updated action requires its own current scope and confirmation.
