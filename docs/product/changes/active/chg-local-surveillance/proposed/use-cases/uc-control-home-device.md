---
id: UC-CONTROL-HOME-DEVICE
type: use-case
title: "Use a device at home"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors:
  - ACT-TELEGRAM-BOT
  - ACT-AGENT-WORKLOAD
bounded-context: BC-HOMES-AND-OPERATION
governed-by:
  - BR-HOME-ACCESS
  - BR-CONFIGURED-IS-NOT-AUTHORIZED
  - BR-TELEGRAM-CLOSED-AUDIENCE
  - BR-CHAT-MEMBER-ACCESS
uses-terms:
  - TERM-INTEGRATION-CONNECTION
  - TERM-SECURITY-DEVICE
---

## Goal

Change something at home by asking for it.

## Trigger

A linked member asks in a Telegram conversation or in Chats, for example "apaga las luces del salón" or "pon la calefacción a 21".

## Preconditions

The request concerns an ordinary device action. A manager has opened the home to the family and has not restricted the device. For a security device, the member is an adult using Chats in the web app.

## Main Flow

1. The product resolves the home and devices and discovers the action and current parameter constraints from the integration.
2. It shows each action, affected device and effective value with Confirm and Cancel.
3. The member who asked confirms once.
4. The product rechecks the permission, affected devices, action and constraints and sends each confirmed action at most once.
5. It reports the outcome for each device.

## Alternative Flows

- More than one device matches: the product asks which one, or shows the whole group of devices in one confirmation, such as all the living-room lights.
- The member cancels, or the offer expires: nothing happens.

## Failure Conditions

- A direct or indirect request to change monitoring is refused. Managers use the dwelling form in UC-MONITOR-DWELLING.
- A security device is requested in Telegram: the product refuses and says that an adult can do it from Chats.
- A child asks for a security device in Chats: the product refuses.
- Someone else presses Confirm: nothing happens.
- The device does not answer or does not report the new state: the product says that the result is unknown and does not send the action again.
- The home cannot be reached before dispatch: nothing is sent.
- A requested effect or parameter cannot be verified, or the scope changes before confirmation: the offer is unavailable or invalidated.
- One device confirms and another has an unknown outcome: both outcomes are shown separately.

## Postconditions

The home's history shows who requested the confirmed actions and their outcomes.
