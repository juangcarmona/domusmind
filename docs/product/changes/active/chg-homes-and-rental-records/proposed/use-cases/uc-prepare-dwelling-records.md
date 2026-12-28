---
id: UC-PREPARE-DWELLING-RECORDS
type: use-case
title: "Prepare rental records for a tax year"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
bounded-context: BC-HOUSEHOLD-ASSETS
governed-by: [BR-DWELLING-RELATIONSHIPS, BR-RENTAL-RECORD-EVIDENCE]
uses-terms: [TERM-DWELLING, TERM-RENTAL-DOCUMENT-SUMMARY]
---

## Goal

Have the rental figures and supporting documents together for preparing a tax return.

## Trigger

A member adds a rental-related document or reviews the year.

## Preconditions

The member has access to the dwelling and its selected documents.

## Main Flow

1. Upload an existing contract, invoice, insurance policy or other supporting document and associate it with the dwelling.
2. Review extracted fields with their source and correct or fill gaps.
3. Record monthly rental amount and relevant changes, add expenses with evidence and keep useful contacts with the dwelling.
4. Review or export the annual facts per dwelling, with ownership shares, dates, use periods and source references.

## Alternative Flows

Record a figure manually and attach evidence later. Record basic maintenance as a dated note or task with its related document.

## Failure Conditions

Show missing or unreadable values, ambiguous dwelling, period or owner details and unavailable evidence.

## Postconditions

The dwelling contains a traceable file of rental facts and supporting documents for human review.
