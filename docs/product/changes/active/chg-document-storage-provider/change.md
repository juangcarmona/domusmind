---
id: CHG-DOCUMENT-STORAGE-PROVIDER
type: product-change
title: Review managed document storage and the Nextcloud migration
status: draft
base-revision: 8be6fe2179b632d83319d50cb1af649efc93f972
operations:
  add:
  - UC-DOCUMENT-STORAGE-PROVIDER
  - FR-DOCUMENT-STORAGE-PROVIDER
  modify: []
  remove: []
---

## Problem

Decide the single operational original and access boundary before introducing Nextcloud as a storage provider. The current release does not establish this complete outcome.

## Intended Product Outcome

Decide the single operational original and access boundary before introducing Nextcloud as a storage provider.

## Rationale

Deliver a complete, verifiable user journey while keeping ownership and current authority explicit.

## Affected Product Areas

See the proposed use case and requirement. Tracking: <https://github.com/juangcarmona/domusmind/issues/248>.

## Open Questions

- Approve provider/access/migration boundaries, quotas, backup capacity and the temporary transfer-copy window before moving real originals.

## Product Acceptance

- Compare current private local storage, external references and the proposed Nextcloud adapter.
- Keep DomusMind identity, permissions and document lifecycle; personal Drive/media do not automatically become family knowledge.
- Qualify idempotent intake, async reads, ETag/revision fencing, outage, deletion and coherent recovery; preserve IDs and citations.

## Out of Scope

Implicit product apply, runtime activation, expanded grants and unrelated module rewrites. This change records proposed behavior; tests of earlier slices do not qualify the new scope.
