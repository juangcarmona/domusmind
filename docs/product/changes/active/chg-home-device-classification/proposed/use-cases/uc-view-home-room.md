---
id: UC-VIEW-HOME-ROOM
type: use-case
title: "Look at a room at home"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors: []
bounded-context: BC-HOMES-AND-OPERATION
governed-by:
  - BR-HOME-ACCESS
  - BR-HOME-DEVICE-REVIEW
  - BR-CONFIGURED-IS-NOT-AUTHORIZED
uses-terms:
  - TERM-HOME-DEVICE
  - TERM-INTEGRATION-CONNECTION
---

## Goal

See at a glance what is happening in one room without asking.

## Trigger

A linked member opens a room of a home in the web app.

## Preconditions

A manager has opened the home to the family.

## Main Flow

1. The product shows the room's classified home devices that are not restricted.
2. For each device it shows its current state and when it was last reported, such as a light that is on, a temperature of 21.4 °C or a door that is closed.

## Alternative Flows

- A device is a security device: the member sees its state. Acting on it still follows BR-HOME-ACCESS.

## Failure Conditions

- The home cannot be reached: the product says so and shows no state as current.
- A device is unavailable: the product says so for that device.
- The home is not open to the family: the member cannot open its rooms.

## Postconditions

Nothing in the home changed.
