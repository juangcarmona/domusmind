---
id: SB-FAMILY-SOLE-MANAGER-RECOVERY
type: structured-behaviour
title: The operator helps the sole manager recover access
status: active
illustrates:
  - UC-FAMILY-RECOVER-ACCESS
given:
  - Oren is the only manager and has lost his sign-in account. Lia is another adult.
when: The operator sends Oren a recovery invitation.
then:
  - Oren receives a new invitation for his existing record and Lia receives notice.
  - Oren remains the manager.
uses-terms:
  - TERM-MEMBER-ACCESS
---

## Intent

Let the family recover without appointing a new manager.

## Boundaries

None.
