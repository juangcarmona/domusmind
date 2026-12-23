---
id: CHG-HOMES-AND-PLATFORM-OPERATION
type: product-change
title: "Use the homes, observe the machines and recover the platform"
status: draft
base-revision: 463e228b5559766dfca06d2ec62eee2a14a97c54
operations:
  add:
    - ACT-PLATFORM-OPERATOR
    - BC-HOMES-AND-OPERATION
    - BR-CONFIGURED-IS-NOT-AUTHORIZED
    - BR-HOME-ACCESS
    - FR-HOME-ACTIONS
    - FR-HOME-READINGS
    - FR-INTEGRATION-CONNECTIONS
    - FR-NODE-OBSERVATIONS
    - JRN-RECOVER-AFTER-POWER-CUT
    - QR-PLATFORM-RECOVERY
    - QR-PLATFORM-TELEMETRY-PRIVACY
    - SB-HOME-GARAGE-REFUSED-IN-GROUP
    - SB-HOME-LIGHTS-CONFIRMED
    - SB-HOME-RESULT-UNKNOWN
    - TERM-INTEGRATION-CONNECTION
    - TERM-SECURITY-DEVICE
    - UC-ASK-ABOUT-THE-HOME
    - UC-CONTROL-HOME-DEVICE
    - UC-INSPECT-PLATFORM-NODES
    - UC-MANAGE-INTEGRATION-CONNECTION
    - UC-RECOVER-PLATFORM
  modify: []
  remove: []
---

## Problem

The platform will connect to the family's homes and run on several machines. Without clear rules, a working connection could be taken as permission, and nobody would know what may be read, used or repaired.

## Intended Product Outcome

Anyone in the family can ask what is happening at home and use its devices after one confirmation. Doors, alarm and gas are for adults, from the web app. When the power returns, everything starts by itself.

## Rationale

- **Moved, not reviewed again.** The owner decided on 23 December 2026 to separate this part from [agents, memory and skills](../chg-platform-agents-and-operations/change.md) (D70). The artifacts moved with the same text. Their area is now Homes and platform operation, and some links wait, as listed under Affected Product Areas. One acceptance line now mentions standing permissions.
- **Connections have facts, not a sequence.** Configured, enabled, authorized and verified can each change alone.
- **Homes can be used; machines are only observed.** Herd's accepted definition forbids general infrastructure changes, and this change keeps that.

### Owner decisions, 23 December 2026

Quoted answers are verbatim, with their dictation errors.

| ID | Question | Answer | What it changed |
| --- | --- | --- | --- |
| D11 | What may agents do with homes and machines? | Read and act at home; machines are read-only. Any device can be used, always after a confirmation, by every linked member. After hearing that a child or an unlocked phone could open the door: locks, doors, alarm, cameras' controls and gas are for adults only, and only from Chats | BR-HOME-ACCESS, UC-CONTROL-HOME-DEVICE, FR-HOME-ACTIONS |
| D13 | What recovery do you want after a power cut? | "pues en cuanto vuelva la luz (…) que se arranque todo." | QR-PLATFORM-RECOVERY, UC-RECOVER-PLATFORM. No time or data limit was given |
| D16 | Who decides what can be asked about a home? | "Por defecto, todo, pero que en algún sitio podamos tener un lugar para listar sensores conocidos y restringir, vale." Then, for camera images: also in the group, knowing that Telegram keeps them | BR-HOME-ACCESS, FR-HOME-READINGS |

## Affected Product Areas

One new area: homes and platform operation. Tracking: [#451](https://github.com/juangcarmona/domusmind/issues/451), [#453](https://github.com/juangcarmona/domusmind/issues/453) and [#454](https://github.com/juangcarmona/domusmind/issues/454).

**Apply it after the agents change.** ProductShape does not let one draft refer to another, so these links wait until that change is applied:

| Artifact | Link to restore |
| --- | --- |
| UC-ASK-ABOUT-THE-HOME, UC-CONTROL-HOME-DEVICE, UC-INSPECT-PLATFORM-NODES | Supporting actor ACT-AGENT-WORKLOAD |
| UC-ASK-ABOUT-THE-HOME, UC-INSPECT-PLATFORM-NODES, FR-NODE-OBSERVATIONS | BR-KNOWLEDGE-CLASSIFICATION |
| UC-RECOVER-PLATFORM | BR-REMOVAL-SURVIVES-RESTORE |
| QR-PLATFORM-TELEMETRY-PRIVACY | UC-CONTINUE-AGENT-WORK, UC-MANAGE-WORK-TRIGGER |
| ACT-PLATFORM-OPERATOR | Both drafts add it with the same text. Remove it from this one |

Known conflicts for the import under [#446](https://github.com/juangcarmona/domusmind/issues/446): Herd's CON-NO-REAL-MUTATION, which allows no action on devices, its code, which leaves cameras out, and its CON-TRUSTED-LAN-BASELINE.

## Open Questions

The conversation with the owner about this part has not taken place. The draft assumes:

- **Unknown devices, scenes and scripts** count as security devices until a manager classifies them.
- **Opening a home.** The operator connects it; a manager opens it to the family once.
- **Camera images** are not sent to a model, and DomusMind does not keep them. Telegram keeps those sent to the group.

**Proposed thresholds.** None is agreed.

| Measure | Baseline | Proposal | Basis |
| --- | --- | --- | --- |
| Everything back after power returns | Up to almost 12 h | 30 minutes, without manual work | D13 asks for an automatic start; the time is a judgement |
| Data that may be lost | Daily backups | 24 hours; none for removal records | Current schedule. Losing a removal could reveal deleted content |
| Alert after a service fails | Not measured | 10 minutes | Judgement |
| Age at which a home reading counts as old | Not measured | 60 minutes | Judgement; many sensors report only on change |
| Operating records | 30 days metrics, 7 logs, 3 traces | Keep | Current values |

Applying the definition does not deliver it. Today agents only read a few home sensors for the operator, no action on devices exists, and some services do not start by themselves.

## Product Acceptance

- An unavailable sensor is reported as unavailable, and an unreachable home never as empty.
- Every action at home needs one confirmation, also when a standing permission exists for something else. The group cannot use a lock, door, alarm or gas, and a child cannot use them anywhere.
- A restricted sensor or camera disappears from the group and from Chats.
- After a full power-off, everything starts without anyone acting. It is timed, and an alert from another machine names each service that did not return.
- Content removed after a backup stays unavailable when that backup is restored.

## Out of Scope

- Agents, memory, skills and schedules.
- Control of machines or infrastructure, and changes to Home Assistant automations.
- Agents or schedules that act at home without a person's request.
- Approving or applying this change.
