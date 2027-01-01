---
id: TERM-ROUTINE
type: domain-term
title: Routine
status: active
defined-in: BC-TASKS
synonyms: []
uses-terms:
  - TERM-ROUTINE-RECURRENCE
  - TERM-ROUTINE-SCOPE
  - TERM-ROUTINE-OCCURRENCE
  - TERM-TASK
provenance:
  source: "openspec/specs/tasks/spec.md (Purpose, Routine Creation, Notes 1); docs/_legacy/04_contexts/tasks.md (Aggregate Roots, Routine; Routine Projection Model); src/backend/DomusMind.Domain/Tasks/Routine.cs; interview: product owner decision Q-0006 (E-0158); interview: product owner decision Q-0007 (E-0158); interview: product owner decision Q-0058 (E-0158)"
  confidence: high
  recovered-from: documentation
---

## Definition

A routine describes an activity that repeats, such as feeding the cat every morning or a dance lesson every Thursday at 17:00.

A routine has a name, a scope (the whole household or specific people), a colour and a recurrence; it is active or paused (observed: openspec/specs/tasks/spec.md, Routine Creation, Routine Pause). Routine kind is not part of the product (decided: Q-0006). A pause may name a date until which it lasts, and the routine resumes automatically on that date (decided: Q-0007). It may carry a time of day, which may affect ordering in time-aware views (observed: openspec/specs/tasks/spec.md, Routine Creation), and an end time after that time and an Area (decided: Q-0058; observed: src/backend/DomusMind.Domain/Tasks/Routine.cs, ValueObjects/RoutineSchedule.cs).

## Distinguish From

- Task (TERM-TASK) is a piece of work that someone creates explicitly. A routine projects occurrences without creating tasks.
- Plan (TERM-PLAN) covers a single commitment.

## Usage

The Agenda shows the occurrences defined by BR-TASKS-ROUTINES-PROJECTED. Earlier feature specs spoke of routines "generating tasks"; that wording is stale and the projection model is canonical (observed: openspec/specs/tasks/spec.md, Notes 1).
