---
id: SB-HOME-LIGHTS-CONFIRMED
type: structured-behaviour
title: "A child turns off the lights from the group"
status: draft
illustrates:
  - UC-CONTROL-HOME-DEVICE
  - BR-HOME-ACCESS
given:
  - Vera is a linked child
  - She asked the bot to turn off the living-room lights and it shows that action
when: Vera confirms
then:
  - The lights are turned off once
  - The bot reports the state the lights give
uses-terms:
  - TERM-INTEGRATION-CONNECTION
---

## Intent

Let the whole family use ordinary devices.

## Boundaries

No action on a device is applied without a confirmation.
