---
id: UC-TELEGRAM-PUBLISH
type: use-case
title: "Publish an eligible scheduled family result"
status: active
primary-actor: ACT-TELEGRAM-PUBLICATION-SCHEDULER
supporting-actors:
  - ACT-TELEGRAM-BOT
bounded-context: BC-CHATS
governed-by:
  - BR-TELEGRAM-CLOSED-AUDIENCE
  - BR-TELEGRAM-JOB-POLICY
  - BR-TELEGRAM-DELIVERY
uses-terms:
  - TERM-TELEGRAM-JOB-AUTHORIZATION
  - TERM-TELEGRAM-AUTOMATED-PUBLICATION
  - TERM-TELEGRAM-DELIVERY-OUTCOME
  - TERM-TELEGRAM-ATTRIBUTION
---
## Goal

Deliver the explicitly enabled read-only result for one eligible local occurrence.

## Trigger

An enabled job's configured local occurrence becomes due, or the manager responsible asks to retry one that did not run.

## Preconditions

The job is enabled, current authority and audience can be established, it is outside quiet hours, and the occurrence has not already run, unless quiet hours stopped it before any part was sent. A scheduled occurrence is not more than 30 minutes overdue, counted from the end of quiet hours if it waited for them. An older one that did not run needs the manager's request to retry it.

## Main Flow

1. Establish the occurrence identity and exclude concurrent execution for the same household/job.
2. Check current job, integration and audience authorization before reading.
3. Read only the approved group-shareable scope and produce the named result once. The initial daily Agenda summarizes the current household day in the job timezone.
4. Recheck authority, destination, freshness and quiet hours before sending.
5. Send the same attributed result through the paired bot and record its honest delivery outcome.
6. Erase transient content when work completes and retain only permitted redacted metadata.

## Alternative Flows

An occurrence that falls in quiet hours waits and starts when they end. One that quiet hours stop before any part is sent also waits, and its result is prepared again. A nonexistent local time, stale work or previous handling skips the occurrence. When it could not run in time, the manager responsible is told and can retry it once until the end of that day; the main flow then starts again with every check (BR-TELEGRAM-JOB-POLICY). A folded local slot uses the first instant and one shared identity. A definitely retryable transport rejection may retry the already-produced result within policy.

## Failure Conditions

Revocation, invalid membership or uncertain audience prevents reads and sends; if discovered after production it prevents disclosure and clears transient content. Uncertain send acknowledgement closes as uncertain without automatic resend. Producer failure does not authorize a wider scope or a fabricated result.

## Postconditions

The manager can distinguish confirmed, skipped, failed and uncertain delivery. No inference or household action is repeated by a notification retry, and no household record was modified.
