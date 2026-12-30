---
id: SB-AGENDA-OPENS-ON-TODAY
type: structured-behaviour
title: "The Agenda opens on the household and today"
status: active
illustrates:
  - UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
  - BR-AGENDA-DEFAULT-ENTRY-STATE
given:
  - "a person is signed in"
when: "they open DomusMind without a link to anything else"
then:
  - "the Agenda shows the household, in Day mode, today"
  - "an address that does not exist leads there too"
uses-terms:
  - TERM-AGENDA
  - TERM-AGENDA-SCOPE
  - TERM-AGENDA-MODE
---

## Intent

What matters today is there without a tap.

## Boundaries

None.
