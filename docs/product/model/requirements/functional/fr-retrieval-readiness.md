---
id: FR-RETRIEVAL-READINESS
type: functional-requirement
title: "Say what search covers"
status: draft
derived-from:
  - BR-SEARCH-ONLY-WITHIN-SCOPE
verification:
  - scenario: "A source is still being indexed; the caller learns that, not that there were no matches."
  - scenario: "A publisher declares that three of ten pages are covered; search reports that declaration and does not claim the source is complete."
  - scenario: "A caller asks about a source outside its scope; it learns nothing about it, not even that it exists."
---

## Requirement

A caller MUST be able to tell pending, failed, partly covered and ready sources apart, within its own scope, and to tell a search that found nothing from one that could not run.

## Rationale

"Nothing found" is useful only when the reader knows what was searched.
