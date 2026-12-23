---
id: FR-HOME-READINGS
type: functional-requirement
title: "Answer questions about the family's homes"
status: draft
derived-from:
  - UC-ASK-ABOUT-THE-HOME
  - BR-CONFIGURED-IS-NOT-AUTHORIZED
verification:
  - scenario: "A question about the living room returns value, unit, home, room and time of the reading."
  - scenario: "Two homes have a living room; the product asks which one."
  - scenario: "The sensor is unavailable; the answer says so and gives no outside temperature."
  - scenario: "A manager has allowed Agenda and list answers but not home readings; a question about the living room discloses nothing."
  - scenario: "One home is disconnected; the other still answers."
  - scenario: "A coverage table lists, for each connected home, what can be read, what cannot and why."
uses-terms:
  - TERM-INTEGRATION-CONNECTION
---

## Requirement

The product MUST read permitted sensors from one or more Home Assistant installations and answer in the family group with their source, unit and age. A manager MUST allow this for each home, separately from any other consent, and can withdraw it. It MUST NOT control devices. It MUST keep a coverage table for each home, so that a missing capability is visible.

## Rationale

Home Assistant already runs the homes. DomusMind makes its readings easy to ask for.
