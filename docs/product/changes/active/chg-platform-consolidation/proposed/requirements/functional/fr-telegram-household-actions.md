---
id: FR-TELEGRAM-HOUSEHOLD-ACTIONS
type: functional-requirement
title: "Complete supported household changes in the family group"
status: draft
derived-from:
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - BR-FAMILY-ACTION-CONFIRMATION
  - BR-INTERPRETATION-HAS-NO-AUTHORITY
verification:
  - scenario-ref: SB-FAMILY-ACTION-BATCH-CONFIRMED
  - scenario-ref: SB-FAMILY-ACTION-OTHER-MEMBER
  - scenario-ref: SB-FAMILY-ACTION-EXPIRED
  - scenario-ref: SB-FAMILY-ACTION-REPEATED
  - scenario-ref: SB-FAMILY-ACTION-OVERLAP
  - scenario: "A member alternates between the Christmas and weekly lists; each request changes the list they named or last used."
  - scenario: "A member asks about the Agenda between two shopping requests; the second one still uses the same list."
  - scenario: "A household manager with read and publication consent but no action policy asks for a change; the product asks for the policy before applying anything."
  - scenario: "A member who is not a manager asks before any policy exists; nothing changes and the product explains that a manager must allow it."
  - scenario: "A request for a private list neither changes it nor reveals that it exists."
uses-terms:
  - TERM-FAMILY-ACTION-OFFER
  - TERM-FAMILY-ACTION-POLICY
  - TERM-CURRENT-LIST
---

## Requirement

A linked member MUST be able to create a named shared shopping list, add one or more products with the quantities they state, mark products bought and create a timed Plan for themselves, entirely in the verified family group. Clarification, confirmation and result MUST stay in that conversation. The result MUST link to the changed list or Agenda day.

The product MUST follow BR-FAMILY-ACTION-CONFIRMATION for every change. Marking a product bought MUST leave it bought, even if someone already marked it; it never switches it back. The product MUST say when a request is not supported and MUST NOT approximate it with another change.

## Rationale

A second screen for a one-line change costs more effort than remembering it.
