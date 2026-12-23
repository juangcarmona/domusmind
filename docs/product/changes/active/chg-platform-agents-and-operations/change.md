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
    - BR-KNOWLEDGE-CLASSIFICATION
    - BR-MEMORY-IS-NOT-AUTHORITY
    - BR-NO-CIRCULAR-AUTOMATION
    - BR-REMOVAL-SURVIVES-RESTORE
    - BR-SEARCH-ONLY-WITHIN-SCOPE
    - BR-TRIGGER-IS-NOT-PUBLICATION
    - FR-AGENT-COLLABORATION
    - FR-AGENT-GRANTS
    - FR-AGENT-MEMORY
    - FR-AGENT-SKILL-CHANGES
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
    - TERM-AGENT-MEMORY
    - TERM-AGENT-SKILL
    - TERM-INTEGRATION-CONNECTION
    - TERM-NAMED-AGENT-GRANT
    - TERM-WORK-TRIGGER
    - UC-ASK-ABOUT-THE-HOME
    - UC-CHANGE-AGENT-SKILL
    - UC-CONTINUE-AGENT-WORK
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

Agents save the family work without becoming a new way into its data. An adult can see and stop what an agent may read. The operator can explain what ran and why, improve a skill and go back, and bring the service back after a failure without anything removed returning.

## Rationale

- **Few artifacts, each with a source.** Every rule comes from a Herd, YAKER or infrastructure proposal, or from #442. The [source map](../chg-platform-consolidation/source-map.md) gives its origin.
- **One name for each person.** The proposals used five names for a household member and four for an operator. This change adds one operator and one agent.
- **Connections have facts, not a sequence.** Configured, enabled, authorized and verified can each change alone, so there is no connection lifecycle.
- **Observation first.** Homes and nodes are read-only. Herd's accepted definition already forbids general infrastructure changes.

## Affected Product Areas

Two new areas: agents and platform operation, and knowledge and memory. No accepted artifact changes. Tracking: [#448](https://github.com/juangcarmona/domusmind/issues/448) to [#454](https://github.com/juangcarmona/domusmind/issues/454).

Herd's 102 accepted artifacts and YAKER's 16, as well as the memory model in YAKER #10, are **not** imported here. When their code is imported under [#446](https://github.com/juangcarmona/domusmind/issues/446), each model needs its own Product Change that maps it to these areas. Known conflicts to resolve then: YAKER's CON-INDEPENDENCE, Herd's CON-TRUSTED-LAN-BASELINE, and which artifacts of BC-RETRIEVAL move to BC-KNOWLEDGE.

## Open Questions

| ID | Question | Options | Draft assumes | Blocks |
| --- | --- | --- | --- | --- |
| D11 | What may agents and outside assistants do in the first definition? | (a) Read homes and nodes; no third-party assistants. (b) Also device actions, each one confirmed. (c) Also third-party assistants through MCP | (a), then refine (b) | FR-HOME-READINGS, FR-NODE-OBSERVATIONS, and the rest of CHG-MCP-HOUSEHOLD-INTEGRATION-001 |
| D12 | Who may activate a new skill version? | (a) Only the platform operator. (b) A manager for skills that serve the family | (a) | LC-AGENT-SKILL |
| D13 | How long may recovery take, and how much data may be lost? | The owner sets both for sign-in, Agenda and group, documents, and agents | See the proposed thresholds | QR-PLATFORM-RECOVERY |
| D14 | What happens when a schedule is missed, and must a changed schedule be enabled again? | Per job: skip, or run once late. After a change: stay enabled, or start disabled | Each job states its policy. As in the accepted rule for family publications, a changed schedule starts disabled, a repeated local time runs once and a nonexistent one is skipped | LC-WORK-TRIGGER, BR-TRIGGER-IS-NOT-PUBLICATION |
| D15 | What may an adult grant to an agent after children's agendas? | Decide each kind of information separately, or allow anything the adult can read | Separately. The source limits the first grant to selected children's agendas | FR-AGENT-GRANTS |
| D16 | Who allows home readings, in the group and in private conversations? | A manager, per home; or included in the existing shared read consent | In the group, a manager, per home and separately. Private questions about a home are not defined yet | FR-HOME-READINGS |

Not decided and without a source: how memory learns that household information changed. FR-AGENT-MEMORY forbids treating remembered household facts as current until [#448](https://github.com/juangcarmona/domusmind/issues/448) defines it.

**Proposed thresholds.** These are candidates for the owner to accept, change or postpone until there is a measurement. None is agreed.

| Measure | Baseline | Proposal | Basis |
| --- | --- | --- | --- |
| Sign-in, Agenda and group back after power returns | Between 1 h 45 min and 4 h for the services they use | 30 minutes, without manual work | Judgement; the slowest cases were manual repairs |
| Documents and agents back after power returns | Up to almost 12 h | 2 hours | Judgement |
| Data that may be lost | Daily backups | 24 hours; none for removal records | Current schedule. Losing a removal could reveal deleted content |
| Alert after a service fails | Not measured | 10 minutes | Judgement |
| Age at which a home reading counts as old | Not measured | 60 minutes | Judgement; many sensors report only on change |
| Private notes and session memory | Trial limit of 30 days | 30 days | YAKER's trial |
| Operating records | 30 days metrics, 7 logs, 3 traces | Keep | Current values |
| Right passage in the first five results, Spanish | Not measured | 9 of 10 identifiers, 8 of 10 paraphrases | The same targets approved for the English trial |

## Product Acceptance

- Revoking a grant stops the next read and any unfinished answer.
- No memory, skill, document, message or configuration grants access.
- Two sessions with different models exchange a complete handoff. An incomplete one is refused.
- Content removed after a backup stays unavailable when that backup is restored.
- A new schedule starts disabled, runs each occurrence once across restarts, and tells "nothing new" apart from "unavailable".
- An unavailable sensor is reported as unavailable.
- A full power-off is timed, and an alert from another machine names each service that did not return.

## Out of Scope

- Agent councils, missions, incident management and autonomous repair.
- General scheduled commands, arbitrary webhooks and automatically enabled jobs.
- Control of devices, nodes or infrastructure.
- Processes, databases, messaging, authentication protocols and telemetry products, which belong to [#445](https://github.com/juangcarmona/domusmind/issues/445).
- Automatic software delivery ([#456](https://github.com/juangcarmona/domusmind/issues/456)).
- Approving or applying this change.
