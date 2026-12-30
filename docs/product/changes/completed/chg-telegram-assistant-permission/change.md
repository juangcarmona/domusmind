---
id: CHG-TELEGRAM-ASSISTANT-PERMISSION
type: product-change
title: Let the group assistant until a manager withdraws it
status: applied
base-revision: '4cfe566a'
operations:
  add:
    - SB-TELEGRAM-ASSISTANT-PERMISSION-STAYS
    - SB-TELEGRAM-MODEL-DOWN-SHOWS-CONTROLS
    - SB-TELEGRAM-DAY-WITH-CALENDARS
  modify:
    - BR-TELEGRAM-JOB-POLICY
  remove: []
unaffected:
  - id: BC-CHATS
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: applies-to
    digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    cause-digest: sha256:690014c78686b72d837eb4bdb6f8d971ce44e0f4af64bc2e367d8a715b6ac6c3
    reason: "Only the permission of the assistant is added. The schedule and its publications stay the same."
  - id: FR-TELEGRAM-PUBLICATION
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: derived-from
    digest: sha256:bc757f6fdf8ffe5ba15a383e654c3740511dd4485b5640fffbf61c9d244fb1e1
    cause-digest: sha256:690014c78686b72d837eb4bdb6f8d971ce44e0f4af64bc2e367d8a715b6ac6c3
    reason: "Only the permission of the assistant is added. The schedule and its publications stay the same."
  - id: UC-TELEGRAM-CONFIGURE-JOB
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: governed-by
    digest: sha256:ae7a7a6a0a869c234d6271513061d652bb01584304e5f3867727f864a6a36ef5
    cause-digest: sha256:690014c78686b72d837eb4bdb6f8d971ce44e0f4af64bc2e367d8a715b6ac6c3
    reason: "Only the permission of the assistant is added. The schedule and its publications stay the same."
  - id: UC-TELEGRAM-PUBLISH
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: governed-by
    digest: sha256:aa360614e29c6b9dea2fda727e7c1e84fbe0d1266fa115cd0c40e51d85929936
    cause-digest: sha256:690014c78686b72d837eb4bdb6f8d971ce44e0f4af64bc2e367d8a715b6ac6c3
    reason: "Only the permission of the assistant is added. The schedule and its publications stay the same."
  - id: SB-TELEGRAM-DAILY-AGENDA
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: illustrates
    digest: sha256:f985f8adff463c6801b5881dfc527552f58ee4bbd300d0ee74762576608ff96c
    cause-digest: sha256:690014c78686b72d837eb4bdb6f8d971ce44e0f4af64bc2e367d8a715b6ac6c3
    reason: "Only the permission of the assistant is added. The schedule and its publications stay the same."
---

## Problem

The permission that lets the assistant interpret messages of the family group expires after 30 days at most, and a manager has to give it again.

## Intended Product Outcome

A manager allows the assistant once, within the consent of the household for the group, and withdraws it when they want.

## Rationale

The household consent already works without an expiry. A permission that ends by itself leaves the bot without understanding anybody, and nobody has decided that.

## Affected Product Areas

Telegram conversations and their settings.

## Open Questions

None.

## Product Acceptance

- The permission works after 60 days, and stops at once when a manager withdraws it.
- Withdrawing it leaves the direct reads and the daily summary as they are.
- The answer about a day is complete.

## Out of Scope

The temporary permissions of earlier versions, which keep their expiry and scope.
