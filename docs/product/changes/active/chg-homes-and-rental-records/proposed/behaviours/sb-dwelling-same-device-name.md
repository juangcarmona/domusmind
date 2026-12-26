---
id: SB-DWELLING-SAME-DEVICE-NAME
type: structured-behaviour
title: "Resolve identical device names per dwelling"
status: draft
illustrates: [BR-HOME-ACCESS]
given:
  - "Two connected dwellings both have a living-room temperature sensor"
when: "A member asks for the living-room temperature without saying which dwelling"
then:
  - "DomusMind asks which dwelling the member means before returning a reading"
---

## Intent

Resolve identical device names per dwelling.

## Boundaries

A prior reference is useful only when it resolves the intended dwelling unambiguously.
