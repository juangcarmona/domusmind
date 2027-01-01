---
id: FR-LISTS-BROWSE-LISTS
type: functional-requirement
title: "Show the household's active lists with unchecked counts"
status: active
derived-from:
  - BR-LISTS-PRIVATE-LIST
  - UC-LISTS-BROWSE-LISTS
verification:
  - scenario-ref: "SB-LISTS-BROWSE-ACTIVE"
  - scenario-ref: "SB-LISTS-BROWSE-EXCLUDES-ARCHIVED"
  - scenario-ref: "SB-LISTS-BROWSE-ARCHIVED"
  - scenario-ref: "SB-LISTS-ARCHIVED-OPEN"
uses-terms:
  - TERM-LIST
  - TERM-ARCHIVED-LIST
provenance:
  source: "openspec/specs/lists/spec.md (Requirement: List Retrieval)"
  confidence: "high"
  recovered-from: "documentation"
---

## Requirement

The product MUST show a summary of every active list of the household that the person may read under BR-LISTS-PRIVATE-LIST including its name and number of unchecked items. Archived lists MUST be excluded by default. The product MUST show the archived lists of the household that the person may read when a person asks for them, and MUST say that a list is archived when a person opens it.

## Rationale

People need to see which lists have remaining work before opening any.
