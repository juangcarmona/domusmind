---
id: BR-TASKS-ROUTINE-HISTORY
type: business-rule
title: "The past days of a routine do not change"
status: active
applies-to:
  - BC-TASKS
uses-terms:
  - TERM-ROUTINE
  - TERM-ROUTINE-OCCURRENCE
  - TERM-AGENDA
---

## Rule

A routine MUST NOT appear on a day before it was created, or on a day on which it was paused. A change of a routine, a pause and a resume MUST count from the day on which a person makes them. The days before keep the routine as it was.

The day is the current day in the time zone of the household.

A deleted routine no longer appears on any day, past or future (SB-TASKS-DELETE-ROUTINE).

## Rationale

The Agenda of a past day shows what the household had to do then. The owner decided it on 29 December 2026, because the model said both that the history of a routine does not change and that its occurrences always follow its current definition.

## Examples

- "Feed the cat", daily, is created on Wednesday. It appears from Wednesday on, and not on Tuesday.
- On Friday its name changes to "Feed the cats". Wednesday and Thursday still show "Feed the cat".
- It is paused on Monday and resumed on Thursday. It does not appear from Monday to Wednesday, and it appears before and after.

## Exceptions

For a routine that existed before this rule, the changes and pauses of that time are not known. Its current definition counts from the day on which it was created.
