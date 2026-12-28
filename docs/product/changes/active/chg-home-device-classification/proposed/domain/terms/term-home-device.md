---
id: TERM-HOME-DEVICE
type: domain-term
title: "Home device"
status: draft
defined-in: BC-HOMES-AND-OPERATION
uses-terms:
  - TERM-INTEGRATION-CONNECTION
---

## Definition

One physical device in a home, as its Home Assistant reports it, together with every Home Assistant entity it exposes. A sensor that reports temperature, humidity, battery and firmware is one home device with four entities.

## Distinguish From

- A Home Assistant entity: one reading or control of a device, such as its battery level or its switch. A manager classifies the device, not each entity, but can restrict a single entity.
- A security device: a home device that a manager has marked as one.
- An Asset: a thing the household keeps records about. A home device is what a connection reports, and it creates no Asset.

## Usage

A manager gives a home device its room, its kind and, where it applies, the security-device mark once, and they apply to all its entities. Until then nobody can read or use any of its entities.
