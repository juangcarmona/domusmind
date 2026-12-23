---
id: FR-DOCUMENT-STORAGE-PROVIDER
type: functional-requirement
title: Review managed document storage and the Nextcloud migration
status: draft
derived-from:
- UC-DOCUMENT-STORAGE-PROVIDER
verification:
- id: CASE-1
  scenario: Compare current private local storage, external references and the proposed Nextcloud adapter.
- id: CASE-2
  scenario: Keep DomusMind identity, permissions and document lifecycle; personal Drive/media do not automatically
    become family knowledge.
- id: CASE-3
  scenario: Qualify idempotent intake, async reads, ETag/revision fencing, outage, deletion and coherent recovery;
    preserve IDs and citations.
---

## Requirement

DomusMind MUST retain document identity, current audience, revision and lifecycle independently of the physical provider. A proposed provider change MUST preserve authenticated access, exact citations and durable denial history. Managed originals MUST have one operational storage provider; external references MUST retain explicit provider-access limitations. Personal files and media MUST NOT become family knowledge merely by sharing an identity provider.

## Rationale

Decide the single operational original and access boundary before introducing Nextcloud as a storage provider.
