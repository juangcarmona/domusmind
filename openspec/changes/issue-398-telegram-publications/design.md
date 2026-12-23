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

<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:8de73508423e3872f1d1d09e585e5057b1e90ce9acf1a53fd953d4c7837150a4" -->
<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:83a142e9ff14fe5a7cae1a0370b40d2a5b39b92a8905923c056417bfde274e3f" -->
<!-- pdac:cite id="BR-TELEGRAM-JOB-POLICY" digest="sha256:35acd47ae7e4a3596641b7cf921f64d08b8dad928296ac3c54ce451bfe5f26f1" -->
<!-- pdac:cite id="BR-TELEGRAM-DELIVERY" digest="sha256:0daf37ca1fa32a9ea7badb69a37cff8eecd545f8b44ca2905cab338f583330ee" -->
