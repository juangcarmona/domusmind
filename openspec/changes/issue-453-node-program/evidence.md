# Evidence: issue 453, node program and Operation module

<!-- pdac-scope: none reason="Verification evidence for the implementation of ADR-0019; behaviour is cited in the spec." -->

All commands ran in the worktree on branch `claude/epic-442-node` with `-m:1 --disable-build-servers -nodeReuse:false` and
`DOMUSMIND_TEST_POSTGRES='Host=127.0.0.1;Port=55447;Database=postgres;Username=postgres'` (local pgvector container).
Nothing ran on a real machine and no real inventory, host or address is in the repository.

## Commands and results

| Command | Result |
| --- | --- |
| `dotnet build DomusMind.slnx --configuration Release --no-incremental` | 0 errors, 18 warnings |
| `dotnet test DomusMind.slnx --configuration Release --no-build` | Api 329, Application 563, Analyzers 34, Architecture 50 (1 skipped), Domain 257, Infrastructure 410 (10 skipped), Node 136: 0 failed |
| `prodshape validate` | 0 errors, 4 warnings across 868 artifacts (the 4 pre-existing PRODUCT111 draft warnings) |
| `prodshape citations verify --provider openspec` | 68 documents, 952 current, 0 stale, 0 tampered, 0 unresolved |
| `prodshape citations verify docs/architecture` | 187 current, 0 stale, 0 tampered, 0 unresolved |
| `arcshape validate --links --citations` | exit 0: 12 arc42 sections valid, 187 ProductShape citations verified (run after `npm ci --ignore-scripts` in this worktree; `node_modules` is git-ignored) |
| `scripts/check-broken-architecture-fixture.sh` | exit 0: DMARCH001, 003, 005, 006 on the broken module, DMARCH004 on the contracts fixture, DMARCH002 on the borrower fixture |
| `scripts/check-module-baseline-only-shrinks.sh` | exit 0: "The module baseline did not grow compared with origin/main." |

Slice 5 Red: commit `test: agent group, change confirmation rules ...` did not compile for the right reason only (missing `IOperatorAgentGate`, `ProposeChange`, `ConfirmChange`, `RequestChange`). Green: 116 tests in the Operation namespace of `DomusMind.Api.Tests` pass, including 15 handler tests (`AgentPathTests`), 7 endpoint cases (`AgentEndpointTests`) and 3 end-to-end tests on PostgreSQL (`NodeCoreEndToEndPostgreSqlTests`), none skipped.

## Build warnings

18 against the baseline of 18 from #473 and #474: no new warning. They are NU1902 and NU1903 package advisories and ASPIRE004 on AppHost and Deployment; none comes from the Operation module, the node projects or an analyzer.

## Skipped tests

Architecture: the removal-ledger reconciliation test (waits for the ADR-0027 ledger). Infrastructure: 10 live or integration tests that need external services or credentials; none touch this change. The PostgreSQL-gated Operation tests (migration and end to end) ran against the local container, not skipped.

## What the end-to-end test proves

`NodeCoreEndToEndPostgreSqlTests` runs the real poller, readers, action runner and reporter of `DomusMind.Node` with a fake unit control and probe against the real Operation module on a migrated PostgreSQL database, over mutual TLS with a runtime-generated CA:

- enrolment with a one-time token binds the certificate; an enrolled node that was never observed shows `LastSeen` with no observation;
- a reading is refused without a grant, queued with one, answered by the node and shown as `Observed` with source `node:node-a/uptime` and an age;
- a restart proposal without a grant is refused and the node is not asked;
- with a grant and one confirmation the restart is queued once, runs once and is `Completed` with outcome `Succeeded`; a second request with the same confirmation is refused;
- a restart whose state the node cannot confirm is `Unknown` and runs once even after an hour passes and more polls;
- a node that stops reporting is `Unknown` and keeps the time of its last observation.

## Doc claims checked against the code

| Claim | Evidence |
| --- | --- |
| Three route groups: `/api/operation` (policy `OperationOperator`, role claim `operator`), `/api/agent/operation` (work token, then gate), `/node/*` (mutual TLS listener) | `OperationModule.MapOperationEndpoints`, `OperationPolicies`, `NodeBoundaryStartupFilter`; `AgentEndpointTests`, `NodeEndpointTests` |
| The agent group has no route that confirms; confirming is operator-only | `AgentEndpointTests.Confirming_is_an_operator_call_and_the_agent_group_cannot_confirm` |
| An unrecognised caller gets `can_only_observe` and no handler runs | `OperatorAgentGateFilter`; default gate test over all four agent routes |
| Proposal stores nothing; confirmation recorded only for the same text; request needs a live, unused confirmation and a usable grant; confirmation used in the same save | `AgentPathTests`; `RequestChange.Handler` |
| `ConfirmationLifetime` ten minutes by default | `OperationOptions` |
| Five readings and one action in the closed catalogue | `NodeCatalogue` |
| Poll every 30 seconds, backoff 2 seconds to 5 minutes with jitter | `NodeHost.cs` lines 15 and 96 |
| Freshness window 15 minutes; labels Observed, LastSeen, Unknown, Configured | `OperationOptions.FreshnessWindow`, `Freshness.Of`, `FreshnessTests` |
| Expired reading lease returns to the queue, expired action becomes Unknown | `LeaseExpiry` |
| Logs: source-generated, event IDs 5301 to 5306 unique, no exception text; metrics written atomically to a `.prom` file | `NodeLog.cs`, `JsonLineLoggerProvider.cs`, `NodeMetrics.cs` (temp file then move), `LoggerMessageEventIdTests`, `NodeTelemetryTests` |
| Node assemblies reference no core assembly | `OperationModuleTests` and the node architecture tests (non-zero targets) |
| Two module assemblies, rules 001 to 003, 005, 006 clean on both without suppression | clean Release build; `architecture/suppressions.md` empty |
| Native AOT binary links on the development machine | slice 1 and 3 results in `tasks.md`; not re-run in slice 5 (no change to the node projects) |

## Open gaps

All are recorded in section 11 of the architecture documentation.

- Certificate renewal is not built.
- The agent group `/api/agent/operation` requires the work token policy (`AgentWorkAccess.Policy`). `IOperatorAgentGate` decides from the token subject (`AgentWorkAccess.SubjectOf`): the registered `AuthorityOperatorAgentGate` re-derives the principal through `IAgentAuthority` on every call and admits only a live claim whose tools hold `operate_nodes`. No catalogue agent holds that tool yet, so every caller is refused until the operator's agent is defined. Open gap: the requesting member is not checked for the operator role (the role is a login claim, not a member record).
- The operator role claim `operator` is a choice; the product model names no role.
- No operator screens; the change text is English only.
- Confirmation lifetime is an assumption (ten minutes); no test races two concurrent requests with one confirmation.
- No `RenewLease`; leases are swept on claim and list, not by a background service.
- Enabling the node listener replaces URL binding for the host.
- Observations have no retention; the poll interval is not configurable.
- The unit file, the polkit rule and the system-call filter are tested as text only; Prometheus and Loki have not read the outputs.
- Retiring the Rust observer is an operator step.

## Fix round 1

| Finding | Change | Test |
| --- | --- | --- |
| Unit `ExecStart` used `run --config <path>`, which the program rejects with exit 2 | `ExecStart=... run /etc/domusmind-node/node.json` | `DeployFilesTests.The_exec_start_arguments_are_accepted_by_the_program_and_not_rejected_as_usage` feeds the unit's arguments to `NodeHost.RunAsync` |
| Host header could match node routes on the household listener (refused only by accident, as an unhandled 500) | `NodeBoundaryMiddleware` answers 404 for `/node` on any other local port; the comment in `OperationModule` now says the host filter is not the boundary | `NodeEndpointTests.A_spoofed_host_header_does_not_make_the_household_listener_serve_node_routes` |
| `IPAddressDeny=any` blocks DNS, so a hostname `coreUrl` could never resolve | Documented in the unit; `node.example.json` uses the allowed IP literal; the core certificate needs an IP SAN | `The_example_core_url_is_the_allowed_ip_literal_because_the_unit_cannot_resolve_names` |
| Textfile unreadable by the collector (`UMask=0077`) | File mode 0640; the directory is set to 0750 with chmod after creation, because mkdir applies the umask (0700 under `UMask=0077`) and an existing directory is corrected too; the collector user joins the group `domusmind-node` (documented in the unit) | `The_textfile_and_its_directory_are_group_readable_...` |
| `node_` prefix collides with node_exporter | Metrics renamed `domusmind_node_*` (code, tests, architecture 08 and 11, change documents) | `Every_metric_uses_the_domusmind_node_prefix_...` |
| `ReportResult` doc comment contradicted the code | Comment now states that Queued accepts a result (a reading whose lease expired goes back to the queue) | none needed |
| `ListNodes` sweep could raise `DbUpdateConcurrencyException` | `LeaseExpiry.SweepAsync` treats a concurrency conflict as best effort and detaches only the swept requests, so the node entity tracked by the claim keeps its `LastSeenAt` update (the claim own final save still has no conflict handling, recorded as open) | existing claim and list tests |
| Null dictionary value gave a 500 | Validator refuses null keys, values and policy fields | `ResultTests.A_result_with_a_null_value_is_invalid_and_does_not_throw` |
| `NodeEnrolled` (5306) never logged | `enrol` writes the JSON line through `NodeLog.NodeEnrolled` | `NodeHostTests.Enrol_sends_the_token_and_never_prints_it` parses the line |

Remaining, deliberately not changed:

- `RequestPoller` drops the rest of a batch when a report fails after an action ran; the stored result is not re-sent, so the core shows Unknown (safe). The late-result path is exercised only by core tests.
- The agent `ListNodes` projection still includes `GrantSummary.ReviewedBy`; a separate agent projection is a follow-up.
- The native AOT link was not re-run in this round; the changes are small managed edits.
- `src/backend/DomusMind.Node/bin/Debug` holds a stale build output (untracked, ignored); it is not part of the evidence.
- `ListNodes` still sweeps leases (a write inside a query); a background sweeper replaces it with the lease renewal work already listed above.
- `DeployFilesTests` ExecStart test reads the real `/etc/domusmind-node/node.json` when it exists; a temporary config path would make it hermetic. With a cancelled token it does not poll, but it may throw `OperationCanceledException` instead of returning.
- `ClaimRequests` final `SaveChangesAsync` has no `DbUpdateConcurrencyException` handling, so a conflict there returns a 500.
