---
id: SB-RECIPE-KEEPS-WORK-IN-USE
type: structured-behaviour
title: "A recipe keeps what is in use or uncertain"
status: active
illustrates:
  - UC-MAINTAIN-MACHINE-WITH-RECIPE
  - BR-MAINTENANCE-RECIPES
given:
  - "an approved clean-up runs"
  - "a finished work folder is open in a process"
  - "the product cannot tell whether another one was saved elsewhere"
when: "The recipe reaches both folders"
then:
  - "both stay"
  - "the record gives the reason for each"
uses-terms:
  - TERM-MAINTENANCE-RECIPE
---

## Intent

Losing work costs more than keeping a folder.

## Boundaries

None.
