# Evidence: issue 453, node program and Operation module

<!-- pdac-scope: none reason="Verification evidence for the implementation of ADR-0019; behaviour is cited in the spec." -->

All commands ran in the worktree on branch `claude/epic-442-node` with `-m:1 --disable-build-servers -nodeReuse:false` and
`DOMUSMIND_TEST_POSTGRES='Host=127.0.0.1;Port=55447;Database=postgres;Username=postgres'` (local pgvector container).
Nothing ran on a real machine and no real inventory, host or address is in the repository.

## Commands and results

| Command | Result |
| --- | --- |
| `dotnet build DomusMind.slnx --configuration Release --no-incremental` | 0 errors, 18 warnings |
| `dotnet test DomusMind.slnx --configuration Release --no-build` | Api 327, Application 563, Analyzers 34, Architecture 50 (1 skipped), Domain 257, Infrastructure 410 (10 skipped), Node 132: 0 failed |
| `prodshape validate` | 0 errors, 4 warnings across 868 artifacts (the 4 pre-existing PRODUCT111 draft warnings) |
| `prodshape citations verify --provider openspec` | 64 documents, 942 current, 0 stale, 0 tampered, 0 unresolved |
| `prodshape citations verify docs/architecture` | 182 current, 0 stale, 0 tampered, 0 unresolved |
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
| Three route groups: `/api/operation` (policy `OperationOperator`, role claim `operator`), `/api/agent/operation` (gate), `/node/*` (mutual TLS listener) | `OperationModule.MapOperationEndpoints`, `OperationPolicies`, `NodeBoundaryStartupFilter`; `AgentEndpointTests`, `NodeEndpointTests` |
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
- `IOperatorAgentGate` is default-deny; the real gate arrives with the agents host (ADR-0022).
- The operator role claim `operator` is a choice; the product model names no role.
- No operator screens; the change text is English only.
- Confirmation lifetime is an assumption (ten minutes); no test races two concurrent requests with one confirmation.
- No `RenewLease`; leases are swept on claim and list, not by a background service.
- Enabling the node listener replaces URL binding for the host.
- Observations have no retention; the poll interval is not configurable.
- The unit file, the polkit rule and the system-call filter are tested as text only; Prometheus and Loki have not read the outputs.
- Retiring the Rust observer is an operator step.
