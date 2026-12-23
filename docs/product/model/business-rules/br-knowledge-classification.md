---
id: BR-KNOWLEDGE-CLASSIFICATION
type: business-rule
title: "Observations, statements, inferences and verified results stay distinct"
status: draft
applies-to:
  - BC-AGENTS
  - BC-KNOWLEDGE
---

## Rule

A result MUST show whether each claim was observed, configured, stated by a person, inferred by an agent or verified, with its source and time. An inference MUST NOT be presented or stored as an observation or a verified result.

## Rationale

People act differently on "the sensor reads 19 degrees" and "the heating is probably off".

## Examples

- A configured service with no recent observation is shown as unknown, not as running.

## Exceptions

None.
