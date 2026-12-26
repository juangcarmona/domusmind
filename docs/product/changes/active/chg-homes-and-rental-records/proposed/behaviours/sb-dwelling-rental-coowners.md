---
id: SB-DWELLING-RENTAL-COOWNERS
type: structured-behaviour
title: "Show co-owners and supporting records independently of device access"
status: draft
illustrates: [UC-PREPARE-DWELLING-RECORDS]
given:
  - "A rental dwelling has no Home Assistant connection"
  - "Two owners have recorded equal shares"
  - "Rent is assumed recorded for the reporting period"
  - "A reviewed invoice is attached to the dwelling"
when: "A member opens the annual rental record"
then:
  - "The record shows whole-dwelling figures and both shares"
  - "It identifies the assumed rental receipts"
  - "The invoice is accessible from the corresponding expense"
---

## Intent

Show co-owners and supporting records independently of device access.

## Boundaries

A share view does not certify the amounts to file.
