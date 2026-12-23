---
id: FR-PLATFORM-FILE-ACCESS
type: functional-requirement
title: Define platform file access and qualify the Nextcloud storage boundary
status: draft
derived-from:
- UC-USE-FAMILY-PLATFORM
- CON-PRODUCT-CURRENT-SCOPE
verification:
- id: CASE-1
  scenario: Define identities, roots/mounts, permitted operations, audience, provider revision, change detection
    and deletion semantics; personal files/media do not automatically become family knowledge.
- id: CASE-2
  scenario: Compare current local storage, external references and Nextcloud; preserve async authorized reads, current
    citations and metadata identity.
- id: CASE-3
  scenario: Duplicate intake, substitution, provider outage, revocation and partial transfer are durably reconciled;
    no hidden cross-person deduplication.
- id: CASE-4
  scenario: Qualify quotas, upload validation/quarantine policy, coherent off-host backup and older restore without
    reviving deleted data before moving real originals.
---

## Requirement

File access MUST define identities, authorized roots/mounts, operations, audience, change detection and deletion semantics. Provider selection MUST preserve document identity, permissions and lifecycle, with one operational original and explicit external-reference limits. Personal Drive/media MUST NOT automatically enter family knowledge. Migration and backup MUST preserve integrity, current restrictions and recoverability.

## Rationale

Support file access as a governed capability and select one operational original while retaining DomusMind document identity, permissions and lifecycle. Tracking: [#248](https://github.com/juangcarmona/domusmind/issues/248)
