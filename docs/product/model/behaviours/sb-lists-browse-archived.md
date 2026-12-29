---
id: SB-LISTS-BROWSE-ARCHIVED
type: structured-behaviour
title: "The archived lists of the household are shown on request"
status: active
illustrates:
  - UC-LISTS-BROWSE-LISTS
given:
  - "a household has an active list and an archived list"
when: "a person asks for the household's archived lists"
then:
  - "the archived list appears with its name"
  - "the active list does not appear among them"
uses-terms:
  - TERM-ARCHIVED-LIST
---

## Intent

A person can find a list that was put away, to read it or to restore it.

## Boundaries

Does not say in which order archived lists appear.
