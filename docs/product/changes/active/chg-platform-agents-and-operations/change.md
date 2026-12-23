---
id: CHG-PLATFORM-AGENTS-AND-OPERATIONS
type: product-change
title: "Govern agents, memory, integrations and recovery on the platform"
status: draft
base-revision: 120f779911d938e8dad292ef1e68b3168349ee78
operations:
  add:
    - ACT-AGENT-WORKLOAD
    - ACT-PLATFORM-OPERATOR
    - BC-AGENTS
    - BC-KNOWLEDGE
    - BR-AGENT-WORK-IS-GRANTED
    - BR-CONFIGURED-IS-NOT-AUTHORIZED
    - BR-HOME-ACCESS
    - BR-KNOWLEDGE-CLASSIFICATION
    - BR-MEMORY-IS-NOT-AUTHORITY
    - BR-NO-CIRCULAR-AUTOMATION
    - BR-REMOVAL-SURVIVES-RESTORE
    - BR-SEARCH-ONLY-WITHIN-SCOPE
    - BR-SKILL-ACTIVATION
    - BR-TRIGGER-IS-NOT-PUBLICATION
    - FR-AGENT-COLLABORATION
    - FR-AGENT-GRANTS
    - FR-AGENT-MEMORY
    - FR-AGENT-SKILL-CHANGES
    - FR-HOME-ACTIONS
    - FR-HOME-READINGS
    - FR-INTEGRATION-CONNECTIONS
    - FR-NODE-OBSERVATIONS
    - FR-RETRIEVAL-READINESS
    - FR-WORK-TRIGGERS
    - JRN-RECOVER-AFTER-POWER-CUT
    - LC-AGENT-SKILL
    - LC-WORK-TRIGGER
    - QR-KNOWLEDGE-RELEVANCE
    - QR-PLATFORM-RECOVERY
    - QR-PLATFORM-TELEMETRY-PRIVACY
    - SB-HOME-GARAGE-REFUSED-IN-GROUP
    - SB-HOME-LIGHTS-CONFIRMED
    - SB-HOME-RESULT-UNKNOWN
    - TERM-AGENT-MEMORY
    - TERM-AGENT-SKILL
    - TERM-INTEGRATION-CONNECTION
    - TERM-NAMED-AGENT-GRANT
    - TERM-SECURITY-DEVICE
    - TERM-WORK-TRIGGER
    - UC-ASK-ABOUT-THE-HOME
    - UC-CHANGE-AGENT-SKILL
    - UC-CONTINUE-AGENT-WORK
    - UC-CONTROL-HOME-DEVICE
    - UC-GRANT-AGENT-ACCESS
    - UC-INSPECT-PLATFORM-NODES
    - UC-MANAGE-INTEGRATION-CONNECTION
    - UC-MANAGE-WORK-TRIGGER
    - UC-RECOVER-PLATFORM
  modify: []
  remove: []
---

## Problem

The platform will include specialist agents, their memory and skills, connections to the family's homes, schedules and several machines. The previous draft described them with three use cases that shared the same text and with requirements that referred to "current" behaviour in other repositories. It lost rules that already existed there, such as what makes a handoff complete, or that an agent cannot approve its own permissions.

## Intended Product Outcome

Agents save the family work. Anyone in the family can ask what is happening at home and use its devices after one confirmation. An adult can see and stop what an agent may read. Small improvements activate themselves after an independent check, and can be undone. When the power returns, everything starts by itself.

## Rationale

- **Few artifacts, each with a source.** Every rule comes from a Herd, YAKER or infrastructure proposal, from #442, or from the decisions below. The [source map](../../completed/chg-platform-consolidation/source-map.md) gives its origin.
- **One name for each person.** The proposals used five names for a household member and four for an operator. This change adds one operator and one agent.
- **Connections have facts, not a sequence.** Configured, enabled, authorized and verified can each change alone, so there is no connection lifecycle.
- **Homes can be used; machines are only observed.** Herd's accepted definition forbids general infrastructure changes, and this change keeps that.

### Owner decisions, 23 December 2026

Quoted answers are verbatim, with their dictation errors.

| ID | Question | Answer | What it changed |
| --- | --- | --- | --- |
| D11 | What may agents do with homes and machines? | Read and act at home; machines are read-only. Any device can be used, always after a confirmation, by every linked member. After hearing that a child or an unlocked phone could open the door: locks, doors, alarm, cameras' controls and gas are for adults only, and only from Chats | BR-HOME-ACCESS, UC-CONTROL-HOME-DEVICE, FR-HOME-ACTIONS |
| D12 | Who activates an improvement that an agent proposes? | "Pues realmente no lo sé, o sea, idealmente me gustaría que fuera algo automático. Es decir, la C. Igual podríamos tener algún tipo de verificador con un score de blast radius de cierta skill y en algún caso concreto pedirle a un operador o en el grupo de familia si eso se aprueba o no." | BR-SKILL-ACTIVATION, LC-AGENT-SKILL. The rule that an agent never judges its own work stays |
| D13 | What recovery do you want after a power cut? | "pues en cuanto vuelva la luz (…) que se arranque todo." | QR-PLATFORM-RECOVERY, UC-RECOVER-PLATFORM. No time or data limit was given |
| D14 | What happens when a scheduled job cannot run? | "si no se puede ejecutar, en el timeout, avisar y decir, oye, no me he podido ejecutar. No me he podido ejecutar por esto. Y podría saber la causa o podría no saber la causa, ¿vale? Y debería ofrecer al usuario la posibilidad de reintentar" | BR-TRIGGER-IS-NOT-PUBLICATION, FR-WORK-TRIGGERS |
| D15 | How far can an adult's grant to an agent go? | "Los menores están supeditados a los padres. Esto es de familia. Ninguno de mis hijos me va a ocultar nada (…) Tampoco sus conversaciones. (…) No le pongas puertas al campo." Then confirmed: managers can read everything that belongs to a child, and the child knows | BR-AGENT-WORK-IS-GRANTED here, and BR-CHILD-INFORMATION-OPEN-TO-MANAGERS in the platform change |
| D16 | Who decides what can be asked about a home? | "Por defecto, todo, pero que en algún sitio podamos tener un lugar para listar sensores conocidos y restringir, vale." Then, for camera images: also in the group, knowing that Telegram keeps them | BR-HOME-ACCESS, FR-HOME-READINGS |

## Affected Product Areas

Two new areas: agents and platform operation, and knowledge and memory. No accepted artifact changes. Tracking: [#448](https://github.com/juangcarmona/domusmind/issues/448) to [#454](https://github.com/juangcarmona/domusmind/issues/454).

Herd's 102 accepted artifacts and YAKER's 16, as well as the memory model in YAKER #10, are **not** imported here. When their code is imported under [#446](https://github.com/juangcarmona/domusmind/issues/446), each model needs its own Product Change that maps it to these areas. Known conflicts to resolve then: Herd's CON-NO-REAL-MUTATION, which allows no action on devices, and its code, which leaves cameras out; YAKER's CON-INDEPENDENCE, Herd's CON-TRUSTED-LAN-BASELINE, and which artifacts of BC-RETRIEVAL move to BC-KNOWLEDGE.

## Open Questions

No question blocks the review of this change. These details are still open, and the draft states what it assumes:

- **Reach of a skill change (D12).** Nobody has defined how it is measured. Automatic activation stays off until the owner accepts a method under [#449](https://github.com/juangcarmona/domusmind/issues/449). The draft lists what is never small.
- **Unknown devices, scenes and scripts.** They count as security devices until a manager classifies them.
- **Opening a home.** The operator connects it; a manager opens it to the family once.
- **Camera images.** They are not sent to a model, and DomusMind does not keep them. Telegram keeps those sent to the group.
- **A changed schedule** starts disabled, and clock changes work as in the accepted rule for family publications.
- **Family summaries.** The accepted rule skips a late summary without a notice. The draft leaves it so; D14 could also apply there.
- **Third-party assistants** stay outside the product.

Not decided and without a source: how memory learns that household information changed. FR-AGENT-MEMORY forbids treating remembered household facts as current until [#448](https://github.com/juangcarmona/domusmind/issues/448) defines it.

**Proposed thresholds.** These are candidates for the owner to accept, change or postpone until there is a measurement. None is agreed.

| Measure | Baseline | Proposal | Basis |
| --- | --- | --- | --- |
| Everything back after power returns | Up to almost 12 h | 30 minutes, without manual work | D13 asks for an automatic start; the time is a judgement |
| Data that may be lost | Daily backups | 24 hours; none for removal records | Current schedule. Losing a removal could reveal deleted content |
| Alert after a service fails | Not measured | 10 minutes | Judgement |
| Time before a job that cannot run gives notice | Not measured | 30 minutes | The accepted limit for family publications |
| Age at which a home reading counts as old | Not measured | 60 minutes | Judgement; many sensors report only on change |
| Private notes and session memory | Trial limit of 30 days | 30 days | YAKER's trial |
| Operating records | 30 days metrics, 7 logs, 3 traces | Keep | Current values |
| Right passage in the first five results, Spanish | Not measured | 9 of 10 identifiers, 8 of 10 paraphrases | The same targets approved for the English trial |

Applying the definition does not deliver it. Today agents only read a few home sensors for the operator, no action on devices exists, skill versions are changed by hand, and some services do not start by themselves.

## Product Acceptance

- Revoking a grant stops the next read and any unfinished answer.
- No memory, skill, document, message or configuration grants access.
- Two sessions with different models exchange a complete handoff. An incomplete one is refused.
- Content removed after a backup stays unavailable when that backup is restored.
- A new schedule starts disabled, runs each occurrence at most once across restarts, and tells "nothing new" apart from "unavailable".
- An unavailable sensor is reported as unavailable, and an unreachable home never as empty.
- Every action at home needs one confirmation. The group cannot use a lock, door, alarm or gas, and a child cannot use them anywhere.
- A restricted sensor or camera disappears from the group and from Chats.
- A skill change that reaches documents, permissions or children's information always waits for a person.
- A job that could not run says so, gives the cause if it is known, and runs only when someone chooses to retry.
- After a full power-off, everything starts without anyone acting. It is timed, and an alert from another machine names each service that did not return.

## Out of Scope

- Agent councils, missions, incident management and autonomous repair.
- General scheduled commands, arbitrary webhooks and automatically enabled jobs.
- Control of nodes or infrastructure, and changes to Home Assistant automations.
- Agents or schedules that act at home without a person's request.
- Third-party assistants.
- Processes, databases, messaging, authentication protocols and telemetry products, which belong to [#445](https://github.com/juangcarmona/domusmind/issues/445).
- Automatic software delivery ([#456](https://github.com/juangcarmona/domusmind/issues/456)).
- Approving or applying this change.
