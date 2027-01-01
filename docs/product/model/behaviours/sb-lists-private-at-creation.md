---
id: SB-LISTS-PRIVATE-AT-CREATION
type: structured-behaviour
title: "A list can be private from creation"
status: active
illustrates:
  - UC-LISTS-MAKE-LIST-PRIVATE
  - BR-LISTS-PRIVATE-LIST
given:
  - "Mira has current household access"
when: "Mira chooses Private while creating a list"
then:
  - "the list is private to Mira from its creation"
  - "Noel receives no shared version, list name, count or item content"
  - "the existing manager read exception applies if Mira is a child"
---

## Intent

A list can be private from creation.

## Boundaries

BR-LISTS-PRIVATE-LIST remains the audience authority.
