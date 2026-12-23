---
id: CHG-TELEGRAM-RECEIVER-CONTINUITY
type: product-change
title: Telegram receiver continuity
status: superseded
base-revision: 565f20695f26ee355fc11f32e4e16c354843f940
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
  cause-digest: sha256:1aa2bb8c98de46f4fd7438630963aa55e818e1d0ac30eb4381c5a2300345559f
  reason: The context keeps receiver and household disclosure ownership.
- id: FR-TELEGRAM-PAIRING
  cause: BR-TELEGRAM-CLOSED-AUDIENCE
  relationship: derived-from
  digest: sha256:05f59ee070641d886da38399e14adb41e5b108ab5788f9725e63207b8e552a56
  cause-digest: sha256:1aa2bb8c98de46f4fd7438630963aa55e818e1d0ac30eb4381c5a2300345559f
  reason: Explicit initial pairing and destination migration requirements are unchanged.
- id: FR-TELEGRAM-REPLY
  cause: BR-TELEGRAM-CLOSED-AUDIENCE
  relationship: derived-from
  digest: sha256:ce06f74ab85e07fd4d579e98cdba1e79c91bd5f58ddea665b2217622547cae3b
  cause-digest: sha256:1aa2bb8c98de46f4fd7438630963aa55e818e1d0ac30eb4381c5a2300345559f
  reason: Replies still require current audience and existing read authority.
- id: UC-TELEGRAM-ASK
  cause: BR-TELEGRAM-CLOSED-AUDIENCE
  relationship: governed-by
  digest: sha256:aeba7a2b719a67f822c940a0f73d8f4c6795efc9fc7ced6a2c9f3346e3bddcfc
  cause-digest: sha256:1aa2bb8c98de46f4fd7438630963aa55e818e1d0ac30eb4381c5a2300345559f
  reason: Invocation and source authorization are unchanged after evidence renewal.
- id: UC-TELEGRAM-CONFIGURE-JOB
  cause: BR-TELEGRAM-CLOSED-AUDIENCE
  relationship: governed-by
  digest: sha256:d8fd6554b3a144ed9f073ce98a1d8b92309daaaaab789e29e6e7695bee610617
  cause-digest: sha256:1aa2bb8c98de46f4fd7438630963aa55e818e1d0ac30eb4381c5a2300345559f
  reason: Human schedule activation and consent remain unchanged.
- id: UC-TELEGRAM-PAIR-GROUP
  cause: BR-TELEGRAM-CLOSED-AUDIENCE
  relationship: governed-by
  digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
  cause-digest: sha256:1aa2bb8c98de46f4fd7438630963aa55e818e1d0ac30eb4381c5a2300345559f
  reason: Initial pairing and changed destination still require the manager.
- id: UC-TELEGRAM-PUBLISH
  cause: BR-TELEGRAM-CLOSED-AUDIENCE
  relationship: governed-by
  digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
  cause-digest: sha256:1aa2bb8c98de46f4fd7438630963aa55e818e1d0ac30eb4381c5a2300345559f
  reason: Occurrence identity and delivery authorization remain unchanged.
- id: SB-TELEGRAM-GROUP-READ
  cause: BR-TELEGRAM-CLOSED-AUDIENCE
  relationship: illustrates
  digest: sha256:57cd6786f8c2f9470aa332db874ac601241c140df80264b4ac4a2758ee041d53
  cause-digest: sha256:1aa2bb8c98de46f4fd7438630963aa55e818e1d0ac30eb4381c5a2300345559f
  reason: The existing verified audience read scenario retains its checks.
- id: SB-TELEGRAM-OUTSIDER-PAUSE
  cause: BR-TELEGRAM-CLOSED-AUDIENCE
  relationship: illustrates
  digest: sha256:eec2c3d5f5eb9f2d1ff06e37075d24128733fd55a73a7abbf21c0b01e53eaf17
  cause-digest: sha256:1aa2bb8c98de46f4fd7438630963aa55e818e1d0ac30eb4381c5a2300345559f
  reason: Outsiders always pause disclosure; recovery cannot override them.
---

## Problem

An ordinary receiver restart or a household power outage currently pauses an unchanged verified group and invalidates publication authority after two minutes. The owner explicitly requests recovery after long outages without configuration or another human audience verification.

## Intended Product Outcome

An opted-in receiver must automatically revalidate the same current audience after an ordinary restart or power/network outage of any duration, retaining the manager's existing consent and schedule. The group receives no household data until the new receiver has drained queued membership changes and verified current audience evidence. Any changed or uncertain authority remains paused.

## Rationale

The owner requests a usable family integration and preservation of the already enabled Agenda occurrence. Renewing technical evidence must not fabricate human consent or resend interrupted work.

## Affected Product Areas

Verified family-group continuity, household disclosure and publication scheduling.

## Open Questions

Recovery remains operator opt-in. The owner authorized long-outage implementation and qualification on 22 December 2026. This draft has not been applied to the product baseline.

## Product Acceptance

The same group and roster keep their existing permission and next schedule after successful revalidation. Changed recipients, human pauses, revocation and competing consumers remain blocked. Transient infrastructure checks remain dormant and retry automatically. An interrupted revalidation is resumable. Existing technical-only pauses from the previous implementation can recover after live checks by rebinding only immediately preceding, still-valid authority to the current monotonic generation; revoked/expired grants and manager-paused jobs never resume. No interrupted result or stale command is replayed.

## Out of Scope

New destinations, wider permissions, replay of interrupted delivery, restoration from an older database and changes to household membership.

## Delivery tracking

<https://github.com/juangcarmona/domusmind/issues/401>

## Consolidated planning

The owner selected one DomusMind platform and monorepo in [#442](https://github.com/juangcarmona/domusmind/issues/442). CHG-PLATFORM-CONSOLIDATION and its source map preserve and refine this proposal. Supersession does not mean every historical idea is accepted, implemented or removed from the current product.
