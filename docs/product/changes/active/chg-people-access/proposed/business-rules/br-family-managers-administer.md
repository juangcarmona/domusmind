---
id: BR-FAMILY-MANAGERS-ADMINISTER
type: business-rule
title: "Only managers administer the household"
status: active
uses-terms:
  - TERM-MANAGER
  - TERM-MEMBER-ACCESS
  - TERM-MEMBER-ROLE
  - TERM-HOUSEHOLD-SETTINGS
provenance:
  source: "openspec/specs/family/spec.md (Member Core Details Update, Member Access Provisioning); docs/_legacy/04_contexts/family-member-management.md (Permission rules); interview: product owner decision Q-0023 (E-0158); interview: product owner decision Q-0024 (E-0158); interview: product owner decision Q-0025 (E-0158)"
  confidence: high
  recovered-from: documentation
---

## Rule

Only a manager may:

- add people and pets, remove pets and record a person's departure (Q-0024, #664);
- change the household settings: name, icon, primary language, first day of week and date format (decided: Q-0025);
- change another person's core details (name, role, birth date), change their own role and designate an adult as manager (observed: openspec/specs/family/spec.md, Member Core Details Update; decided: Q-0023);
- invite another person, replace or revoke a pending invitation link, and disable or re-enable another person's application access.

A manager MUST NOT take away another manager's designation or access, including through a role change, departure or invitation action. Only the manager who holds the designation may resign, subject to BR-FAMILY-KEEPS-A-MANAGER. In a serious case the platform operator intervenes (#738).

Account recovery follows UC-FAMILY-RECOVER-ACCESS (#737).

Any household member may view the directory, and a person may edit their own profile (observed: family-member-management.md, Permission rules).

## Rationale

Household administration needs clear authority so the roster, settings and access stay trustworthy (inferred).

## Examples

- A manager changes a child's role from Child to Adult.
- A non-manager trying to change another person's name is rejected (observed: scenario "Non-manager cannot update another member's core details").
- A non-manager corrects their own birth date: allowed (decided: Q-0023).
- A non-manager tries to change their own role from Child to Adult: rejected (decided: Q-0023).
- A non-manager tries to add a pet: rejected (decided: Q-0024).

## Exceptions

The operator's household authority is limited to the cases above. A person who is not a manager may change their own name and birth date, but not their own role (decided: Q-0023).
