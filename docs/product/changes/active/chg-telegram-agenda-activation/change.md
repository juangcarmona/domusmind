---
id: CHG-TELEGRAM-AGENDA-ACTIVATION
type: product-change
title: Connect the shared household Agenda to the verified Telegram group
status: draft
base-revision: 'a3a7b3004c65b05cb65a1ec3fe7f17ec418e86a7'
operations:
  add: []
  modify:
    - BR-TELEGRAM-JOB-POLICY
    - UC-TELEGRAM-CONFIGURE-JOB
  remove: []
unaffected:
  - id: BC-CHATS
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: applies-to
    digest: sha256:a25351cc6e43e98d99e98ff7546ea4ce0ff0bc6e8d05a65e77b0c23ac7596f03
    cause-digest: sha256:1c75f75bb26d2ee003f617904de7ed91d526f957356ed1056f9a7b93a125a271
    reason: "The current context retains the receiver and audience boundary."
  - id: QR-TELEGRAM-PRIVACY
    cause: UC-TELEGRAM-CONFIGURE-JOB
    relationship: applies-to
    digest: sha256:8de73508423e3872f1d1d09e585e5057b1e90ce9acf1a53fd953d4c7837150a4
    cause-digest: sha256:9d8b762f1807e0e9c949c2172c639d20fdf22c7dfef3e9697632f8a255f66a59
    reason: "Privacy, minimization and retention apply to the shared Agenda consent."
  - id: FR-TELEGRAM-PUBLICATION
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: derived-from
    digest: sha256:83a142e9ff14fe5a7cae1a0370b40d2a5b39b92a8905923c056417bfde274e3f
    cause-digest: sha256:1c75f75bb26d2ee003f617904de7ed91d526f957356ed1056f9a7b93a125a271
    reason: "Explicit scheduling, pause, revoke and delivery policy continue to apply."
  - id: FR-TELEGRAM-PUBLICATION
    cause: UC-TELEGRAM-CONFIGURE-JOB
    relationship: derived-from
    digest: sha256:83a142e9ff14fe5a7cae1a0370b40d2a5b39b92a8905923c056417bfde274e3f
    cause-digest: sha256:9d8b762f1807e0e9c949c2172c639d20fdf22c7dfef3e9697632f8a255f66a59
    reason: "Explicit scheduling, pause, revoke and delivery policy continue to apply."
  - id: UC-TELEGRAM-PUBLISH
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: governed-by
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:1c75f75bb26d2ee003f617904de7ed91d526f957356ed1056f9a7b93a125a271
    reason: "The scheduler still executes only a currently enabled scoped job."
  - id: SB-TELEGRAM-DAILY-AGENDA
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: illustrates
    digest: sha256:f985f8adff463c6801b5881dfc527552f58ee4bbd300d0ee74762576608ff96c
    cause-digest: sha256:1c75f75bb26d2ee003f617904de7ed91d526f957356ed1056f9a7b93a125a271
    reason: "The same single occurrence and deterministic Agenda output remain required."
---

## Problem

The current flow can require selecting individual resources, granting time-limited access and configuring a publication. The family wants a single connection to its shared Agenda for questions and optional scheduled summaries.

## Intended Product Outcome

A manager gives a verified group explicit access to the shared household Agenda once. The scope includes current and future entries eligible for that shared Agenda and Telegram disclosure. Questions and publications use the same consent. The manager separately chooses a time and activates or pauses automatic publication in the same screen. A linked member can still ask explicitly while publication is paused.

The first delivery reuses all-shared-resources Agenda scope and the deterministic direct read. DomusMind gives an answer for the requested household civil day with the day, sections for all-day or unscheduled entries, timed entries and source labels. A successful empty result differs from a read failure. A partial response states its coverage and links to the authenticated Agenda. Personal sources become eligible only through an explicit shared-source decision in DomusMind.

## Rationale

New shared entries are part of the authorized Agenda view and do not require new consent. Scheduled delivery remains optional. Keeping consent tied to the verified group and its current disclosure policy gives the family a stable connection they can revoke.

## Affected Product Areas

Telegram Settings, shared Agenda projection, explicit group requests and scheduled Agenda. The [mobile design and cases](drafts/design/group-agenda.md) define the proposed controls. The [query receipt and coverage comparison](drafts/group-agenda-query.md) set the boundary for the local candidate and subsequent operations.

## Open Questions

Approve consent tied to the current verified group, scope and disclosure revision without calendar-based reauthorization. The current read grant expires within 1–30 days. Keep those existing grants on their existing terms and obtain explicit consent for the new mode. If policy requires a maximum term, agree its duration and one group-level renewal that leaves the saved schedule intact. Changes of audience, bot, destination or disclosure need reconciliation and renewed consent when the verified authority changes.

Agree Telegram coverage for shared Agenda read models beyond the current approved projection, and a bounded way to continue on high-volume days. Keep the existing explicit mention. Consider a literal wake phrase only as an independently approved invocation change.

## Product Acceptance

Verify one consent and new eligible shared entries visible without reconfiguration. Exercise a manual question before any schedule exists and after pausing it. Save or pause one schedule without duplicating occurrences on retries or changing existing jobs. Deny content after revocation or loss of verified audience. Show a private control and another civil day are excluded. Show recognizable date, all-day and timed sections, source and an authenticated Agenda link. Report unavailable separately from empty. Use the [acceptance matrix](drafts/design/group-agenda.md).

## Out of Scope

Reminder automation, arbitrary text triggers, Telegram mutations, other operation releases, private documents, the Herd operator workspace and #401 deployment or acceptance. The initial approval is for shared Agenda. Tareas, Listas and Áreas retain their existing explicit capability scopes.
