---
id: CHG-HOMES-AND-PLATFORM-OPERATION
type: product-change
title: "Use the homes, look after the machines and recover the platform"
status: applied
base-revision: 463e228b5559766dfca06d2ec62eee2a14a97c54
operations:
  add:
    - BC-HOMES-AND-OPERATION
    - BR-CONFIGURED-IS-NOT-AUTHORIZED
    - BR-HOME-ACCESS
    - BR-MACHINE-CHANGES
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
unaffected:
  - id: UC-CONTINUE-AGENT-WORK
    cause: QR-PLATFORM-TELEMETRY-PRIVACY
    relationship: applies-to
    digest: sha256:c4be8a37f14a678ee37e5d046a9303b8a85880710d8240915ebcea017d604402
    cause-digest: sha256:739264a0b1fb8be8fc991039276ce7b0f25a9c5cb2651c66f068c3eb07ed0338
    reason: "The requirement only keeps family content out of this use case's operating records, which the use case does not keep anyway. Its flow is unchanged."
  - id: UC-MANAGE-WORK-TRIGGER
    cause: QR-PLATFORM-TELEMETRY-PRIVACY
    relationship: applies-to
    digest: sha256:399ce276b70612f2fb707d42a58e95cc60763f755e555047ae17139812868583
    cause-digest: sha256:739264a0b1fb8be8fc991039276ce7b0f25a9c5cb2651c66f068c3eb07ed0338
    reason: "The requirement only keeps family content out of this use case's operating records, which the use case does not keep anyway. Its flow is unchanged."
---

## Problem

The platform will connect to the family's homes and run on several machines. Without clear rules, a working connection could be taken as permission, and nobody would know what may be read, used or repaired, or by whom.

## Intended Product Outcome

Anyone in the family can ask what is happening at home and use its devices after one confirmation. Doors, alarm and gas are for adults, from the web app. Only the operator's own agents change machines, after a confirmation. When the server starts, DomusMind starts by itself.

## Rationale

- **Moved, not reviewed again.** The owner decided on 23 December 2026 to separate this part from [agents, memory and skills](../chg-platform-agents-and-operations/change.md) (D70). The artifacts moved with the same text. Their area is now Homes and platform operation, and some links wait, as listed under Affected Product Areas. One acceptance line now mentions standing permissions.
- **Connections have facts, not a sequence.** Configured, enabled, authorized and verified can each change alone.
- **Homes can be used; machines are changed only by the operator's own agents** (D78). Herd's accepted definition forbids infrastructure changes. This change replaces that rule for those agents only.
- **Recovery belongs to the deployment** (D79). How fast the server returns and how often it is copied are not product rules. What stays here is that DomusMind starts by itself and that removed content stays removed. D79 covers the DomusMind service; the accepted QR-DOCUMENTS-RECOVERY is not changed.

### Owner decisions, 23 December 2026

Quoted answers are verbatim, with their dictation errors; a word in brackets replaces one that dictation got wrong. D78 to D85 are the owner's answers to follow-up options.

| ID | Question | Answer | What it changed |
| --- | --- | --- | --- |
| D11 | What may agents do with homes and machines? | Read and act at home; machines are read-only. Any device can be used, always after a confirmation, by every linked member. After hearing that a child or an unlocked phone could open the door: locks, doors, alarm, cameras' controls and gas are for adults only, and only from Chats | BR-HOME-ACCESS, UC-CONTROL-HOME-DEVICE, FR-HOME-ACTIONS |
| D13 | What recovery do you want after a power cut? | "pues en cuanto vuelva la luz (…) que se arranque todo." | QR-PLATFORM-RECOVERY, UC-RECOVER-PLATFORM. No time or data limit was given |
| D16 | Who decides what can be asked about a home? | "Por defecto, todo, pero que en algún sitio podamos tener un lugar para listar sensores conocidos y restringir, vale." Then, for camera images: also in the group, knowing that Telegram keeps them | BR-HOME-ACCESS, FR-HOME-READINGS |
| D78 | May any agent change machines? | "Yo voy a tener agentes que quiero que igual estén dentro de [DomusMind], que van a ser míos y solo míos (…) Los agentes de yo hiper mega admin que podrán hacer lo que yo les pida." Then: each change is shown and confirmed once, observing needs no confirmation, and they read no family content beyond what the operator may read as a member. **This replaces the part of D11 that made machines read-only** | BR-MACHINE-CHANGES, UC-INSPECT-PLATFORM-NODES, FR-NODE-OBSERVATIONS |
| D79 | How long may recovery take? | "Después de un corte de luz, puedo esperar lo que haya que esperar. La idea es que se levante todo. (…) Esto no es parte de nuestro control. Es parte del setup, de la infraestructura donde va el despliegue." Then: DomusMind starts by itself when the server starts, and removed content stays removed after a restore. **This narrows D13** | QR-PLATFORM-RECOVERY, UC-RECOVER-PLATFORM, JRN-RECOVER-AFTER-POWER-CUT |
| D80 | How is a new device that nobody has classified treated? | "habrá que clasificarlo. Si aparece una cámara o no sé, podríamos intentar averiguar qué es, pero habrá que clasificarlo." Then: it appears in the list, and nobody can use it until it is classified | BR-HOME-ACCESS, TERM-SECURITY-DEVICE |
| D81 | Who opens a home to the family? | Yes to the offered option: the operator connects it, and a household manager opens it to the family once, after seeing what can be read and done | BR-HOME-ACCESS |
| D82 | What happens to camera images? | Yes to the offered option: they are not sent to a model and DomusMind does not keep them. Telegram keeps those sent to the group. Then: "Me mola que se mande. Clips de las cámaras a Telegram... Habrá que configurarlo..." | BR-HOME-ACCESS |
| D83 | When and where are camera clips sent by themselves? | "eso será responsabilidad de Home Assistant. Automatizaciones. No le corresponde a Domus Mind, ya estudiaremos cómo hacer esto." The same for where they go | Out of Scope. DomusMind still shows an image when someone asks |
| D84 | Are the alert after a failure and the retention of operating records product rules? | Yes to the offered option: no, they belong to the deployment, like backups | QR-PLATFORM-RECOVERY, Out of Scope |
| D85 | When does a home reading count as old? | "sin límite, que siempre diga la hora" | UC-ASK-ABOUT-THE-HOME, FR-HOME-READINGS |

## Affected Product Areas

One new area: homes and platform operation. Tracking: [#451](https://github.com/juangcarmona/domusmind/issues/451), [#453](https://github.com/juangcarmona/domusmind/issues/453) and [#454](https://github.com/juangcarmona/domusmind/issues/454).

**Applied after the agents change.** That change was applied first. The links that waited for it are restored: ACT-AGENT-WORKLOAD supports UC-ASK-ABOUT-THE-HOME, UC-CONTROL-HOME-DEVICE and UC-INSPECT-PLATFORM-NODES; BR-KNOWLEDGE-CLASSIFICATION governs UC-ASK-ABOUT-THE-HOME, UC-INSPECT-PLATFORM-NODES and FR-NODE-OBSERVATIONS; BR-REMOVAL-SURVIVES-RESTORE governs UC-RECOVER-PLATFORM; and QR-PLATFORM-TELEMETRY-PRIVACY also applies to UC-CONTINUE-AGENT-WORK and UC-MANAGE-WORK-TRIGGER. ACT-PLATFORM-OPERATOR came with the agents change.

Known conflicts for the import under [#446](https://github.com/juangcarmona/domusmind/issues/446): Herd's CON-NO-REAL-MUTATION, which allows no action on devices, its code, which leaves cameras out, and its CON-TRUSTED-LAN-BASELINE.

## Open Questions

The owner answered D78 to D85 on 23 December 2026. The draft still assumes:

- **Classifying and restricting.** A household manager classifies a new device and restricts devices. DomusMind may suggest what a device is. Until it is classified, its readings are not shown either.
- **Scenes and scripts** that can affect a security device, or whose effects are not known, count as security devices.

**Thresholds.** None remains. Recovery times, alerts and the retention of operating records belong to the deployment (D79, D84). A home reading has no age limit and always gives its time (D85).

Applying the definition does not deliver it. Today agents only read a few home sensors for the operator, no action on devices exists, and some services do not start by themselves.

## Product Acceptance

- An unavailable sensor is reported as unavailable, and an unreachable home never as empty.
- Every action at home needs one confirmation, also when a standing permission exists for something else. No Telegram conversation can use a lock, door, alarm or gas, and a child cannot use them anywhere.
- A restricted sensor or camera disappears from the group and from Chats.
- When the server starts after a full power-off, DomusMind starts without anyone acting or setting anything up again.
- The operator's agent restarts a service only after the operator confirms it. Any other agent, and any other person, is refused.
- A new device cannot be read or used until a manager classifies it.
- Content removed after a backup stays unavailable when that backup is restored.

## Out of Scope

- Agents, memory, skills and schedules.
- Changes to machines by anyone except the operator's own agents, and changes to Home Assistant automations.
- How long the server takes to return, how it is backed up, how fast a failure is alerted and how long operating records are kept. They belong to the deployment (D79, D84).
- Camera clips sent without someone asking. They are Home Assistant automations (D83). How they reach the family's Telegram is to be studied under [#451](https://github.com/juangcarmona/domusmind/issues/451).
- Agents or schedules that act at home without a person's request.
- Approving or applying this change.
