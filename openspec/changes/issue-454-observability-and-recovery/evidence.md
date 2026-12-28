# Evidence

<!-- pdac-scope: none reason="Validation record and operator steps; product behavior is cited in the spec delta." -->

## Development acceptance

- [x] Synthetic marker absent from request logs and traces: `tests/backend/DomusMind.ArchitectureTests/DeferredObligationTests.cs:69`.
- [x] API span processor drops URL, header and exception content: `tests/backend/DomusMind.Api.Tests/Telemetry/ApplicationTelemetryTests.cs:51`.
- [x] Node log and metric marker checks: `tests/backend/DomusMind.Node.Tests/Telemetry/TelemetryPrivacyTests.cs:21`.
- [x] Core chooses a local endpoint and never falls back to hosted on local failure: `tests/backend/DomusMind.Api.Tests/ModelGateway/ModelGatewayTests.cs:126`.
- [x] Older Knowledge data is restored while the removal ledger remains current; reads close until reconciliation: `tests/backend/DomusMind.Knowledge.Tests/RemovalReconciliationTests.cs:95`.

## Commands

- `dotnet build DomusMind.slnx --configuration Release -m:1 --disable-build-servers -nodeReuse:false`: pass, zero warnings and zero errors.
- `dotnet test DomusMind.slnx --configuration Release -m:1 --disable-build-servers -nodeReuse:false`: pass, 2,090 passed, 12 skipped, zero failed across 11 test projects.
- `dotnet test tests/backend/DomusMind.Api.Tests/DomusMind.Api.Tests.csproj --configuration Release --filter FullyQualifiedName~A_failed_local_call_never_retries_on_a_configured_hosted_endpoint -m:1 --disable-build-servers -nodeReuse:false`: pass, 1 test.
- `npm_config_cache=/tmp/domusmind-npm npx -y @prodshape/cli@0.22.0 validate`: pass.
- `PATH=/tmp/issue454-tools/node_modules/.bin:$PATH npm_config_cache=/tmp/domusmind-npm npx -y @prodshape/cli@0.22.0 citations verify --provider openspec`: pass; OpenSpec CLI installed only under `/tmp`.
- `npm_config_cache=/tmp/domusmind-npm npx -y @prodshape/cli@0.22.0 citations verify docs/architecture`: pass.
- `npm_config_cache=/tmp/domusmind-npm npx -y markdownlint-cli2@0.23.3 'openspec/changes/issue-454-observability-and-recovery/**/*.md'`: pass, zero issues.

## Decisions and limits

- ADR-0024 and ADR-0025 require marker checks and content-free request logging. The API and node checks cover their own paths; a production collector has not been measured.
- ADR-0028 requires core selection before the first call and local-only processing for any run that may reach documents. Hosted selection is currently unavailable without manager choice. A local failure cannot trigger a hosted retry.
- ADR-0027 requires ledger, core, then agents restore order, with reconciliation before reads reopen. The local drill restores Knowledge data, not the agents database.
- `QR-PLATFORM-RECOVERY` delegates recovery time and backup schedule to deployment; `QR-PLATFORM-TELEMETRY-PRIVACY` delegates retention to deployment. No numeric target is assumed.

## Operator steps and gaps

- Verify the actual OTLP metrics, traces and logs backends, ownership, retention and independent alert delivery; development Aspire diagnostics alone do not identify production storage.
- Record the configured local model and LiteLLM routes, endpoint isolation, budgets and no-fallback result without exposing keys or prompts.
- Supervise a full cold boot, remote Codex access, one authorized Telegram receiver and service-down visibility. Record measured recovery times and owner acceptance.
- Verify off-host backups and a restore in ledger, core, agents order; confirm removal denial and approval rechecks. Arrange key custody and any disruptive drill with the operator.
- Existing marker tests do not yet cover every platform module or a complete external collector path. The current Knowledge fixture is a local database drill, not an off-host disaster recovery result.
- The added routing test qualifies behavior already implemented in the gateway and passed on its first run; it did not provide a failing Red step.
