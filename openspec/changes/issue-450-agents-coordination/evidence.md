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

See the table in section 11. Main ones: budget figures are chosen defaults; named grants do not exist (the revocation test uses a stand-in for `IAgentGrants`); memory and handoff routes still use `IWorkRequesters`; no test saturates the claim loops; Beaver's own tool loop with a model is not run end to end; no stop switch for all agents; skill store is #449; hosted endpoints cannot be selected.
