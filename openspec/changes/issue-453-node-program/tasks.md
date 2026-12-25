# Tasks

<!-- pdac-scope: none reason="Procedural implementation checklist for ADR-0019, ADR-0023 and ADR-0026; behaviour is cited in the spec." -->

Every command uses `-m:1 --disable-build-servers -nodeReuse:false` and `DOMUSMIND_TEST_POSTGRES='Host=127.0.0.1;Port=55447;Database=postgres;Username=postgres'`. Each slice is Red then Green. During a slice build and test only the affected projects; the whole solution is built and tested once at the end of the slice. Before Red tests: confirm acceptance criteria and check that every architecture scan finds a non-zero number of targets.

## 1. Node protocol, closed catalogue and policy guard

- [x] 1.1 Red: tests for the guard as a pure function (listed reading allowed; unlisted reading, unlisted unit, changed argument, extra field, malformed or unreadable policy all refused; policy version and hash reported, contents never), catalogue constants, JSON source-generation round trip, and an architecture test that the Node assemblies reference no core assembly (non-zero targets).
- [x] 1.2 Create `DomusMind.Node.Protocol` and `DomusMind.Node` (AOT-compatible, analyzers at zero warnings), `DomusMind.Node.Tests`; add to `DomusMind.slnx`.
- [x] 1.3 Implement catalogue, policy model and loader, guard. Check `dotnet publish -p:PublishAot=true` here; record whether the native link works.
  - Result (slice 1): `dotnet publish src/backend/DomusMind.Node -c Release` links natively on this machine with gcc (no clang), with zero AOT warnings; the 2.3 MB binary runs `check-policy`. Pass no `-p:PublishAot=true` on the command line: as a global property it also reaches the netstandard2.0 analyzers project and fails with NETSDK1207; the property is already set in the project file.
  - Policy entries use one `arguments` map (for example `unit`, `mount`) instead of a separate `unit` field; the guard compares the whole map.

## 2. Readers, action runner, reporter and operating records

- [x] 2.1 Red: reader parsers from fixture `/proc` text, action runner with a fake unit control (runs once per idempotency key, repeated key returns stored result, unconfirmed state gives Unknown and no retry, arguments come only from policy), reporter shape with source and time, telemetry marker-text test (no log line and no metric contains it), Prometheus text and JSON log format tests, unique `LoggerMessage` event IDs.
- [x] 2.2 Implement readers (real `/proc` adapters), `IUnitControl` (fixed process start, no shell), idempotency store, reporter, JSON logs and textfile metrics.
- [x] 2.3 Add `deploy/node/` unit file, polkit template and example policy and config; test that the unit file has the ADR-0019 directives and holds no secrets.
  - Result (slice 2): the polkit rule and the unit file are tested as text only; neither has been loaded by systemd or polkit on a machine (no real machine in this change). `/proc` stays fully visible in the unit (no `ProcSubset=pid`) because the readers need `/proc/meminfo` and `/proc/loadavg`. `SystemCallFilter` is set twice (allow `@system-service`, deny `@privileged @resources`) and only checked structurally; the filter is not exercised by a real run. `SystemctlUnitControl` is tested for argument building and failure paths, not against a live service manager.
  - Event IDs for the node are 5301 to 5304; the existing solution-wide uniqueness test covers them and `NodeTelemetryTests` guards against a vacuous scan.
  - The JSON log provider is a small own `ILoggerProvider` (not the console JSON formatter) so the format is testable against a `TextWriter` and carries only closed fields.
  - The reporter builds, counts and logs results; posting them to the core arrives with the poller (slice 3).

## 3. Identity, enrolment and request poller (mutual TLS)

- [x] 3.1 Red: against an in-process Kestrel test host with a runtime-generated test CA: client certificate presented and required, server validated against the configured anchor, unknown certificate refused, enrolment sends only the token and node name, backoff and retry when the host is down, no listening socket opened by the node, claim-guard-run-report loop with a fake catalogue handler.
- [x] 3.2 Implement Identity, enrolment command, poller with jittered backoff, program entry point, expiry metric.
- [x] 3.3 Local AOT publish and run (or record CI-only if the link is not possible here).
  - Result (slice 3): `dotnet publish src/backend/DomusMind.Node -c Release` links natively here with zero warnings (7.1 MB). `PublishedBinaryTests` runs that binary as a process against the in-process mutual TLS host (enrol, then a listed reading, then the metrics textfile); it runs when `DOMUSMIND_NODE_BINARY` names the published executable and otherwise returns without asserting. The first run found a real defect (`ProcessExit` cancelled a disposed source, exit 134); the entry point now uses `PosixSignalRegistration` for SIGTERM.
  - Wire routes are `/node/enrol`, `/node/claim` and `/node/results` (constants in `NodeRoutes`); slice 4 maps them in the core. Enrolment sends `{token, nodeName}` only. Revocation is not checked by the node (it cannot reach a responder); the core refuses disabled certificates.
  - `node.json` has no poll interval; the program polls every 30 seconds and backs off from 2 seconds to 5 minutes with jitter. Open: make the interval configurable if the operator needs it.
  - Not covered here: certificate renewal (ADR-0019 says "renewed before it expires"; this slice only reports `domusmind_node_certificate_expiry_days`). Recorded as a gap for slice 5 docs (section 11).

## 4. Core module: registry, grants, requests, observations

- [x] 4.1 Red: architecture tests (Operation assembly exists, DMARCH001 to 006 clean, DbContext maps only schema `operation`, `modules-not-yet-moved` unaffected); PostgreSQL-gated migration test (up, down, no pending model changes); handler tests for registry, enrolment token single use and expiry, grant review and definition-hash invalidation, request queueing rules, claim only with usable grant, revocation before claim, lease expiry (reading returns to queue, action becomes Unknown), result idempotency, freshness labels (Unknown, Configured, LastSeen, Observed).
- [x] 4.2 Create `DomusMind.Modules.Operation`, DbContext, migration, entities and the one-file use cases for operator and node groups; add the module composition call to `Program.cs` and the project lines to `DomusMind.slnx`.
- [x] 4.3 Mutual TLS endpoint: Kestrel client-certificate endpoint for the node group only, chain to the configured anchor, fingerprint to node mapping, unknown or disabled certificate refused before any handler.
  - Result (slice 4): 89 Operation tests in `DomusMind.Api.Tests` (handlers on an in-memory store, migration up/down/model parity and unique constraints on PostgreSQL, mutual TLS endpoint on two loopback listeners with a runtime-generated CA) plus 10 architecture tests. Red was commit `test: Operation module ...` (architecture tests failing on the missing assembly; Api tests not compiling).
  - Route groups: operator `/api/operation/*` (policy `OperationOperator`, role claim `operator`; the docs name no operator role, so this is the smallest reversible choice and a gap), node group `/node/*` bound with `RequireHost` to the node listener port only. `RequestReading` has a handler here; its agent endpoint arrives with slice 5.
  - Lease expiry is swept when a node claims and when nodes are listed; there is no background service. `RenewLease` is not built: the lease is fixed at 5 minutes by `Operation:LeaseDuration`. Gap.
  - Enabling `Operation:NodeEndpoint:Port` adds an explicit Kestrel `Listen`; in a host that binds its household endpoints through `ASPNETCORE_URLS` the operator must also list those endpoints in Kestrel configuration, because explicit `Listen` replaces URL binding. Off by default. Gap for the deployment change.
  - Observations are kept without retention. Gap.

## 5. Operator and agent paths, end to end, docs and validation

- [x] 5.1 Red: endpoint tests for the agent group (default-deny `IOperatorAgentGate`, fake allow): reading needs grant; change needs a live confirmation for the exact change, used once; a family caller is refused with "can only observe"; end-to-end test of the node against the core on PostgreSQL (enrol, read, refused restart without grant, confirmed restart runs once, unknown outcome not retried, silent node shows unknown with last observation time).
- [x] 5.2 Implement `ProposeChange`, `ConfirmChange`, `RequestReading`, `RequestChange`, `ListNodes` and the agent route group wiring.
- [x] 5.3 Docs: update the node view (what is built and what remains), sections 05, 06 (enrol and poll flow), 08 (telemetry privacy rule), 11 (gaps above); add `evidence.md` with commands, results, warning count against the baseline, and the open gaps; check every doc claim against the code.
- [x] 5.4 Validation: `dotnet build DomusMind.slnx --configuration Release` with no new warnings; `dotnet test DomusMind.slnx` with PostgreSQL tests running; `scripts/check-broken-architecture-fixture.sh` and `scripts/check-module-baseline-only-shrinks.sh`; ProductShape `validate`, `citations verify --provider openspec`, `citations verify docs/architecture`; `npx --no-install arcshape validate --links --citations`.
  - Result (slice 5): the agent group is `/api/agent/operation` (list nodes, request reading, propose change, request change); `ConfirmChange` is an operator route. `IOperatorAgentGate` is default-deny and a fake allow stands for the operator's agent in tests; the real gate arrives with the agents host. Confirmations are stateless to propose and need no migration. Evidence, build warning count (18, baseline 18) and the open gaps are in `evidence.md` and section 11.
