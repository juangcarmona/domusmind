---
id: FR-TELEGRAM-PUBLICATION
type: functional-requirement
title: "Publish only explicitly enabled and timely family results"
status: active
derived-from:
  - UC-TELEGRAM-CONFIGURE-JOB
  - UC-TELEGRAM-PUBLISH
  - BR-TELEGRAM-JOB-POLICY
  - BR-TELEGRAM-DELIVERY
verification:
  - scenario-ref: SB-TELEGRAM-DAILY-AGENDA
  - scenario-ref: SB-TELEGRAM-UNCERTAIN-DELIVERY
  - scenario: A job without an explicitly selected IANA timezone stays disabled even when the server has a local timezone.
  - scenario: An occurrence at 22:00 with default quiet hours waits until 08:00 and runs once then with current information, while an occurrence at 08:00 is eligible at its own time, subject to all other checks.
  - scenario: One occurrence of a job waits for quiet hours to end and another of the same job is due by then; only the newer one runs.
  - scenario: Telegram definitely rejects a 21:50 publication until quiet hours start at 22:00; it is prepared again and sent once at 08:00. If a send was uncertain, it is not sent again.
  - scenario: A due time more than 30 minutes in the past is skipped after restart, with no backlog flood.
  - scenario: The manager retries at 11:00 a 09:00 occurrence that did not run; it runs once after every current check, and pressing Retry again does not run it a second time.
  - scenario: The day after a 09:00 occurrence did not run, it can no longer be retried.
  - scenario: A folded local schedule time uses its first instant and one durable occurrence key; the second instant does not run the producer again.
  - scenario: A nonexistent spring-forward local time is skipped rather than shifted silently.
  - scenario: Concurrent triggers for the same household/job permit only one active execution.
  - scenario: A definite retryable transport rejection retries the same produced result at most three times within 30 minutes of due time, or of the manager's request when the occurrence is a retry, without repeating inference or any domain action.
  - scenario: Revocation between production and send prevents disclosure and all further retries.
  - scenario: Changing producer, scope, destination or timing invalidates queued old-configuration work and requires explicit enablement again.
  - scenario: The manager can inspect skipped, failed and uncertain outcomes with redacted reasons without retained message bodies.
uses-terms:
  - TERM-TELEGRAM-JOB-AUTHORIZATION
  - TERM-TELEGRAM-AUTOMATED-PUBLICATION
  - TERM-TELEGRAM-DELIVERY-OUTCOME
---
## Requirement

The product MUST expose per-job producer, scope, audience, schedule and IANA timezone, and the household's quiet hours, with explicit manager enable, pause and revoke controls. Daily Agenda at 09:00 Europe/Madrid MUST remain a suggestion selected explicitly, never an inferred household or server-local default. The job MUST follow quiet-hours, 30-minute freshness, DST and durable occurrence rules, limit active execution to one per household/job and recheck current authority before production and each send.

Publication MUST only read, produce and send the authorized result. It MUST NOT mutate household records or impersonate a person. Delivery retries MUST reuse that result, remain within policy and stop on ambiguous post-send failure as uncertain without automatic resend. Status MUST distinguish production from transport acceptance and never claim exactly-once delivery or human reading.

## Rationale

A recurring publication is useful only when its authority, timing and outcome remain understandable and controllable.
