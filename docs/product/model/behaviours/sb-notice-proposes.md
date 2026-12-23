---
id: SB-NOTICE-PROPOSES
type: structured-behaviour
title: "Shepherd proposes and Gema decides"
status: draft
illustrates:
  - UC-TELEGRAM-GIVE-NOTICE
  - BR-AGENT-INITIATIVE
given:
  - The household Agenda shows an excursion tomorrow
  - Shepherd published a notice that proposes adding sandwiches to the shopping list
when: Gema presses Yes
then:
  - The sandwiches are added once
  - The list shows that Gema decided it
uses-terms:
  - TERM-FAMILY-ACTION-OFFER
---

## Intent

Let agents help first and people decide.

## Boundaries

If nobody answers, nothing is added and the notice is not repeated.
