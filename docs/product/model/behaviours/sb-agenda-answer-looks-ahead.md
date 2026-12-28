---
id: SB-AGENDA-ANSWER-LOOKS-AHEAD
type: structured-behaviour
title: "The answer about today adds what matters next"
status: draft
illustrates:
  - BR-AGENDA-ANSWER
given:
  - Today has three entries that the whole family group may see
  - Tomorrow at 08:00 there is a school trip, and the day after there is an ordinary weekly task
when: A member asks the bot in the family group what is on today
then:
  - The answer contains the three entries of today with their time and who takes part
  - It may mention the trip as something for tomorrow, apart from today's entries
  - Nothing that is not in the household's records appears
  - No household record changes
uses-terms:
  - TERM-AGENDA
---

## Intent

The question is answered in full, and the agent helps with what comes next.

## Boundaries

Whether the look ahead is worth giving is the agent's judgement. Leaving it out is not a failure. Leaving out an entry of today is.
