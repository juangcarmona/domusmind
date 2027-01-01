---
id: SB-LISTS-PRIVATE-DIRECT-AND-LINKED-READS
type: structured-behaviour
title: "Private lists stay hidden through direct and linked reads"
status: active
illustrates:
  - UC-LISTS-MAKE-LIST-PRIVATE
  - BR-LISTS-PRIVATE-LIST
given:
  - "Mira has a private list linked to a shared Plan and Area"
  - "Noel knows the list identifier and can open the Plan and Area"
when: "Noel browses Lists or requests direct detail or linked-entity lookup"
then:
  - "neither active nor archived browsing discloses the private list"
  - "detail and linked lookup disclose no list content, name or count"
  - "the Plan and Area show no private list cue"
---

## Intent

Private lists stay hidden through direct and linked reads.

## Boundaries

Existing action, lifecycle, agent-grant and conversation-audience rules continue to apply.
