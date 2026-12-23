---
id: FR-HOUSEHOLD-KNOWLEDGE
type: functional-requirement
title: "Answer from everything the family may know about a subject"
status: draft
derived-from:
  - UC-ASK-WHAT-THE-FAMILY-KNOWS
  - BR-HOUSEHOLD-CONNECTIONS
verification:
  - scenario: "Everything about the boiler returns its invoice, guarantee, last service and the plumber with a telephone number, each with its source."
  - scenario: "Everything pending for Juanito returns appointments, activities and papers to sign, limited to what the person asking may read."
  - scenario: "A member asks which company insures the car; the answer names it and cites the page."
  - scenario: "A member asks when the tyres were changed; the answer gives the date and its source, or says that it is not known."
  - scenario: "An invoice names an unknown plumber; no contact exists until a member says yes."
  - scenario: "A contact comes from a paper that only the parents can open; their children do not learn that it exists."
  - scenario: "A wrong connection is corrected; reading the same paper again does not restore it."
uses-terms:
  - TERM-HOUSEHOLD-CONTACT
  - TERM-REMEMBERED-FACT
---

## Requirement

A member MUST be able to ask for everything about a thing, a person, a household contact or a past event, and get one answer with its sources. The product MUST keep household contacts and connect them to papers, things and dates. How connections are stored is not decided here.

## Rationale

The answer is usually spread over several places, and the person asking does not know which.
