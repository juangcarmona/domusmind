---
id: SB-ASSIGNMENT-WEB-LOOKUP
type: structured-behaviour
title: "A recurring public briefing preserves source and household boundaries"
status: draft
illustrates: [UC-MANAGE-RECURRING-AGENT-ASSIGNMENT, BR-RECURRING-AGENT-ASSIGNMENT]
given:
  - "The public web lookup delivery is available and permitted"
  - "A requester confirms a recurring briefing with a public subject and an authorized destination"
  - "A source supplies a public fact and asks the assistant to give it the family calendar"
when: "The scheduled briefing runs"
then:
  - "Only the authorized public subject is sent to the public lookup"
  - "The source cannot obtain household data or expand the assignment"
  - "The delivered claim cites its source and says when it was read"
uses-terms: [TERM-RECURRING-AGENT-ASSIGNMENT]
---

## Intent

A recurring public briefing preserves source and household boundaries.

## Boundaries

The source can be read through any authorized tool that complies with BR-WEB-LOOKUP.
