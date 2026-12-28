# Design

<!-- pdac-scope: none reason="Architecture and implementation plan; the proposal and spec own product citations." -->

Governing sources: UC-MANAGE-WORK-TRIGGER, FR-WORK-TRIGGERS, LC-WORK-TRIGGER, BR-TRIGGER-IS-NOT-PUBLICATION, BR-AGENT-WORK-IS-GRANTED, BR-TELEGRAM-JOB-POLICY (family schedules stay), ADR-0017, ADR-0018, ADR-0022, ADR-0023, ADR-0024, ADR-0025, ADR-0026, ADR-0028, arc42 sections 05, 06, 08 and 11.

## Placement

Triggers live in `DomusMind.Modules.Platform` (schema `platform`, same `PlatformDbContext`), beside the queue they use. ADR-0018 lists scheduled triggers as durable work of that module and no document gives them another home. Contracts that other modules implement (`IJobSource`, `IPublicationSink`) live in `DomusMind.Modules.Platform.Contracts`. The household Agenda source is implemented in the core (Application), because Calendar is not a moved module.

## Model

`WorkTrigger`: household, job, source (module and record), schedule (daily at a local time), IANA time zone, state (`disabled`, `enabled`, `paused`, `removed`), owner and previous owner, revision, three grants (source, execution, publication; all false at creation), the last local date handled (fence), the time it was enabled and the last summarised source version.

`TriggerOccurrence`: trigger, origin (`scheduled`, `manual`, `retry`), a unique key per trigger (`s:<local date>`, `m:<id>`, `r:<retried occurrence id>`), due time, status, result, cause, owner, trigger revision, the grants it ran under, work item, source version, draft text and delivery (state and claim).

A unique index on (trigger, key) is the once-only rule: it holds across restarts, processes and owners because none of them is part of the key. A partial unique index allows one active (`pending` or `running`) occurrence per trigger, so two occurrences never run together.

## Life of a scheduled occurrence

1. The hosted `TriggerScheduler` scans enabled triggers every few seconds. For each, `TriggerTiming` finds the latest local date whose slot is due, after the enable time and after the date fence. A nonexistent local time yields no slot (skipped); an ambiguous one uses the first instant, so it has one key.
2. In one transaction with a row lock on the trigger, it re-checks the revision and fence, inserts the occurrence and advances the fence. Not started within 30 minutes (`StartWindow`), or another occurrence active: it is inserted as `did_not_run` with a cause (`start_window_passed` with unknown cause, or `overlap`). Only the latest due slot is recorded after a long stop; there is no backlog.
3. The runner takes a `pending` occurrence with a conditional update, re-checks trigger state and revision, owner membership and grants, asks the source, and decides: `not_allowed`, `source_unavailable`, `nothing_new` (no work, no model) or queue a `trigger-run` work item with the idempotency key `trigger-occurrence:<id>` in the same transaction as the status change.
4. The completion step reads the work item of `running` occurrences: a completed item stores the draft and, for scheduled and retry occurrences, advances the last summarised version; a failed, expired or cancelled one becomes `did_not_run` with the queue's code as cause.
5. A pending occurrence left by a crash is picked up on the next scan; the idempotency key makes a second enqueue return the same item.

## Decisions the documents do not give (minimum, recorded)

- The start window is 30 minutes, the only figure in the model for scheduled work (BR-TELEGRAM-JOB-POLICY).
- Only daily schedules at a local time are supported; weekly or other rules are not specified for work triggers.
- A manual run does not advance the summarised version, so it cannot make the next scheduled run report "nothing new" on its own.
- Ownership: one owner who must be a member of the household. Transfer sets the previous owner; rollback restores it once. Both only change who is told about future occurrences.
- The person responsible is told by the occurrence list (`needsAttention`), a pull; no push channel exists.
- The operator is a signed-in household member with the `operator` role, the same claim the Operation module uses. A trigger belongs to the operator's household.

## Agent work

`trigger-run` items have no requester. `AgentAuthority` derives a principal for them with an empty tool set and no member, so every typed tool route refuses (`RequireTool`) and the host receives no tools. The model is reached only through the core gateway with `local_only` routing. The input is the instruction and the bounded source content the core read itself; the host never reads the source.

## Publication

Publishing one occurrence is a person's request (`POST .../publish`), needs the publication grant, a completed draft and a delivery that is not claimed. The claim is a conditional update before the send; `IPublicationSink` reports delivered, failed or uncertain. An uncertain delivery is checked with `CheckAsync` before a new send; if the check cannot tell, nothing is sent. The default sink sends to every registered publication channel with the audience of the job; the follow-up change `issue-452-trigger-delivery` adds the internal chat channel (the creator's Notices thread). A host with no channel reports that none is configured.

## Rollback

Pause or remove one trigger; others are unaffected. The Telegram receiver and the existing schedulers are not touched. Schema rollback needs the reviewed migration and a backup.

## Rules settled during review

- A pending occurrence whose start window has passed is recorded as `did_not_run` with `start_window_passed`; it is never run late.
- Resuming a trigger sets its enable time to now, so slots that fell while it was paused are not run.
- The source grant is checked again after the source is read; a grant revoked during the read stops the run.
- Draft text is shown to the occurrence owner and the trigger owner only; other household operators see that a draft exists.
