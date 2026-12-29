---
id: FR-HOME-DEVICE-REVIEW
type: functional-requirement
title: "Classify home devices once, from a review queue"
status: draft
derived-from:
  - UC-REVIEW-HOME-DEVICES
  - BR-HOME-DEVICE-REVIEW
  - BR-CONFIGURED-IS-NOT-AUTHORIZED
verification:
  - scenario: "A sensor that reports temperature, humidity, battery and firmware appears once in the queue; the manager sets room and kind once and all four entities take them."
  - scenario: "The manager restricts only the battery entity of a classified sensor; temperature and humidity stay readable and the battery level is not."
  - scenario: "The manager ignores a new device; it leaves the queue, appears under Ignored, no permission changes, and a member asking about it is told that it is not available until a manager classifies it."
  - scenario: "The manager classifies a device from the Ignored group; its unrestricted entities can then be read."
  - scenario: "The manager restricts a new device; it leaves the queue and nobody can read or use it."
  - scenario: "A new lock in the Home Assistant area for the entrance is suggested as entrance, lock and security device; nothing is saved until the manager confirms, and afterwards only adults can use it from Chats."
  - scenario: "Update entities, identify buttons, battery diagnostics and the sun appear in a collapsed technical group, not among the devices to review."
  - scenario: "The operator authorizes discovery of a home's catalogue; the manager sees Home Assistant device and entity names without another review, and no state can be read until state reading is reviewed and verified."
  - scenario: "A member who is not a manager cannot open the review queue."
uses-terms:
  - TERM-HOME-DEVICE
  - TERM-SECURITY-DEVICE
---

## Requirement

Settings MUST list each home's devices as home devices with their entities, by their Home Assistant names once the operator has authorized discovery of the catalogue. A manager MUST be able to classify a home device once, with room, kind and security-device mark for all its entities, and to restrict a whole device or a single entity.

New devices MUST wait in a review queue per home, with Classify, Restrict and Ignore. Ignore MUST only move the device to a recoverable Ignored group, leaving it unclassified and every permission unchanged. Suggestions MUST NOT be saved until a manager confirms them. Technical entities MUST stay listed, grouped and collapsed.

## Rationale

A physical sensor is one thing in a room. Reviewing it once, by a name a person recognises, is what makes classify-before-use workable.
