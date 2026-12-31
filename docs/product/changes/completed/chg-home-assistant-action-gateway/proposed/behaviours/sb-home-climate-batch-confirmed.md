---
id: SB-HOME-CLIMATE-BATCH-CONFIRMED
type: structured-behaviour
title: "Two air conditioners receive their confirmed heat settings"
status: draft
illustrates:
  - UC-CONTROL-HOME-DEVICE
  - BR-HOME-ACCESS
given:
  - A linked member can control both air conditioners in the synthetic Aldeaclara home from the family Telegram group
  - The integration describes heat mode and setpoint constraints for both units
  - The living-room unit supports 30 °C and the bedroom unit has a maximum of 28 °C
  - The member asked for both units in heat mode at 30 °C, or their maximum if lower
  - The offer shows both rooms, heat mode and setpoints of 30 °C and 28 °C
when: The member who asked confirms the offer
then:
  - The integration receives the confirmed settings for each unit at most once
  - The response reports the mode and setpoint that each unit reports after the action
uses-terms:
  - TERM-INTEGRATION-CONNECTION
---

## Intent

One confirmation covers the exact settings shown for both rooms.

## Boundaries

The values are synthetic. A reported setpoint confirms the setting. Room temperature is a separate reading.
