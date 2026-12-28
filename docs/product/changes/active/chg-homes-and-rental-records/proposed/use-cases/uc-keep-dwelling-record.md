---
id: UC-KEEP-DWELLING-RECORD
type: use-case
title: "Declare and maintain a dwelling"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
bounded-context: BC-HOUSEHOLD-ASSETS
governed-by: [BR-DWELLING-RELATIONSHIPS]
uses-terms: [TERM-DWELLING, TERM-DWELLING-INTEREST, TERM-DWELLING-USE-PERIOD]
---

## Goal

See the dwellings the household uses or manages in one place.

## Trigger

A member adds a dwelling or records a change in its use or ownership.

## Preconditions

The member can maintain the household's dwelling records.

## Main Flow

1. The member identifies the dwelling by name and location and records its current use.
2. The member adds people, known ownership shares, relevant responsibilities and supporting documents.
3. DomusMind shows the dwelling and its linked records independently of any integration.

## Alternative Flows

Record a relative's dwelling with use but no asserted share or obligation.

## Failure Conditions

Missing ownership or obligation details remain unspecified and are visible as such.

## Postconditions

Later use and ownership changes preserve the dated history.
