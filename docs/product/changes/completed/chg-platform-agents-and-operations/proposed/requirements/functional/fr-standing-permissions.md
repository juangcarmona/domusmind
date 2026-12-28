---
id: FR-STANDING-PERMISSIONS
type: functional-requirement
title: "Give, see and withdraw standing permissions"
status: draft
derived-from:
  - UC-GIVE-STANDING-PERMISSION
  - BR-STANDING-PERMISSION
verification:
  - scenario: "Milk is covered; it is added once, and the group sees what changed and why, with Undo."
  - scenario: "A permission covers milk; the agent wants to add coffee and asks."
  - scenario: "An adult asks to cancel appointments without confirmation from now on; it is refused."
  - scenario: "A child gives a permission; it is refused."
  - scenario: "A permission is withdrawn by another adult; the next change is proposed instead."
uses-terms:
  - TERM-STANDING-PERMISSION
---

## Requirement

The product MUST let adults give, see and withdraw standing permissions, check the current one before every change, and name it in the message that reports the change.

## Rationale

A permission that people forget must still be easy to find and remove.
