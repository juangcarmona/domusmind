---
id: FR-DWELLING-AUTOMATION
type: functional-requirement
title: "Manage and observe dwelling automations from DomusMind"
status: draft
derived-from: [UC-MANAGE-DWELLING-AUTOMATION, BR-HOME-ADVANCE-AUTHORIZATION]
verification:
  - scenario: "The member arms one house and a later person detection creates a recording, sends the authorized alert and reports the copy outcome for each configured destination."
---

## Requirement

DomusMind MUST provide an interface to inspect, create, edit, enable and disable supported automations, and invoke supported scenes and scripts. It MUST show the target dwelling, allowed effects and whether a requested change was confirmed. For the away workflow it MUST support configured person detection, recording, alarm, notification with the clip and replication of the clip to multiple configured destinations, reporting each result separately.

## Rationale

A member can leave a house and know which protections were actually enabled and what happened later.
