---
id: SB-FAMILY-MANAGER-ROLE-PROTECTED
type: structured-behaviour
title: One manager cannot demote another
status: active
illustrates:
  - UC-FAMILY-UPDATE-MEMBER-DETAILS
given:
  - Rina and Emil are managers with active access.
when: Rina changes Emil's role to Child, which would remove his manager designation.
then:
  - DomusMind rejects the edit and Emil remains an adult and a manager.
uses-terms:
  - TERM-MEMBER-ACCESS
---

## Intent

Protect the designation even when another manager can still enter.

## Boundaries

None.
