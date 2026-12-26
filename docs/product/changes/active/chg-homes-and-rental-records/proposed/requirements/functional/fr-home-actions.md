---
id: FR-HOME-ACTIONS
type: functional-requirement
title: "Use authorized home device capabilities"
status: draft
derived-from:
  - UC-CONTROL-HOME-DEVICE
  - BR-HOME-ACCESS
verification:
  - scenario-ref: SB-HOME-LIGHTS-CONFIRMED
  - scenario-ref: SB-HOME-GARAGE-REFUSED-IN-GROUP
  - scenario-ref: SB-HOME-RESULT-UNKNOWN
  - scenario: "An adult opens a lock from Chats after one confirmation; a child making the same request there is refused."
  - scenario: "Two adults ask to open the garage in their own Telegram conversation; the bot refuses and points to Chats."
  - scenario: "An adult asks in Chats to use a device that nobody has classified; it is refused until a manager classifies it."
  - scenario: "A scene that also unlocks the front door is requested in the group; it is refused as a security device."
  - scenario: "The operator has configured a home but no manager has opened it; the family can neither read nor use it."
  - scenario: "A scheduled agent job without a current approval tries to turn on a device; nothing happens."
  - scenario: "Telegram delivers a confirmation twice; the action is sent once."
  - scenario: "A member presses Confirm 11 minutes after the offer; nothing is sent."
  - scenario: "A member requests a supported temperature setting and sees the target dwelling and requested value before confirming."
uses-terms:
  - TERM-SECURITY-DEVICE
---

## Requirement

A linked member MUST be able to use supported home device operations from the dwelling view or an authorized conversation under BR-HOME-ACCESS. An ad hoc request uses one confirmation valid for 10 minutes. A supported advance authorization may cover eligible repeat actions under BR-HOME-ADVANCE-AUTHORIZATION. The product MUST check permission again at execution, send each authorized action at most once and report the device result or mark it unknown. Restricted security actions continue to require explicit confirmation by an adult in the authenticated web surface.

## Rationale

Asking is quicker than finding the right app. A confirmation shows what was understood before something moves at home.
