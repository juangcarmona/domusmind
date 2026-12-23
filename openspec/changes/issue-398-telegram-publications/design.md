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

<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:d7255dbf9bc7be54e4a30cebb935eb7c0b8176afefb905d00d9dc55c7e20e944" -->
<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:d89273880eade987c12a5f2c08bde042de09c5c1b6a08ab9bf89f199a79af353" -->
<!-- pdac:cite id="BR-TELEGRAM-JOB-POLICY" digest="sha256:e93ca4a2fdc45adbbad57771c377e908c340bf39d13437b645f0d13c31f8a4be" -->
<!-- pdac:cite id="BR-TELEGRAM-DELIVERY" digest="sha256:cb8badd2dc86a2bd46c3ae3b7a51bf861f7cac7264fce8824f9edf5fa1934c9d" -->
<!-- pdac-drift ids="QR-TELEGRAM-PRIVACY, FR-TELEGRAM-PUBLICATION, BR-TELEGRAM-JOB-POLICY, BR-TELEGRAM-DELIVERY" summary="This delivered change follows the earlier Telegram contract; CHG-PLATFORM-CONSOLIDATION changed it, and the drift markers in openspec/specs/telegram/spec.md list the differences" -->
