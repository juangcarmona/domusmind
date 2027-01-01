---
id: BR-FAMILY-KEEPS-A-MANAGER
type: business-rule
title: "A household always has a manager who can enter"
status: active
applies-to:
  - BC-FAMILY
uses-terms:
  - TERM-MANAGER
  - TERM-MEMBER-ACCESS
---

## Rule

A manager MUST NOT give up the role, or change to a role that is not Adult, unless another manager has active access. A pending invitation is not enough. This also applies when a manager wants to leave. For loss of the sole manager's sign-in account, see UC-FAMILY-RECOVER-ACCESS.

## Rationale

Without a manager, nobody can add people, change the settings or give access, and the household cannot repair it. The owner decided it on 30 December 2026.

## Examples

- Ana is the only manager and wants to stop. She makes Luis a manager. Once he has entered, she can stop.

## Exceptions

None.
