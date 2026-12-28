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

The manager has current household authority and a verified paired group. Source access is limited to the Agenda that the whole group may see.

## Main Flow

1. If the household has no official time zone, the manager explicitly confirms an IANA zone in the same Telegram card. The card may suggest the zone of the single enabled legacy Agenda delivery. DomusMind saves the Family setting and reloads the card before any separate confirmation of read access or publication.
2. In Telegram Settings, the manager reviews the verified group and explicitly grants its access to shared Agenda, shared lists and shopping, and the names and categories of current Household Assets, including eligible future records.
3. Bound members may ask for the shared Agenda, shopping, lists and the asset overview using a real mention. The manager can independently choose a local publication time and confirm the zone and schedule.
4. DomusMind shows the candidate next occurrence and the applicable quiet-hours rules. The manager explicitly activates the schedule.
5. DomusMind records the committed schedule and shows its next eligible occurrence. Repeating the same save after a lost response returns the existing outcome.

The direct household day reply and the shared daily summary use the same Agenda scope. Active routines appear on matching civil dates. A routine for specific members appears once with the display names of its current targets in the household. Omit it if none remain. Show the household meal plan for that day as in the web Agenda, regardless of whom it affects. Keep selected-resource grants and specialist context within their existing scope. Personal external calendars and Documents stay outside this Agenda read.

## Alternative Flows

Pausing or editing the schedule preserves read access. Revoking household read consent stops both paths in this configuration. When verifiable audience or consent is lost, keep the saved schedule visible and recover the missing authority before reactivation. Existing grants and jobs keep their authority and scope until the manager explicitly changes them.

## Failure Conditions

Unknown audience or stale consent prevents disclosure. An invalid or conflicting save leaves no partially enabled configuration. A failed activation after time zone setup leaves the confirmed zone visible and does not enable access or publication. A pending result from a superseded revision cannot be sent.

## Postconditions

One consent covers current and future records in the approved household scope. Only one explicitly enabled schedule per configured job can produce an authorized occurrence.
