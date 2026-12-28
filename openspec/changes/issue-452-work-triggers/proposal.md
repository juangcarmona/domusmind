# Proposal

<!-- pdac-scope: cited -->

## Why

Issue #452 lets the operator decide when a supported agent job runs and see what each run did, without starting, reading and publishing ever being granted together. The product model already states the behaviour (UC-MANAGE-WORK-TRIGGER, FR-WORK-TRIGGERS, LC-WORK-TRIGGER, BR-TRIGGER-IS-NOT-PUBLICATION); ADR-0018 puts scheduled triggers in the durable work of the Platform module. No Product Change is needed. This change adds the trigger, its occurrences and their delivery to the Platform module, and the first supported job.

<!-- pdac:cite id="BR-TRIGGER-IS-NOT-PUBLICATION" digest="sha256:d7a4bcf25e48bd66612f2a9be8792ece17af7be6da1280416325ef25bf1eae40" -->

<!-- pdac:cite id="FR-WORK-TRIGGERS" digest="sha256:3c5becd708e018ce126d92bd17ac9b6b3986d99d035ce8ce8660c0df7a67cf52" -->

<!-- pdac:cite id="UC-MANAGE-WORK-TRIGGER" digest="sha256:399ce276b70612f2fb707d42a58e95cc60763f755e555047ae17139812868583" -->

<!-- pdac:cite id="LC-WORK-TRIGGER" digest="sha256:ed9596817a2a9efc410245f7e22e150b6c4c77588c328d925c197f43125fe81d" -->

<!-- pdac:cite id="BR-AGENT-WORK-IS-GRANTED" digest="sha256:b8a02fc348511bdf54d1358af7636458854d799f8a0d9dea7c51d858e058d698" -->

<!-- pdac:cite id="BR-HOME-ACCESS" digest="sha256:38efabbb5aeaf0d92c74c8d3d2a8670c91a2157a930dbae52bd7ad29b8376513" -->

## The open decision of the issue, resolved from the documents

"Choose the next supported routine and its missed-run/publication policy; do not migrate every timer by implication."

| Question | Decision | Source |
| --- | --- | --- |
| Next supported routine | One job kind, `source-change-summary`: when a watched household source has changed since the last scheduled summary, an agent writes a short summary of it. The first source is the household Agenda (next 14 days). No other timer is moved. The calendar refresh worker, routines and the family Telegram publications keep their own schedulers and fences. | FR-WORK-TRIGGERS "only supported jobs can be triggered"; the source-change behaviour already built for memory (`SourceRecheck`) |
| Missed-run policy | An occurrence not started within 30 minutes of its time is never run late. It is recorded as "did not run", the person responsible is told, and a retry runs it once after the current permission is checked again. Only the most recent due slot is recorded after a long stop; there is no backlog replay. | BR-TRIGGER-IS-NOT-PUBLICATION; the 30 minutes are the value of BR-TELEGRAM-JOB-POLICY, the only one the model gives (the work-trigger rule gives none) |
| Publication policy | A result is a draft. Publishing is a separate person's choice for one occurrence, needs the job's publication grant, is sent at most once, and an uncertain delivery is checked before any new send. | BR-TRIGGER-IS-NOT-PUBLICATION |
| Who is "the person responsible" and "one occurrence owner" | The trigger has one owner (a household member). Each occurrence records the owner it was created under. Transfer and rollback change the owner of future occurrences and never create, repeat or cancel one. | LC-WORK-TRIGGER, FR-WORK-TRIGGERS; the documents do not define transfer, so this is the minimum reading (recorded in design.md) |

## What changes

- Platform module (schema `platform`): `work_triggers` and `trigger_occurrences`; use cases to preview, create, change, enable, pause, resume, remove, grant, run once, retry, transfer and roll back ownership, list and publish; a scheduler hosted service; an occurrence runner and completion step.
- A scheduled occurrence has one durable identity (trigger and local calendar slot), so a restart, a second process or a change of owner cannot run it twice. A repeated local time runs once and a nonexistent one is skipped.
- A source port in `DomusMind.Modules.Platform.Contracts` separates "source unavailable", "not allowed" and "nothing new"; the household Agenda implements it in the core.
- A work item of kind `trigger-run` runs on the existing agents host path with no household tools; it can call the model through the core only (ADR-0028, local only).
- A publication sink port with an at-most-once claim and an uncertain state.

## Capabilities

### New Capabilities

- `work-triggers`

### Modified Capabilities

None.

## Dependencies and ADR obligations

This branch starts from #451 (PR #489), which includes #450 (PR #487). The change must be merged after both.

Every obligation that depends on code not yet written is open until its slice ticks it (see `tasks.md`; evidence in `evidence.md`).

| Source | Obligation | Open gap at proposal time |
| --- | --- | --- |
| ADR-0018 decisions 1, 2, 5 | The occurrence and the work it causes are written in one transaction; claims are leases; every change carries an idempotency key | Occurrence creation, runner and idempotent enqueue do not exist |
| ADR-0018 decision 4 / ADR-0025 | A transaction decorator is not built; module code opens its own transaction on its context | Use the module's own transaction; the decorator gap stays open and is recorded |
| ADR-0022 decisions 3, 4 | The principal is derived from the stored item; no host input widens it | `trigger-run` is refused by `AgentAuthority` today |
| ADR-0023 | Own schema and migrations inside the module | New tables and migration do not exist |
| ADR-0026 | One use case, one file, with its endpoint and validator | None of the use cases exist |
| ADR-0028 | Every model call goes through the core; routing decided before the first call | Routing for `trigger-run` is not decided |
| BR-TRIGGER-IS-NOT-PUBLICATION | Disabled start, independent grants, once per occurrence, no late run, distinct outcomes, uncertain delivery checked | Nothing exists |
| BR-TELEGRAM-JOB-POLICY (existing family Agenda schedules) | Authority, fences and occurrence keys stay as they are | Regression test must prove it |

## Counts toward acceptance

The four boxes of the issue, as listed in the spec. Not counted, and listed as gaps in `evidence.md`: a web screen for triggers (the endpoints exist), a real delivery channel for publication (the sink port exists; the default reports that no channel is configured), moving any existing timer, and live model verification.
