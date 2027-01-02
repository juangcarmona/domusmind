---
id: FR-HOME-ACTIONS
type: functional-requirement
title: "Use home devices after one confirmation"
status: draft
derived-from:
  - UC-CONTROL-HOME-DEVICE
  - BR-HOME-ACCESS
verification:
  - scenario: "A request in Chats to run a scene that changes monitoring is refused even for a manager."
  - scenario-ref: SB-HOME-LIGHTS-CONFIRMED
  - scenario-ref: SB-HOME-GARAGE-REFUSED-IN-GROUP
  - scenario-ref: SB-HOME-RESULT-UNKNOWN
  - scenario: "An adult opens a lock from Chats after one confirmation; a child making the same request there is refused."
  - scenario: "Two adults ask to open the garage in their own Telegram conversation; the bot refuses and points to Chats."
  - scenario: "An adult asks in Chats to use a device that nobody has classified; it is refused until a manager classifies it."
  - scenario: "A scene that also unlocks the front door is requested in the group; it is refused as a security device."
  - scenario: "The operator has configured a home but no manager has opened it; the family can neither read nor use it."
  - scenario: "A scheduled agent job tries to turn on a device; nothing happens."
  - scenario: "Telegram delivers a confirmation twice; the action is sent once."
  - scenario: "A member presses Confirm 11 minutes after the offer; nothing is sent."
  - scenario-ref: SB-HOME-CLIMATE-BATCH-CONFIRMED
  - scenario-ref: SB-HOME-NEW-ACTION-DISCOVERED
  - scenario-ref: SB-HOME-OPAQUE-EFFECT-REFUSED
  - scenario-ref: SB-HOME-ACTION-SCOPE-CHANGED
  - scenario-ref: SB-HOME-ACTION-PARTIAL-RESULT
uses-terms:
  - TERM-SECURITY-DEVICE
---

## Requirement

A linked member MUST be able to perform ordinary device actions from Telegram and Chats, under BR-HOME-ACCESS: one confirmation for every action, and security devices only for adults in Chats. An offer lasts 10 minutes. The product MUST use actions described by the integration, validate target-specific arguments, and show concrete values for every target. It MUST recheck authority and effects before dispatch, send each confirmed action at most once and report the verified or unknown result for each target.

The device action path MUST exclude dwelling monitoring and any indirect change to its configuration. UC-MONITOR-DWELLING governs the manager’s web form.

It MUST NOT edit Home Assistant automations or configuration.

## Rationale

Asking is quicker than finding the right app. A confirmation shows what was understood before something moves at home.
