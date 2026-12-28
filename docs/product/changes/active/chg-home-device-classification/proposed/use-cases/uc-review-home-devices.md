---
id: UC-REVIEW-HOME-DEVICES
type: use-case
title: "Review the devices of a home"
status: draft
primary-actor: ACT-HOUSEHOLD-MANAGER
supporting-actors: []
bounded-context: BC-HOMES-AND-OPERATION
governed-by:
  - BR-HOME-DEVICE-REVIEW
  - BR-HOME-ACCESS
  - BR-CONFIGURED-IS-NOT-AUTHORIZED
uses-terms:
  - TERM-HOME-DEVICE
  - TERM-SECURITY-DEVICE
  - TERM-INTEGRATION-CONNECTION
  - TERM-MANAGER
---

## Goal

Decide once, for each physical device, where it is, what it is and whether the family can use it.

## Trigger

A manager opens the review queue of a home that has new devices, or opens a device that is already classified or ignored.

## Preconditions

The operator has authorized discovery of the home's catalogue. The person is a manager of the household the home belongs to.

## Main Flow

1. The product lists the new home devices of that home by their Home Assistant names, each with its entities, and keeps technical entities grouped and collapsed.
2. For each device it shows the suggested room, kind and, where it applies, the security-device mark.
3. The manager confirms or changes the suggestion and saves it for the whole device.
4. The device leaves the queue and its unrestricted entities can be read and used under BR-HOME-ACCESS.

## Alternative Flows

- The manager restricts the device: it leaves the queue and nobody can read or use it.
- The manager restricts one entity of a classified device: that entity cannot be read or used, and the others keep the device's classification.
- The manager ignores the device: it leaves the queue for the Ignored group, stays unclassified and changes no permission.
- The manager opens the Ignored group and classifies or restricts a device from it.

## Failure Conditions

- The home's devices changed since the manager opened the queue: nothing is saved and the manager reviews the current devices.
- The person is no longer a manager when saving: nothing is saved.

## Postconditions

Each device the manager handled is classified, restricted or ignored. Nothing was saved without the manager's confirmation, and Home Assistant did not change.
