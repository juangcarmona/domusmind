---
id: BR-TELEGRAM-JOB-POLICY
type: business-rule
title: "Each publication needs explicit scope and local occurrence authority"
status: active
applies-to:
  - BC-CHATS
uses-terms:
  - TERM-TELEGRAM-JOB-AUTHORIZATION
  - TERM-TELEGRAM-AUTOMATED-PUBLICATION
---
## Rule

An unconfirmed job MUST stay disabled. Every job requires a household manager's explicit enablement of its producer, read scope, paired group audience, schedule, IANA timezone and quiet hours after disclosure. For deterministic Agenda in a verified group, one confirmation MAY record a job-scoped, expiring read authorization and enable the exact same configuration in one atomic decision. That authorization applies only to the scheduled publication. Interactive read grants and existing job authorizations are independent. If the confirmation fails, the new job or edited revision MUST remain ineligible and no new authority may be left behind. Replay of the same submitted intent MUST resolve to one outcome, and a stale intent MUST NOT overwrite a newer revision. No timezone may be inferred from the server or invented as a household setting. The initial suggested daily Agenda is 09:00 Europe/Madrid only when explicitly selected. Quiet hours default to 22:00 inclusive through 08:00 exclusive in the job's timezone and are configurable.

Quiet-hours occurrences MUST be skipped rather than delayed. Occurrences more than 30 minutes overdue MUST be skipped without backlog replay. A folded local schedule slot has one occurrence identity and uses the first corresponding instant; the repeated time cannot start another execution. A nonexistent local time is skipped. A durable occurrence key MUST identify household, job and scheduled local calendar occurrence, surviving retries and restarts. At most one execution per job and household is active. Changing schedule or timezone cannot replay already handled local occurrences.

Authorization and closed-audience checks MUST run before reading/production and immediately before every send or retry. Pause and revocation block queued work and retries. Changes to scope, producer, group, schedule, timezone or quiet hours require renewed explicit enablement and invalidate pending work authorized under old settings. Re-enabling does not replay skipped or stale occurrences.

A job MAY read, produce and send only its approved result. It MUST NOT create, modify or approve Plans, Tasks, Routines, List Items, ownership or other household records. It cannot borrow a human identity.

## Rationale

Local scheduling needs explicit authority and stable identity across daylight-saving changes, downtime and reconfiguration. Publication is not autonomous household execution.

## Examples

A manager explicitly selects daily Agenda at 09:00 Europe/Madrid. A restart at 09:31 skips that day's result. A job scheduled at a nonexistent spring-forward time is skipped, not moved silently.

## Exceptions

None.
