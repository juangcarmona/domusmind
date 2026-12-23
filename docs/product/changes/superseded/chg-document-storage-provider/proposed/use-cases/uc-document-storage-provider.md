---
id: UC-DOCUMENT-STORAGE-PROVIDER
type: use-case
title: Review managed document storage and the Nextcloud migration
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
---

## Goal

Decide the single operational original and access boundary before introducing Nextcloud as a storage provider.

## Trigger

The authorized actor explicitly requests the capability or starts the reviewed workflow.

## Preconditions

The relevant identity, audience, purpose, current revision and operation permissions are valid. Missing product decisions remain unresolved.

## Main Flow

1. Compare current private local storage, external references and the proposed Nextcloud adapter.
2. Keep DomusMind identity, permissions and document lifecycle; personal Drive/media do not automatically become family knowledge.
3. Qualify idempotent intake, async reads, ETag/revision fencing, outage, deletion and coherent recovery; preserve IDs and citations.

## Alternative Flows

Clarify an ambiguous target or missing fact. Distinguish unsupported, unavailable, incomplete and denied outcomes.

## Failure Conditions

Recheck current authority before disclosure or effects. Fail without inventing success when a dependency, revision or authorization changes.

## Postconditions

Return the verified outcome and relevant references. Retain bounded recovery metadata without secrets or raw family content in telemetry.
