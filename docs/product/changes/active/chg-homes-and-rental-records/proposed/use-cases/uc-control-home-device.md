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
  - BR-HOME-ADVANCE-AUTHORIZATION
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

A linked member asks from the dwelling view, a Telegram conversation or Chats, for example "apaga las luces del salón" or "pon la calefacción a 21".

## Preconditions

A manager has opened the home to the family and has not restricted the device. For a security device, the member is an adult using Chats in the web app.

## Main Flow

1. The product works out the home, the device and the action.
2. It shows them with Confirm and Cancel.
3. The member who asked confirms once.
4. The product checks the permission and the device again and sends the action once.
5. It reports what the device says afterwards.

## Alternative Flows

- A named actor already has a current advance authorization for this exact action: DomusMind rechecks its limits and records its use.
- More than one device matches: the product asks which one, or shows the whole group of devices in one confirmation, such as all the living-room lights.
- The member cancels, or the offer expires: nothing happens.

## Failure Conditions

- A security device is requested in Telegram: the product refuses and says that an adult can do it from Chats.
- A child asks for a security device in Chats: the product refuses.
- Someone else presses Confirm: nothing happens.
- The device does not answer or does not report the new state: the product says that the result is unknown and does not send the action again.
- The home cannot be reached: nothing is sent.

## Postconditions

One authorized request sends at most one action. The home's history shows who asked for it and which approval it used.
