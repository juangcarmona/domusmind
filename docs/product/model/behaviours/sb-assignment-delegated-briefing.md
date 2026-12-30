---
id: SB-ASSIGNMENT-DELEGATED-BRIEFING
type: structured-behaviour
title: "A named coordinator collects authorized specialist reports on a schedule"
status: draft
illustrates: [UC-MANAGE-RECURRING-AGENT-ASSIGNMENT, BR-NAMED-AGENT-INSTANCES]
given:
  - "A member confirms a recurring prompt for Jeffrey to collect current reports from named specialists"
  - "Two specialists can contribute in the destination scope and one specialist has an operator-only report outside that scope"
when: "The scheduled occurrence runs"
then:
  - "Jeffrey obtains the two authorized contributions under the same occurrence and shared budget"
  - "One briefing attributes those contributions to the named instances"
  - "The briefing flags incomplete coverage without revealing the operator-only report"
  - "No specialist obtains a grant broader than the parent occurrence and no second publication is sent"
uses-terms: [TERM-AGENT-INSTANCE]
---

## Intent

A named coordinator collects authorized specialist reports on a schedule.

## Boundaries

Use synthetic specialist replies in CI. An authorized private operator briefing can include operator observations only under its separate grants.
