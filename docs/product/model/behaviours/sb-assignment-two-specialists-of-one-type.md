---
id: SB-ASSIGNMENT-TWO-SPECIALISTS-OF-ONE-TYPE
type: structured-behaviour
title: "Named specialists of the same type keep distinct scopes"
status: draft
illustrates: [UC-MANAGE-RECURRING-AGENT-ASSIGNMENT, BR-NAMED-AGENT-INSTANCES]
given:
  - "An authorized operator configures two Beaver instances with separate scopes for two synthetic machines"
  - "One instance may read reports for the first machine and the other may read reports for the second"
when: "The operator selects each specialist in an authorized private context"
then:
  - "The product identifies each specialist by its own name and stable identity"
  - "Each instance can use only the separately granted machine and capability"
  - "Using their common type as a name does not silently select one instance"
uses-terms: [TERM-AGENT-INSTANCE]
---

## Intent

Named specialists of the same type keep distinct scopes.

## Boundaries

Instance configuration does not create node or operator authority.
