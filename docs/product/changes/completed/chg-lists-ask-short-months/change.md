---
id: CHG-LISTS-ASK-SHORT-MONTHS
type: product-change
title: Ask what a repeated list item does in the short months
status: applied
base-revision: 'ddd5a556'
operations:
  add:
    - SB-LISTS-REPEAT-ASKS-SHORT-MONTH
    - SB-LISTS-REPEAT-SKIPS-SHORT-MONTH
  modify:
    - SB-LISTS-REPEAT-SHORT-MONTH
    - BR-LISTS-REPEAT-DAYS
    - FR-LISTS-SET-ITEM-TIMING
  remove: []
unaffected:
  - id: UC-LISTS-SCHEDULE-ITEM
    cause: BR-LISTS-REPEAT-DAYS
    relationship: governed-by
    digest: sha256:5b2e3601d86578a482750ded8406f3b40f0df108251b785d75972f89a27028a9
    cause-digest: sha256:1902350a048d96049e57290a06a0e14dcfd9cc6aa48b68991e1f4f35ba667f97
    reason: "Its repeat falls on a day that every month has, or it does not speak of the days of a repeat."
  - id: SB-LISTS-REPEAT-MONTHLY
    cause: BR-LISTS-REPEAT-DAYS
    relationship: illustrates
    digest: sha256:3733edfafffcc892426737001c50aef6cc7c44dd0f254090ac5746c56ce4167c
    cause-digest: sha256:1902350a048d96049e57290a06a0e14dcfd9cc6aa48b68991e1f4f35ba667f97
    reason: "Its repeat falls on a day that every month has, or it does not speak of the days of a repeat."
  - id: SB-LISTS-REPEAT-WITHOUT-DUE-DATE
    cause: BR-LISTS-REPEAT-DAYS
    relationship: illustrates
    digest: sha256:0cb7e511da8c6c084fe985abbd35111e0cb18efd67a5de3b411a658755552330
    cause-digest: sha256:1902350a048d96049e57290a06a0e14dcfd9cc6aa48b68991e1f4f35ba667f97
    reason: "Its repeat falls on a day that every month has, or it does not speak of the days of a repeat."
  - id: SB-LISTS-REPEAT-YEARLY
    cause: BR-LISTS-REPEAT-DAYS
    relationship: illustrates
    digest: sha256:9efea4ead9beed325ce06c9c58ddcf3d3d38fa8f14b13b694a2688ca99d8e2dc
    cause-digest: sha256:1902350a048d96049e57290a06a0e14dcfd9cc6aa48b68991e1f4f35ba667f97
    reason: "Its repeat falls on a day that every month has, or it does not speak of the days of a repeat."
---

## Problem

A list item that repeats on day 31 moves by itself to the last day of a shorter month. A routine asks the person. The two behave differently, and an item can appear on a day that nobody chose.

## Intended Product Outcome

The product asks the person, for list items as for routines.

## Rationale

The owner approved it on 29 December 2026. It replaces the part of CHG-LISTS-REPEAT-DAYS on the short months.

## Affected Product Areas

Lists and Agenda.

## Open Questions

None.

## Product Acceptance

- A test can cite an example for the question and for each answer.

## Out of Scope

- The obligations of Household Assets, which keep their own rule (BR-ASSET-RECURRENCE-DUE-STATE).
- Tests and code.
