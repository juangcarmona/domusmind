---
id: CHG-TELEGRAM-RECEIVER-CONTINUITY
type: product-change
title: 'Telegram receiver continuity'
status: draft
base-revision: '565f20695f26ee355fc11f32e4e16c354843f940'
operations:
  add: []
  modify:
    - BR-TELEGRAM-CLOSED-AUDIENCE
  remove: []
unaffected:
  - id: BC-CHATS
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: applies-to
    digest: sha256:a25351cc6e43e98d99e98ff7546ea4ce0ff0bc6e8d05a65e77b0c23ac7596f03
    cause-digest: sha256:96b965930fcd685fa5e9dbd8e49ce7e9cd0f92c34a43d0451760dec8033cf61f
    reason: "The context keeps receiver and household disclosure ownership."
  - id: FR-TELEGRAM-PAIRING
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: derived-from
    digest: sha256:05f59ee070641d886da38399e14adb41e5b108ab5788f9725e63207b8e552a56
    cause-digest: sha256:96b965930fcd685fa5e9dbd8e49ce7e9cd0f92c34a43d0451760dec8033cf61f
    reason: "Explicit initial pairing and destination migration requirements are unchanged."
  - id: FR-TELEGRAM-REPLY
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: derived-from
    digest: sha256:ce06f74ab85e07fd4d579e98cdba1e79c91bd5f58ddea665b2217622547cae3b
    cause-digest: sha256:96b965930fcd685fa5e9dbd8e49ce7e9cd0f92c34a43d0451760dec8033cf61f
    reason: "Replies still require current audience and existing read authority."
  - id: UC-TELEGRAM-ASK
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:aeba7a2b719a67f822c940a0f73d8f4c6795efc9fc7ced6a2c9f3346e3bddcfc
    cause-digest: sha256:96b965930fcd685fa5e9dbd8e49ce7e9cd0f92c34a43d0451760dec8033cf61f
    reason: "Invocation and source authorization are unchanged after evidence renewal."
  - id: UC-TELEGRAM-CONFIGURE-JOB
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:d8fd6554b3a144ed9f073ce98a1d8b92309daaaaab789e29e6e7695bee610617
    cause-digest: sha256:96b965930fcd685fa5e9dbd8e49ce7e9cd0f92c34a43d0451760dec8033cf61f
    reason: "Human schedule activation and consent remain unchanged."
  - id: UC-TELEGRAM-PAIR-GROUP
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
    cause-digest: sha256:96b965930fcd685fa5e9dbd8e49ce7e9cd0f92c34a43d0451760dec8033cf61f
    reason: "Initial pairing and changed destination still require the manager."
  - id: UC-TELEGRAM-PUBLISH
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:96b965930fcd685fa5e9dbd8e49ce7e9cd0f92c34a43d0451760dec8033cf61f
    reason: "Occurrence identity and delivery authorization remain unchanged."
  - id: SB-TELEGRAM-GROUP-READ
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: illustrates
    digest: sha256:57cd6786f8c2f9470aa332db874ac601241c140df80264b4ac4a2758ee041d53
    cause-digest: sha256:96b965930fcd685fa5e9dbd8e49ce7e9cd0f92c34a43d0451760dec8033cf61f
    reason: "The existing verified audience read scenario retains its checks."
  - id: SB-TELEGRAM-OUTSIDER-PAUSE
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: illustrates
    digest: sha256:eec2c3d5f5eb9f2d1ff06e37075d24128733fd55a73a7abbf21c0b01e53eaf17
    cause-digest: sha256:96b965930fcd685fa5e9dbd8e49ce7e9cd0f92c34a43d0451760dec8033cf61f
    reason: "Outsiders always pause disclosure; recovery cannot override them."
---

## Problem

An ordinary receiver restart currently pauses an unchanged verified group and invalidates its publication authority, making routine maintenance require another manager reconciliation.

## Intended Product Outcome

A short restart may revalidate the same current audience automatically while keeping the manager's existing consent and schedule. The group receives no household data until the new receiver has drained queued membership changes and verified current audience evidence. Any changed or uncertain authority remains paused.

## Rationale

The owner requests a usable family integration and preservation of the already enabled Agenda occurrence. Renewing technical evidence must not fabricate human consent or resend interrupted work.

## Affected Product Areas

Verified family-group continuity, household disclosure and publication scheduling.

## Open Questions

The proposed bounded recovery is operator opt-in. Acceptance and deployment remain separate from this implementation candidate.

## Product Acceptance

The same group and roster keep their existing permission and next schedule after successful revalidation. Changed recipients, revocation, conflicts and stale cursors remain paused. No interrupted result is resent.

## Out of Scope

New destinations, wider permissions, replay of interrupted delivery, general crash recovery and changes to household membership.
