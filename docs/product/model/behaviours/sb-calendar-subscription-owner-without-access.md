---
id: SB-CALENDAR-SUBSCRIPTION-OWNER-WITHOUT-ACCESS
type: structured-behaviour
title: "A private link stops when its owner loses access"
status: active
illustrates:
  - UC-CALENDAR-READ-SUBSCRIPTION-FEED
  - BR-CALENDAR-SUBSCRIPTION-ACCESS
given:
  - "Luis and a manager have a subscription each"
when: "the manager disables the access of Luis"
then:
  - "the link of Luis gives nothing"
  - "the link of the manager still works"
uses-terms:
  - TERM-CALENDAR-SUBSCRIPTION
---

## Intent

A person who can no longer enter does not keep reading the plans of the household from outside.

## Boundaries

None.
