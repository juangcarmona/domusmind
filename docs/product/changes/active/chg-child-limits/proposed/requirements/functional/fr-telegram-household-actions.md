---
id: FR-TELEGRAM-HOUSEHOLD-ACTIONS
type: functional-requirement
title: "Complete supported household changes in the family group"
status: draft
derived-from:
  - BR-CHILD-LIMITS
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - BR-FAMILY-ACTION-CONFIRMATION
  - BR-INTERPRETATION-HAS-NO-AUTHORITY
verification:
  - scenario: A child asks to remove milk that a sibling added. The milk stays on the list.
  - scenario-ref: SB-FAMILY-SHOPPING-IMMEDIATE
  - scenario-ref: SB-FAMILY-SHOPPING-UNDO
  - scenario-ref: SB-FAMILY-SHOPPING-UNDO-CHANGED
  - scenario-ref: SB-FAMILY-ACTION-OTHER-MEMBER
  - scenario-ref: SB-FAMILY-ACTION-EXPIRED
  - scenario-ref: SB-FAMILY-ACTION-REPEATED
  - scenario-ref: SB-FAMILY-ACTION-OVERLAP
  - scenario-ref: SB-PLAN-FOR-SOMEONE-ELSE
  - scenario-ref: SB-CHILD-CANNOT-CANCEL-PARENTS-PLAN
  - scenario: An adult asks to cancel tomorrow's dentist appointment; the bot shows it and asks whether they are sure, and one tap on Yes cancels it.
  - scenario: An adult moves a Plan to another day; its participants and reminders stay, and the others who take part are told.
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

A linked member MUST be able to create a named shared shopping list, add one or more products with the quantities they state, remove products, mark or unmark them as bought, and create, change or cancel Plans and their reminders, entirely in any of the household's Telegram conversations. Shopping follows BR-CHILD-LIMITS. For Plans and their reminders, an adult may act for any member and a child only for themselves (BR-CALENDAR-WHO-PLANS-FOR-WHOM). A child with a linked account MUST be able to ask for the same changes they can make in the web app, and no others. Clarification, confirmation, Undo and result MUST stay in that conversation. The result MUST link to the changed list or Agenda day.

The product MUST follow BR-FAMILY-ACTION-CONFIRMATION for every change: shopping changes at once with Undo, and anything about a Plan after one confirmation with one button. Marking a product bought MUST leave it bought, even if someone already marked it; it never switches it back. The product MUST say when a request is not supported and MUST NOT approximate it with another change.

## Rationale

A second screen for a one-line change costs more effort than remembering it.
