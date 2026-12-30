---
id: SB-FAMILY-MANAGER-KEEPS-OWN-ACCESS
type: structured-behaviour
title: "A manager does not end their own access"
status: active
illustrates:
  - UC-FAMILY-DISABLE-MEMBER-ACCESS
  - BR-FAMILY-MANAGER-KEEPS-OWN-ACCESS
given:
  - "a manager with active access"
when: "they disable their own access"
then:
  - "it is refused"
  - "their access stays active"
uses-terms:
  - TERM-MANAGER
  - TERM-MEMBER-ACCESS
---

## Intent

Nobody locks themselves out by mistake.

## Boundaries

None.
