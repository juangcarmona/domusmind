---
id: SB-FAMILY-NON-MANAGER-ADD-REJECTED
type: structured-behaviour
title: "Only a manager adds people and pets"
status: active
illustrates:
  - UC-FAMILY-ADD-MEMBER
  - BR-FAMILY-MANAGERS-ADMINISTER
  - UC-FAMILY-REGISTER-PET
given:
  - "the requester is an adult who is not a manager, or a child"
when: "they add a person, a pet or a manager"
then:
  - "it is refused"
  - "the household has the same people"
uses-terms:
  - TERM-MANAGER
  - TERM-MEMBER
  - TERM-PET
---

## Intent

Who belongs to the household is a decision of its managers.

## Boundaries

None.
