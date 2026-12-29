# Design

<!-- pdac-scope: cited -->

## Decisions

- DailyAgenda is the initial implemented named producer, deterministic and read-only. Reuse TelegramAudienceContext and formatting; only actually supported producer choices reach the UI. Existing Herd notifications stay outside this outbox and keep their own guarantees.
- Create every job Disabled. Enablement is separate current-manager intent with exact current configuration/disclosure revisions. Material changes disable old work; revoked job IDs cannot reactivate. Scope is an explicit subset of a current Agenda grant, with the job's own selected read/schedule timezone.
- Use the first UTC instant for an ambiguous local slot and record a nonexistent local time as skipped. Quiet hours are start-inclusive/end-exclusive and may cross midnight. Never defer quiet work to morning. Due plus thirty minutes is inclusive.
- Keep unique household/job/local-date/local-time identity, independent of revision/UTC offset. Atomically claim and advance the per-job date fence under the current polling-owner fence. Skip stale intervals without replaying a backlog; re-enable considers only future authorized slots.
- Share process-local payload keys and durable production/part claims with interactive answers. A job has no synthetic requester binding. Check current authorizer/grant/audience/configuration before reads and each part/retry.
- Retry only definitely rejected retryable publication sends, at most three after initial attempts across the whole execution. Persist next-attempt time using 2/8/30-second bases plus bounded jitter and the server minimum. Reuse the same result/attribution, stop uncertainty and never rerun a producer.
- Retain only redacted metadata; erase bodies terminally/at24 hours, execution/parts at30 days and job audit/configuration at90 days after revocation. Active date/scan fences survive delivery metadata deletion. Audit identifiers do not require live revoked configuration rows.

## Migration Plan

Generate additive EF changes against the running isolated PostgreSQL fixture. Existing inbound execution uniqueness becomes the inbound-only filtered index, alongside the publication-slot key. Jobs begin disabled; deployments and real recipients are separately qualified.

<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba" -->
<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:bc757f6fdf8ffe5ba15a383e654c3740511dd4485b5640fffbf61c9d244fb1e1" -->
<!-- pdac:cite id="BR-TELEGRAM-JOB-POLICY" digest="sha256:86bf4f204f82c5a986378c3cd9bb712e85273978619ca7a2434a951e6d72f820" -->
<!-- pdac:cite id="BR-TELEGRAM-DELIVERY" digest="sha256:d3f67a63b4d1980b2edc6880da858d38a0e68fd60f64cb76554739753687d507" -->
<!-- pdac-drift ids="BR-QUIET-HOURS, BR-TELEGRAM-JOB-POLICY" summary="This design never defers a publication from quiet hours to the morning; in the model it waits until they end and is prepared then (#462)" -->
<!-- pdac-drift ids="QR-TELEGRAM-PRIVACY, FR-TELEGRAM-PUBLICATION, BR-TELEGRAM-JOB-POLICY, BR-TELEGRAM-DELIVERY" summary="This delivered change follows the earlier Telegram contract; CHG-PLATFORM-CONSOLIDATION and CHG-PLATFORM-AGENTS-AND-OPERATIONS changed it, and the drift markers in openspec/specs/telegram/spec.md list the differences" -->
