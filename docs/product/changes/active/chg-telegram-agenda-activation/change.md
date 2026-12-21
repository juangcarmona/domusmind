---
id: CHG-TELEGRAM-AGENDA-ACTIVATION
type: product-change
title: Configure and activate group Agenda in one screen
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
    cause-digest: sha256:471864a919bffaf0f81b7968546d317435c67eadc6b33dbc0db1d8a1c29f22f5
    reason: "The current Chats context keeps the group receiver and disclosure boundary."
  - id: QR-TELEGRAM-PRIVACY
    cause: UC-TELEGRAM-CONFIGURE-JOB
    relationship: applies-to
    digest: sha256:8de73508423e3872f1d1d09e585e5057b1e90ce9acf1a53fd953d4c7837150a4
    cause-digest: sha256:8de76e777d0fca65a74d3277072f136e54f7cfd2da0f56d0c1532268d67b8786
    reason: "Privacy, minimization and evidence retention continue to apply to the combined confirmation."
  - id: FR-TELEGRAM-PUBLICATION
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: derived-from
    digest: sha256:83a142e9ff14fe5a7cae1a0370b40d2a5b39b92a8905923c056417bfde274e3f
    cause-digest: sha256:471864a919bffaf0f81b7968546d317435c67eadc6b33dbc0db1d8a1c29f22f5
    reason: "The enable, pause, revoke, recurrence and delivery requirements continue to apply."
  - id: FR-TELEGRAM-PUBLICATION
    cause: UC-TELEGRAM-CONFIGURE-JOB
    relationship: derived-from
    digest: sha256:83a142e9ff14fe5a7cae1a0370b40d2a5b39b92a8905923c056417bfde274e3f
    cause-digest: sha256:8de76e777d0fca65a74d3277072f136e54f7cfd2da0f56d0c1532268d67b8786
    reason: "The enable, pause, revoke, recurrence and delivery requirements continue to apply."
  - id: UC-TELEGRAM-PUBLISH
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: governed-by
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:471864a919bffaf0f81b7968546d317435c67eadc6b33dbc0db1d8a1c29f22f5
    reason: "The scheduler still executes only a currently enabled scoped job."
  - id: SB-TELEGRAM-DAILY-AGENDA
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: illustrates
    digest: sha256:f985f8adff463c6801b5881dfc527552f58ee4bbd300d0ee74762576608ff96c
    cause-digest: sha256:471864a919bffaf0f81b7968546d317435c67eadc6b33dbc0db1d8a1c29f22f5
    reason: "The same single occurrence and deterministic Agenda output remain required."
---

## Problem

A manager with a verified Telegram group currently configures a read grant, saves a disabled job and enables it separately. The three operations expose intermediate states and make confirmation of what will be published, when and to whom harder on a phone.

## Intended Product Outcome

In Settings → Telegram → Group Agenda, the manager selects the shared Agenda resources and local time, sees the paired group and the first eligible occurrence, reviews disclosure and expiry, and confirms with one explicit action. Editing, pausing and renewal are available from the same view. Show linking, audience verification or consent renewal at the point where it blocks the action.

Propose job-scoped read authority for deterministic scheduled Agenda, granted and activated together. The same confirmation must not authorize interactive reads, inference or another job. Existing jobs and grants retain their paths. Visiting the screen cannot adopt, duplicate, replace or revoke them.

## Rationale

The manager can decide scope, time, audience and consent together. A single committed revision avoids a grant or runnable job being left behind after a failed activation. The worker keeps the current audience, recurrence, delivery and revocation rules.

## Affected Product Areas

Telegram Settings and Agenda publications in Chats. The [mobile design and acceptance matrix](drafts/design/group-agenda.md) map the accepted controls to the form and identify the new authorization decision. The [deterministic group-reply evidence](drafts/group-agenda-query.md) covers the related explicit question under current rules.

## Open Questions

Approve the smallest authorization decision: one activation may create expiring read authority for this publication alone. The interactive read grant remains separately consented. If that model is deferred, the screen can still combine editing and enabling against an already compatible, current grant. Missing or expired authority remains an explicit recovery step in that alternative.

Juan has not selected a reminders product. Ask separately which reminder, timing and audience he wants before shaping one. Real Telegram mentions already provide an explicit trigger for Agenda. Consider a literal wake phrase only if Juan requires one after trying the mention.

## Product Acceptance

Given a verified group and current manager, the manager can choose resources, time and consent in one screen and observe at most one committed enabled revision per accepted activation intent. Double submission or recovery of an uncertain save resolves to that same outcome. Conflicts, expired consent and uncertain audience result in no new runnable configuration and no partial effect. Edit, pause and retry preserve occurrence history and repeat the audience checks at production and send. Existing jobs and interactive grants remain usable under their current authority. See the [acceptance matrix](drafts/design/group-agenda.md) for running and recovery cases.

## Out of Scope

Reminder automation, arbitrary text triggers, Herd executor integration, receiver transfer, writes from Telegram and changes to the operational receipt in #401. Deployment and acceptance of this proposal are separate decisions.
