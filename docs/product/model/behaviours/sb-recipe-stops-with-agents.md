---
id: SB-RECIPE-STOPS-WITH-AGENTS
type: structured-behaviour
title: "Scheduled maintenance stops with all the agents"
status: active
illustrates:
  - UC-MAINTAIN-MACHINE-WITH-RECIPE
  - BR-MAINTENANCE-RECIPES
  - BR-STOPPING-AGENTS
given:
  - "the operator approved a recipe for every night"
when: "An adult stops all agents before the night run"
then:
  - "the run does not start"
  - "the next nights do not run either until the operator starts the recipe again"
uses-terms:
  - TERM-MAINTENANCE-RECIPE
---

## Intent

Stopping everything includes what works alone.

## Boundaries

None.
