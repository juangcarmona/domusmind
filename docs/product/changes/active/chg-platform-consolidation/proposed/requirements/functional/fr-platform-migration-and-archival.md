---
id: FR-PLATFORM-MIGRATION-AND-ARCHIVAL
type: functional-requirement
title: Verify migration cutover, rollback and retirement of source repositories
status: draft
derived-from:
- UC-OPERATE-INTEGRATED-PLATFORM
- CON-PRODUCT-CURRENT-SCOPE
verification:
- id: CASE-1
  scenario: Map every original issue/PR/contract/release to its canonical destination and retain useful history,
    attribution and notices.
- id: CASE-2
  scenario: Cut over artifacts and data under a reviewed sequence with current identity, permission, retirement
    history and compatibility checks.
- id: CASE-3
  scenario: Demonstrate rollback without data/authority resurrection and preserve externally visible behavior across
    staggered upgrades.
- id: CASE-4
  scenario: Update infra/development references and archive old repos with a new-home pointer only after verified
    migration; unfinished future capabilities remain tracked rather than falsely completed.
---

## Requirement

Migration MUST preserve useful source history, attribution, current contracts, active work, data ownership, permission/retirement history and tested recovery. Cutover/rollback and independent artifact compatibility MUST be verified before old Herd/YAKER product repositories are archived with a new-home pointer. Unfinished capabilities MUST remain tracked; source import does not claim live-data migration or authority to archive.

## Rationale

Retire separate Herd/YAKER product maintenance only after a verified source, contract, data and deployment migration. Tracking: [#455](https://github.com/juangcarmona/domusmind/issues/455)
