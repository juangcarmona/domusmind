# Proposal

<!-- pdac-scope: cited -->

## Why

Authorized periodic results need durable identity, single production and policy-aware delivery without a new mention. Interactive transport alone supplies no recurring occurrence, schedule consent or bounded publication retry.

## What Changes

- Add disabled-by-default DailyAgenda jobs with explicit current-manager enablement, scope, IANA schedule and quiet hours; thin authenticated configuration APIs provide the executable authorization boundary for this slice and the next settings UI.
- Persist each logical local-date/time occurrence independently of configuration version, plus active-job execution and durable scan/date fences.
- Use the existing typed group-safe Agenda projection and immutable protected result with job/producer attribution and no invented human invocation.
- Extend the same sender with at most three definitely rejected publication retries across all parts; honor retry_after, freshness and quiet hours without re-entering production.
- Close missing/interrupted/uncertain work conservatively; preserve existing Herd sends as a separate unmodified producer path.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

No product requirement changes. Implements the existing [Telegram specification](../../specs/telegram/spec.md). Usable settings and publication preferences remain #399; operator activation and real acceptance remain #400/#401.

## Impact

Chats technical control records, explicit contracts/controllers, timing/authorization policy, existing production/delivery and additive EF migration. No new Herd API, cross-repository scheduler, expanded MCP scope or domain write is introduced.

<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:8de73508423e3872f1d1d09e585e5057b1e90ce9acf1a53fd953d4c7837150a4" -->
<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:83a142e9ff14fe5a7cae1a0370b40d2a5b39b92a8905923c056417bfde274e3f" -->
<!-- pdac:cite id="BR-TELEGRAM-JOB-POLICY" digest="sha256:77b013aa62f8f062392bc68a111576960137fc129c89471136dc349c389554cf" -->
<!-- pdac:cite id="BR-TELEGRAM-DELIVERY" digest="sha256:0daf37ca1fa32a9ea7badb69a37cff8eecd545f8b44ca2905cab338f583330ee" -->
