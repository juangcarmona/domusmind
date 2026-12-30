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

<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba" -->
<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:bc757f6fdf8ffe5ba15a383e654c3740511dd4485b5640fffbf61c9d244fb1e1" -->
<!-- pdac:cite id="BR-TELEGRAM-JOB-POLICY" digest="sha256:690014c78686b72d837eb4bdb6f8d971ce44e0f4af64bc2e367d8a715b6ac6c3" -->
<!-- pdac:cite id="BR-TELEGRAM-DELIVERY" digest="sha256:d3f67a63b4d1980b2edc6880da858d38a0e68fd60f64cb76554739753687d507" -->
<!-- pdac-drift ids="QR-TELEGRAM-PRIVACY, FR-TELEGRAM-PUBLICATION, BR-TELEGRAM-JOB-POLICY, BR-TELEGRAM-DELIVERY" summary="This delivered change follows the earlier Telegram contract; CHG-PLATFORM-CONSOLIDATION and CHG-PLATFORM-AGENTS-AND-OPERATIONS changed it, and the drift markers in openspec/specs/telegram/spec.md list the differences" -->
