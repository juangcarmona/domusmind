---
id: BR-SEARCH-ONLY-WITHIN-SCOPE
type: business-rule
title: "Search considers only what the reader may use now"
status: draft
applies-to:
  - BC-KNOWLEDGE
---

## Rule

- The permitted sources and their exact versions MUST be fixed before matching and ranking. Anything else MUST NOT influence results, order, counts or excerpts.
- A request without a scope is refused. An empty scope returns nothing.
- When meaning-based search cannot run, the product MUST say so. It MUST NOT return text matches or an empty result in its place.
- A result MUST name the source, version and place of each passage.

## Rationale

A hidden document can leak through a count or a changed order as well as through its text.

## Examples

- A document is replaced after a search starts. The old version is not returned, and the new one appears only when the caller names it.

## Exceptions

None for household content.
