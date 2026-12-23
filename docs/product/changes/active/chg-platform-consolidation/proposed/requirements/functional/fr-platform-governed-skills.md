---
id: FR-PLATFORM-GOVERNED-SKILLS
type: functional-requirement
title: Govern evolving agent instructions and skills
status: draft
derived-from:
- UC-CONTINUE-PLATFORM-AGENT-WORK
- CON-PRODUCT-CURRENT-SCOPE
verification:
- id: CASE-1
  scenario: Stored instructions/memory never become executable authority or grant new tools merely by being retrieved.
- id: CASE-2
  scenario: A proposed revision retains provenance, schema validation, history and an evaluation result against
    named scenarios.
- id: CASE-3
  scenario: An authorized activation binds an exact reviewed revision and current policy; failed/stale/untrusted
    proposals remain inactive.
- id: CASE-4
  scenario: A tested rollback restores the previous instruction/skill version while retaining audit and current
    grants.
---

## Requirement

JSON/YAML instructions and evolving skills MUST have schema validation, version history, provenance, named evaluations, explicit activation authority and rollback. Agents MAY propose improvements within policy; retrieved or stored content MUST NOT silently become executable authority or grant more capabilities.

## Rationale

Let agents propose improvements to JSON/YAML instructions and skills under explicit evaluation, versioning, activation and rollback policy. Tracking: [#449](https://github.com/juangcarmona/domusmind/issues/449)
