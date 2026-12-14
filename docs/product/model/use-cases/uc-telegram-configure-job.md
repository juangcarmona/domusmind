---
id: UC-TELEGRAM-CONFIGURE-JOB
type: use-case
title: "Enable or stop a scoped family publication"
status: active
primary-actor: ACT-HOUSEHOLD-MANAGER
bounded-context: BC-CHATS
governed-by:
  - BR-TELEGRAM-CLOSED-AUDIENCE
  - BR-TELEGRAM-JOB-POLICY
uses-terms:
  - TERM-TELEGRAM-JOB-AUTHORIZATION
  - TERM-TELEGRAM-AUTOMATED-PUBLICATION
---
## Goal

Choose exactly which read-only result is published, for whom and when, and retain control to stop it.

## Trigger

A manager creates or changes a job through authenticated household access.

## Preconditions

The manager has current household authority and a valid paired group. The intended producer and read/disclosure scope are explicitly authorized, rather than borrowed from a human or unrelated integration grant.

## Main Flow

1. The manager chooses a named producer and scope; the initial option is a household Agenda read/summary.
2. The manager selects the paired group audience, schedule and IANA timezone, with default configurable quiet hours of 22:00–08:00 in that timezone.
3. DomusMind shows the local schedule, DST/late-skip rules, producer and external data disclosures. Daily 09:00 Europe/Madrid is only a suggested option requiring explicit selection.
4. The manager explicitly enables that exact configuration.
5. DomusMind records authorization metadata and shows the enabled state and next eligible occurrence.

## Alternative Flows

Pause blocks queued work and retries; resume requires current valid authority and no catch-up replay. Revoke stops the grant. Scope, producer, destination, schedule, timezone or quiet-hours changes require explicit enablement again and invalidate pending old-configuration work.

## Failure Conditions

Missing timezone, scope, producer, disclosure or verifiable audience prevents enablement. Pairing alone never creates a running job.

## Postconditions

Only the chosen read/produce/send authority exists. No household record mutation is authorized, and the manager can inspect, pause or revoke the job.
