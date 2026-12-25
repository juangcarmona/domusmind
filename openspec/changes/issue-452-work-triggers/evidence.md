# Evidence

<!-- pdac-scope: none reason="Verification record; the proposal and spec own product citations." -->

## Result

Head built and tested on 2026-12-25 against PostgreSQL 17 (local container).

| Check | Result |
| --- | --- |
| `dotnet build DomusMind.slnx -c Release -m:1 --disable-build-servers -nodeReuse:false` | 0 warnings, 0 errors |
| `dotnet test DomusMind.slnx` | all passed: Domain 257, ArchitectureTests 110, ArchitectureAnalyzers 34, Node 136, Application 563, Platform 60, AppHost 24, Api 534, Agents.Host 34 (1 skipped, existing), Knowledge 132 (1 skipped, existing), Infrastructure 428 (10 skipped, existing) |
| `prodshape validate` | no errors apart from PRODUCT069 (the local run has no OpenSpec CLI); warnings are existing draft artifacts |
| `prodshape citations verify --provider openspec` | 1015 citations, 1015 current, 0 unresolved |
| `prodshape citations verify docs/architecture` | 190 citations, 190 current |

The work-trigger tests number 51 in `DomusMind.Api.Tests/Platform` (management 12, schedule, source, retry, ownership, publication, production host) plus 2 in `AgendaJobSourceTests`; they were run three times without a flaky result.

## Acceptance of #452

| Box | Evidence |
| --- | --- |
| Source change and no news kept; readiness separate from no eligible work | `WorkTriggerSourceTests`, `AgendaJobSourceTests`: `summarised`, `nothing_new`, `source_unavailable`, `not_allowed` are distinct results |
| New schedules disabled; preview runs nothing; manual run uses no slot | `WorkTriggerManagementTests`, `WorkTriggerScheduleTests` |
| Overlap, repeated and missed slots, DST, pause and restart, ownership with one owner | `WorkTriggerScheduleTests`, `WorkTriggerRetryTests`, `WorkTriggerOwnershipTests` |
| Source, execution and publication grants independent; household Agenda schedules keep their rules | `WorkTriggerManagementTests`, `WorkTriggerSourceTests`, `WorkTriggerPublicationTests`; no existing timer or Telegram schedule file was changed, and the existing Application and Infrastructure suites pass |

Production path: `WorkTriggerProductionHostTests` starts the real `Program.cs` host and checks the routes (401, 403, 200), the hosted `TriggerScheduler` and the Agenda `IJobSource`.

## Code

`src/backend/DomusMind.Modules.Platform/Triggers/`, `src/backend/DomusMind.Modules.Platform/Persistence/WorkTrigger.cs`, `TriggerOccurrence.cs`, `TriggerConfigurations.cs`, migration `20261225090441_AddWorkTriggers`, `src/backend/DomusMind.Application/Features/Calendar/AgendaJobSource.cs`, `src/backend/DomusMind.Modules.Platform.Contracts/TriggerContracts.cs`.

## Adversarial review

Every handler filters by household; the Agenda source refuses a record that is not the caller's household; a scheduled run has no member and no tool and its model routing is `local_only`. Defects found and fixed: a pending occurrence could run after its window, a grant revoked during the source read did not stop the run, and draft text was visible to any household operator. Not fixed and recorded: no cap on triggers per household, and the second authority check between claim and send is not tested.

## Gaps

Listed in `docs/architecture/11-risks-and-technical-debt/README.md#work-triggers-slice-issue-452`: delivery to the internal chat is done by the follow-up change `issue-452-trigger-delivery` for operator-only results; Telegram delivery and family audiences are not built, no web screen, only daily schedules and one job, no push to the person responsible, no live model run, retention, the transaction decorator.

## Operator steps

None.
