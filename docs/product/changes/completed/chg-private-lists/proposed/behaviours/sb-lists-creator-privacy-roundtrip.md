---
id: SB-LISTS-CREATOR-PRIVACY-ROUNDTRIP
type: structured-behaviour
title: "The creator makes a list private and shares it again"
status: active
illustrates:
  - UC-LISTS-MAKE-LIST-PRIVATE
  - BR-LISTS-PRIVATE-LIST
given:
  - "Mira created an active shared list"
when: "Mira makes it private in the web and later shares it again"
then:
  - "the web shows each selected audience"
  - "the same list and items remain"
  - "Noel loses access while it is private and regains ordinary access when shared"
  - "Noel cannot change the visibility of a list Mira created"
---

## Intent

The creator makes a list private and shares it again.

## Boundaries

Existing action, lifecycle, agent-grant and conversation-audience rules continue to apply.
