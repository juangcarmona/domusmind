---
id: SB-FAMILY-MANAGER-ACCESS-PROTECTED
type: structured-behaviour
title: One manager cannot block another
status: active
illustrates:
  - UC-FAMILY-DISABLE-MEMBER-ACCESS
given:
  - Rina and Emil are managers with active access.
when: Rina tries to disable Emil's access.
then:
  - DomusMind rejects the request and Emil can still enter.
uses-terms:
  - TERM-MEMBER-ACCESS
---

## Intent

Protect access independently of the designation.

## Boundaries

None.
