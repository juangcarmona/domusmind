---
id: FR-HOME-READINGS
type: functional-requirement
title: "Answer questions about the family's homes"
status: draft
derived-from:
  - UC-ASK-ABOUT-THE-HOME
  - UC-VIEW-HOME-ROOM
  - BR-HOME-ACCESS
verification:
  - scenario: "A question about the living room returns value, unit, home, room and time of the reading, in the group and in Chats."
  - scenario: "A sensor last reported three hours ago; the answer gives that value with its time, not as current."
  - scenario: "Two homes have a living room; the product asks which one."
  - scenario: "The sensor is unavailable; the answer says so and gives no outside temperature."
  - scenario: "A home cannot be reached; a question about who is there is answered as unknown, not as nobody."
  - scenario: "A manager restricts one camera in Settings; it can no longer be seen in the group or in Chats, and the others can."
  - scenario: "A member asks for a camera image in the group; it is delivered there and no model receives it."
  - scenario: "A member asks a home question in the household's primary language with words that no fixed phrase list holds; the product understands it and answers in that language."
  - scenario: "A coverage table lists, for each connected home, what can be read, what can be used, what cannot and why."
  - scenario: "With the home open, Vera opens the living room in the web app and sees the ceiling light on, 21.4 °C and the window closed, each with when it was last reported."
  - scenario: "A device in the room is unclassified, ignored or restricted; Vera cannot read its state from the room."
  - scenario: "The home is not open to the family; a member who is not a manager cannot open its rooms."
uses-terms:
  - TERM-INTEGRATION-CONNECTION
  - TERM-HOME-DEVICE
---

## Requirement

The product MUST read sensors, device states, presence and, where the home supports it, camera images from one or more Home Assistant installations, and answer in Telegram and in Chats with their source and age, in the household's primary language. Everything in a home that a manager has opened to the family MUST be readable by default. Settings MUST list what is known for each home and let a manager restrict it.

In the web app, every linked member MUST be able to open a room of a home that is open to the family and see its classified, unrestricted home devices with their current state and its age.

The product MUST keep a coverage table for each home, so that a missing capability is visible.

## Rationale

Home Assistant already runs the homes. Asking about them should need no setup beyond connecting them. The owner decided on 28 December 2026 that, with the home open, the whole family can open a room and see its devices with their state, as BR-HOME-ACCESS already allows them to read sensors and device states.
