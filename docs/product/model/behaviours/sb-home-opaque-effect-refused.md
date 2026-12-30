---
id: SB-HOME-OPAQUE-EFFECT-REFUSED
type: structured-behaviour
title: "A script with unverified effects cannot be offered"
status: draft
illustrates:
  - UC-CONTROL-HOME-DEVICE
  - BR-HOME-ACCESS
given:
  - A script is advertised for a connected home
  - The devices or security effects it can affect cannot be established
when: A linked member asks to run the script from the family Telegram group
then:
  - No confirmation offer is created
  - No call is sent to Home Assistant
  - The response says that the scope of the action cannot be verified without revealing restricted resources
uses-terms:
  - TERM-INTEGRATION-CONNECTION
---

## Intent

A catalogue entry is insufficient authority for an operation with unknown effects.

## Boundaries

An operation with independently verifiable effects is evaluated against the current permissions for all its targets.
