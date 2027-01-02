---
id: FR-DWELLING-AUTOMATION
type: functional-requirement
title: "Manage and observe dwelling automations from DomusMind"
status: draft
derived-from: [UC-MANAGE-DWELLING-AUTOMATION, BR-HOME-ADVANCE-AUTHORIZATION]
verification:
  - scenario: "A later workflow reports an authorized alert and the copy outcome for each destination after a recording is saved."
---

## Requirement

DomusMind MUST provide an interface to inspect, create, edit, enable and disable supported automations, and invoke supported scenes and scripts. It MUST show the target dwelling, allowed effects and whether a requested change was confirmed. A later away workflow MUST report separately the local recording, authorized alarm, notification and each configured copy. Monitoring configuration stays under UC-MONITOR-DWELLING.

## Rationale

A member can leave a house and know which protections were actually enabled and what happened later.
