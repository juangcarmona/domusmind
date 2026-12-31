---
id: SB-WEB-ADMINISTRATION-OVERVIEW
type: structured-behaviour
title: "The operator sees what waits for a decision"
status: active
illustrates:
  - UC-WEB-ADMINISTER-INSTALLATION
given:
  - "a proposed skill version waits for a decision"
  - "yesterday's run of an automation did not happen"
when: "the operator opens Administration"
then:
  - "the proposed version is shown among what waits for a decision"
  - "the run is shown among what needs attention"
  - "each one leads to its section"
  - "nothing was activated, retried or changed"
uses-terms:
  - TERM-AGENT-SKILL
  - TERM-WORK-TRIGGER
---

## Intent

The operator starts from what needs them, not from a list of settings.

## Boundaries

The overview does not decide. Each section asks for its own confirmation.
