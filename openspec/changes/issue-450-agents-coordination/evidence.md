# Evidence for issue #450

Branch `claude/epic-442-agents`, worktree `epic-442-build`. Commands ran with `-m:1 --disable-build-servers -nodeReuse:false` and `DOMUSMIND_TEST_POSTGRES` pointing at the local pgvector container `epic442-pg` (port 55447). End-to-end tests create and drop their own databases with `Pooling=false`.

Verdict: **first bounded collaboration built (Owl delegates to Beaver, one attributed answer) with recorded gaps**. Acceptance item 1 and the cancellation, shared-budget and duplicate parts of item 2 are met in tests of the real `Program.cs`. Items 3 and 4 of the issue (reviewed use cases for sync versus async, research and factory integrations) are out of this slice and untouched. Gaps are listed below and in [section 11](../../../docs/architecture/11-risks-and-technical-debt/README.md#agents-coordination-slice-issue-450).

## Commands and results

| Command | Result |
| --- | --- |
| `dotnet build DomusMind.slnx --configuration Release` | 0 warnings, 0 errors |
| `dotnet test DomusMind.slnx` | Agents.Host 30 passed, 1 skipped (real model); Api 296; AppHost 24; Application 563; ArchitectureAnalyzers 34; ArchitectureTests 94; Domain 257; Infrastructure 414 passed, 10 skipped (external services); Knowledge 132 passed, 1 skipped (real embeddings); Platform 60 passed after the fix below. The first full run had one Platform failure (flaky ordering, fixed); Platform was then re-run three times, 60 passed each time. The rest of the solution was not re-run after that test-only change |
| `npx -y @prodshape/cli@0.22.0 validate` | 0 errors, 4 warnings across 868 artifacts, all pre-existing (PRODUCT105, three PRODUCT111) |
| `npx -y @prodshape/cli@0.22.0 citations verify --provider openspec` | 77 documents current (45 bound, 32 exempt, 0 unclassified); 979 citations current, 0 stale, 0 tampered, 0 unresolved |
| `npx -y @prodshape/cli@0.22.0 citations verify docs/architecture` | 182 citations current, 0 stale, 0 tampered, 0 unresolved |
| `npx --no-install arcshape validate --links --citations` | exit 0; "Valid arc42 documentation: 12 sections"; 182 citations verified |

Web checks do not apply: no web project changed.

## Warnings against the baseline

0 warnings in the Release build, as at the end of #448. No suppression was added.

## End-to-end runs (real `Program.cs`, real agents host, PostgreSQL)

| Scenario | Test | Result |
| --- | --- | --- |
| Two parts, one attributed answer | `Two_parts_come_back_as_one_answer_that_names_who_did_each_part` | Pass: Owl's answer, contributions `beaver:part-1` and `beaver:part-2` completed, two child items |
| One part failing | `One_part_failing_leaves_a_visible_gap_and_the_answer_does_not_claim_to_be_complete` | Pass: part failed, answer says it is not complete |
| Cancel while parts run | `Cancelling_while_a_part_runs_shows_no_answer_and_starts_nothing_new` | Pass: `cancelled`, no answer, no item completed |
| Same request twice | `The_same_request_twice_creates_one_request_and_one_child_per_part` | Pass: one root, two children |
| Grant revoked before the answer | `A_grant_revoked_before_the_answer_means_no_answer_is_shown` | Pass: ends `expired`, no answer |

Red commit `test: End-to-end coordination ...` failed 3 of 5 with the request stuck `claimed` and both parts `pending` (the host had one claim loop). Green is `feat: Run several claim loops ...`.

## Skipped tests and why

- `RealModelTests` needs `DOMUSMIND_REAL_MODEL_ENDPOINT`, which is not set. The real-model round trip is **not** done.
- Knowledge real-embedding test: same variable, not set.
- 10 Infrastructure tests need external services; existing skips.
- No Platform, Api or Agents.Host coordination test is skipped.

## Gaps

See the table in section 11. Main ones: budget figures are chosen defaults; `IAgentGrants` has one implementation, `RequestGrants`, which reads the request's own grant and is not a named grant store (`src/backend/DomusMind.Modules.Platform/Agents/RequestGrants.cs:12`); memory and handoff routes still use `IWorkRequesters`; no test saturates the claim loops; Beaver's own tool loop with a model is not run end to end; no stop switch for all agents; skill store is #449; hosted endpoints cannot be selected.

## Acceptance checklist (issue #450, this PR's focus)

Status: **covered** = met in code and a test that runs; **partial** = met in part, gap named; **missing** = not in this PR.

| # | Item | Status | Evidence |
| --- | --- | --- | --- |
| A1 | Owl delegates admitted family work to specialist contracts and returns attributed typed results; an animal name does not select authority | covered | Agent authority derived from the catalogue and grants, not the host's text (`src/backend/DomusMind.Modules.Platform/Agents/AgentAuthority.cs:33`); catalogue `src/backend/DomusMind.Modules.Platform/Agents/AgentCatalogue.cs`; delegation `src/backend/DomusMind.Modules.Platform/Agents/DelegateWork.cs`; typed tools `src/backend/DomusMind.Agents.Host/Running/ToolSet.cs:30`; end-to-end `tests/backend/DomusMind.Agents.Host.Tests/CoordinationEndToEndTests.cs:17` |
| A2a | Composed request preserves actor/audience, topic focus, shared budgets and cancellation | covered | Shared budget charged in one conditional UPDATE (`src/backend/DomusMind.Modules.Platform/Queue/WorkQueue.ModelCalls.cs:23`, `WorkQueue.cs` `TrySpendAsync` line 18 of budget file); cancel tree (`src/backend/DomusMind.Modules.Platform/Queue/WorkQueue.Tree.cs:140`); test `Cancelling_while_a_part_runs_shows_no_answer_and_starts_nothing_new` (`CoordinationEndToEndTests.cs:48`) |
| A2b | Failure or uncertain delivery cannot create a duplicate effect | covered for delegation, partial for the rest | Same request twice gives one root and one child per part (`CoordinationEndToEndTests.cs:69`); `CoreClient` maps 409/401/404 to "no longer live" (`src/backend/DomusMind.Agents.Host/Core/CoreClient.cs:94`). Not covered: memory and handoff routes still use `IWorkRequesters` (gap) |
| A3 | Synchronous versus durable asynchronous collaboration follows reviewed use cases and delivery guarantees | missing | Not in this PR's focus. Only the Owl-to-Beaver child path (durable work items with a lease) exists; no reviewed sync-versus-async use-case matrix was written. Open decision in the issue, carried to a later slice |
| A4 | Research and development/factory integrations keep separate capabilities and human decision gates; family roles do not activate the operator Pack | missing | Not in this PR's focus. `AgentCatalogue` lists only the family agents used here; no research or factory capability was added (none should be active). Carried to a later slice |

## Decisions taken from the docs

- First bounded collaboration: Owl delegates to Beaver, one attributed answer, read from the agents L3 view and ADR-0028 (`docs/architecture/09-architecture-decisions/` and `docs/architecture/05-building-block-view.md`).
- Routing decided once before the first model call of a root; document-derived runs stay local-only, and a hosted-only configuration refuses with `no_allowed_endpoint` (`src/backend/DomusMind.Modules.Platform/Agents/ModelRouting.cs:20`, ADR-0028 decisions 3 and 4).
- Only granted tools are enforced in the core; the host gets a `ToolSet` built from the granted tools (`ToolSet.cs:30`).
- Budget figures are chosen defaults, not taken from an ADR. Recorded as a gap, not a decision.

## Operator steps

- To run the real-model round trip: set `DOMUSMIND_REAL_MODEL_ENDPOINT`, `DOMUSMIND_REAL_MODEL_KEY` and `DOMUSMIND_REAL_MODEL` (see `tests/backend/DomusMind.Agents.Host.Tests/RealModelTests.cs:11`), then run `dotnet test` on the Agents.Host tests. Not run in this PR.
- Tests need the local PostgreSQL container: `DOMUSMIND_TEST_POSTGRES='Host=127.0.0.1;Port=55447;Database=postgres;Username=postgres'`. Do not stop or remove `epic442-pg`.

## Re-run of this evidence (this session)

- `dotnet build DomusMind.slnx --configuration Release -m:1 --disable-build-servers -nodeReuse:false`: 0 warnings, 0 errors.
- `dotnet test DomusMind.slnx` (same flags, PostgreSQL enabled): exit 0. Agents.Host 30 passed, 1 skipped; Api 296; AppHost 24; Application 563; ArchitectureAnalyzers 34; ArchitectureTests 94; Domain 257; Infrastructure 414 passed, 10 skipped; Knowledge 132 passed, 1 skipped; Platform 60. Skips are the real-model and real-embedding tests (env variable unset) and the external-service Infrastructure tests.
- `prodshape validate`: 0 errors, 4 warnings (PRODUCT105 and PRODUCT111, pre-existing draft confidence).
- `citations verify --provider openspec`: 77 current, 0 unclassified; 979 citations current.
- `citations verify docs/architecture`: 182 current, 0 stale, 0 unresolved.
- `arcshape validate --links --citations`: "Valid arc42 documentation: 12 sections"; 182 citations verified.
- Scan counts: non-zero assertions guard the agent route and host scans (`tests/backend/DomusMind.ArchitectureTests/AgentRouteGroupTests.cs:17,32`; `AgentsHostTests.cs:20-21`), so they cannot pass over zero files.

## Fix round 1

- Unknown delegation key now answers 422 (`CallStatus.Unprocessable`); the host maps it to `ToolOutcome.NoSuchPart` and tells the model "no such part". 404 still means a lost item and stops the run. Tests: `ToolSetTests.An_unknown_delegation_key_is_a_plain_answer_to_the_model_and_does_not_stop_the_run`, `WorkTreeTests` read of `no-such-key`.
- Default model-call budget raised from 6 to 12 (a two-part run with tool-using Beavers needs about 7); reasoning in section 11.
- The document mark moved out of the `SearchKnowledge` query handler into the agent route, after dispatch (ADR-0001).
- New architecture test `Module_agent_routes_require_the_work_token_policy_and_read_the_subject_from_the_token` covers every `/api/agent/` route in all non-Platform modules (non-vacuous count asserted).
- Refused children-budget spend now deletes the inserted child row, so an ambient transaction leaves nothing behind. `ModelRouting.Decide` lost its unused `input`. Cancellation test asserts no child created after `cancelled_at`; revocation test renamed to say it drives the seam. Section 11 updated (token metering sentence, parts running after a terminal root, host clock skew).
- Verified: `dotnet build DomusMind.slnx -c Release` 0 warnings, 0 errors; full `dotnet test` passed with `DOMUSMIND_TEST_POSTGRES` set (Platform.Tests re-run after the budget assertion update: 60/60); prodshape validate (0 errors), both citation checks and arcshape validate clean of errors.
