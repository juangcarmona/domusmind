---
id: QR-KNOWLEDGE-RELEVANCE
type: quality-requirement
title: "Search finds the passage people need"
status: draft
quality-attribute: effectiveness
applies-to:
  - BC-KNOWLEDGE
verification:
  - scenario: "An owner-reviewed set of Spanish and English questions is run in both search modes; the share with the right passage in the first five results is recorded for each language and kind of question."
  - scenario: "The same run records passages the reader was not allowed to use."
---

## Requirement

Search MUST be evaluated on questions the household really asks, in its own language. No result may include a passage outside the reader's scope.

## Measurement

Right passage in the first five results, reported separately for identifiers and paraphrases, and the number of passages outside scope, which must be zero.

The owner approved trial thresholds for YAKER on 18 December 2026, on English technical text: 9 of 10 for identifiers with text search and 8 of 10 for paraphrases with meaning-based search. On 20 and 21 December, text search found between 0 and 10 of 10 identifiers depending on passage size, and meaning-based search never found more than 5 of 10 paraphrases with the current model and no reranking. **The second threshold is not met, the owner has not reviewed the labels, and nothing has been measured in Spanish.**
