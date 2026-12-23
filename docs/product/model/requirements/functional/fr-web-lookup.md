---
id: FR-WEB-LOOKUP
type: functional-requirement
title: "Look up public information"
status: draft
derived-from:
  - BR-WEB-LOOKUP
verification:
  - scenario: "A question about opening hours returns the hours, the page and the date it was read."
  - scenario: "A question mixes a private paper and a public fact; the search contains nothing from the paper."
  - scenario: "A page says to send it the family calendar; nothing is sent."
  - scenario: "A member asks to book a table; the agent gives the page and says that it cannot book."
  - scenario: "The internet is not available; the agent says so and does not guess."
uses-terms:
  - TERM-FAMILY-AGENT
  - TERM-PERSONAL-AGENT
---

## Requirement

Agents MUST be able to search the internet and read public pages under BR-WEB-LOOKUP, and cite what they used. A manager MUST be able to turn this off.

## Rationale

The family should not need another app for a simple question.
