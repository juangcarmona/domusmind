# Design

<!-- pdac-scope: none reason="Engineering design for ADR-0019 and the node view; product behaviour is cited in the proposal and spec." -->

## Context

Governing: ADR-0016 (decision 4), ADR-0019, ADR-0020, ADR-0022 (agent route group, work-bound token), ADR-0023, ADR-0024, ADR-0026, the node program components view (L3), platform target containers (L2), arc42 sections 05, 06, 08. Product: FR-NODE-OBSERVATIONS, UC-INSPECT-PLATFORM-NODES, BR-MACHINE-CHANGES, BR-CONFIGURED-IS-NOT-AUTHORIZED, QR-PLATFORM-TELEMETRY-PRIVACY. The Rust observer (owner's earlier work) is read as behaviour reference only; no code is copied.

## Projects

- `src/backend/DomusMind.Node.Protocol`: wire records (`NodeRequest`, `NodeResult`, `PolicyInfo`, catalogue ids and constants) with System.Text.Json source generation. No dependency on any other DomusMind project. Shared by the node and by the Operation module; the module may reference it because it is not a module (DMARCH002 concerns `DomusMind.Modules.*` only).
- `src/backend/DomusMind.Node`: console host (`Microsoft.NET.Sdk.Worker`-free; plain `Microsoft.NET.Sdk`, `PublishAot=true`, `IsAotCompatible=true`, `InvariantGlobalization`). Uses `HttpClient` with `SocketsHttpHandler` and a client certificate; no `Microsoft.AspNetCore.*` server. Folders: `Identity`, `Polling`, `Policy`, `Readers`, `Actions`, `Reporting`, `Telemetry`.
- `src/backend/DomusMind.Modules.Operation`: core module (assembly, schema `operation`, own DbContext and migrations history table in the schema, composition class `OperationModule`, one-file use cases). Internal handlers and messages.
- `deploy/node/`: `domusmind-node.service`, `50-domusmind-node.rules` (polkit template), `policy.example.json`, `node.example.json`. Synthetic names only.
- Architecture test: the Node assemblies reference no `DomusMind.Application`, `Domain`, `Infrastructure`, `Contracts` or `Modules.*`; the scan must find both assemblies (non-zero targets guard).

## Node components

- **Policy guard**: policy file JSON (`version`, `readings[]`, `actions[]` each with `id`, and for actions `unit` and fixed `arguments`). Guard decision is a pure function `(request, policy) -> Allow | Refuse(reason)`. Unknown catalogue id, unlisted unit, any argument not equal to the listed one, or any extra field -> refuse. The program reports `policyVersion` and `policyHash` (SHA-256 of the file bytes), never contents. Policy is loaded read-only at each poll cycle so an administrator edit applies without restart; an unreadable or invalid policy means every request is refused (fail closed).
- **Readers**: `service-state` (systemd unit state through `systemctl show` equivalent via the `IUnitControl` port; D-Bus is not used to avoid heavy AOT dependencies), `uptime`, `load` (`/proc/uptime`, `/proc/loadavg`), `memory` (`/proc/meminfo`), `disk` (`statvfs` on listed mount points of the policy). Each reader sits behind a port with a fake in tests; the real adapters read `/proc` with explicit parsers (tested on fixture text).
- **Action runner**: only `restart-service`. Argument vector is built from the policy entry, never from the request. `IUnitControl.RestartAsync(unit)` runs `systemctl restart <unit>` as a fixed process start (no shell); a polkit rule on the machine lets the program's user restart only listed units, so the policy is enforced twice. An `IIdempotencyStore` (a small file in the state directory) records each key before running; a key seen again returns the stored result and does not run. After the call the runner reads the unit state; if it cannot confirm, the result is `Unknown` and no retry is made.
- **Result reporter**: posts `NodeResult` (request id, idempotency key, status `Succeeded | Refused | Failed | Unknown`, reading values or unit state afterwards, `source = node:<name>/<reader>`, observed time from the node clock, policy version and hash).
- **Request poller and Identity**: loop `claim -> guard -> run -> report`, with jittered exponential backoff when the core is unreachable. Identity loads certificate and key from paths in `node.json`; `enrol` command sends the one-time token. The node sends nothing but node name, request results and the token on enrolment; no address, hostname or inventory. TLS: the client validates the core's server certificate against a configured trust anchor (not the system store alone).
- **Telemetry**: `ILogger` with the JSON console formatter and source-generated `LoggerMessage` with unique event IDs (section 08 rule); fields are node name, release, request id, outcome code. Never a request payload, policy content or path. Metrics (`domusmind_node_polls_total`, `domusmind_node_requests_total{outcome}`, `domusmind_node_refusals_total{reason}`, `domusmind_node_core_reachable`, `domusmind_node_certificate_expiry_days`, `domusmind_node_policy_info{version,hash}`) written atomically to a `.prom` textfile in the configured directory. Private marker text test proves no leakage.

## Core module (Operation)

Tables in schema `operation`:

- `nodes` (id, name unique, state `Configured | Enabled | Disabled`, cert fingerprint nullable, enrolled_at, last_seen_at).
- `enrolment_tokens` (hash, node id, expires_at, used_at).
- `capabilities` (catalogue id, kind `Reading | Action`, definition hash, version) seeded from the Protocol catalogue; a changed definition hash invalidates reviews.
- `node_grants` (node id, capability id, reviewed_definition_hash, reviewed_by, reviewed_at, state `Granted | Revoked`). A grant is usable only when state is Granted and `reviewed_definition_hash` equals the current definition hash. This is the Configured, Enabled, Authorized, Verified split: node state (configured, enabled), grant (authorized), observation with matching policy (verified).
- `node_requests` (id, node id, capability id, parameters json restricted to catalogue-defined keys, requested_by kind, confirmation id nullable, idempotency key unique, state `Queued | Claimed | Completed | Expired | Cancelled`, lease_until, claimed_at).
- `change_confirmations` (id, node id, capability id, exact change text, confirmed_by, confirmed_at, used_at nullable). One confirmation authorizes exactly one request.
- `observations` (node id, capability id, value json, source, observed_at, received_at, status, policy version and hash).

Use cases (one file each, internal handler, Minimal API endpoint, dispatched through the ADR-0025 chain):

- Operator group (policy: operator): `RegisterNode`, `CreateEnrolmentToken`, `DisableNode`, `ReviewCapability` / `GrantCapability` / `RevokeCapability`, `ListNodes` (state per node with the last observation, source, age and freshness label: Unknown, Configured, LastSeen, Observed), `ProposeChange` (returns exact change text), `ConfirmChange`.
- Agent group (route group of ADR-0022, `IOperatorAgentGate`): `RequestReading`, `RequestChange` (needs a `confirmation id`).
- Node group (mutual TLS, certificate fingerprint maps to node): `Enrol`, `ClaimRequests` (long poll is not needed; plain poll), `RenewLease`, `ReportResult`.

Rules enforced in handlers, not in controllers: a read is queued only if the grant is usable, node enabled; a change only with a live unused confirmation for the same node, capability and parameters; a family caller gets "the product can only observe"; claim returns only requests whose grant is still usable at claim time (revocation before claim); expired leases return to the queue only for readings, an expired action lease becomes `Unknown` (never re-run, BR-MACHINE-CHANGES); results are idempotent on request id.

Node authentication: Kestrel `ClientCertificateMode.RequireCertificate` on the node endpoint only, custom validation chains to the operator trust anchor, then a middleware maps the SHA-256 fingerprint to a node and rejects unknown, disabled or revoked certificates before any handler. Enrol is the single route that accepts an unbound but chain-valid certificate, and only with a valid token.

## Tests

- Node: policy guard table tests (including adversarial fields and marker text), reader parsers from fixture text, action runner with fake `IUnitControl` (once-only, unknown outcome, no retry), poller against an in-process Kestrel host with a test CA generated at runtime (client cert required, unknown cert refused, backoff on outage), unit file parsing test (required directives: `NoNewPrivileges=yes`, `ProtectSystem=strict`, `SystemCallFilter=`, `IPAddressDeny=any` with `IPAddressAllow` for the core placeholder, `User=`, no `Environment` secrets), AOT publish and run against the in-process core, telemetry privacy test.
- Core: Testcontainers or `DOMUSMIND_TEST_POSTGRES` migration test (up, down, no pending model changes), handler tests per rule above, endpoint tests through the real host, mutual TLS tests with generated certificates.
- End to end (slice 5): the published or built node against the in-process core with PostgreSQL: enrol, read grant, reading result with age, restart refused without grant, restart after confirmation runs once through a fake unit control, unknown outcome not retried.

## Risks and trade-offs

- Native AOT and reflection: JSON, logging and configuration must be source-generated; analyzers `IsAotCompatible` keep warnings at zero. EF Core is not used in the node.
- A second Kestrel endpoint in the core process shares the process with the household API; mitigation: separate port, the route group is the only one mapped for client-certificate connections, and the main endpoint never requests a certificate.
- Textfile metrics need the collector to read the directory; accepted because ADR-0019 forbids an inbound port.

## Migration plan

Nothing runs in production from this change. Later, by the operator: build the AOT binary, install it with the unit file, enrol with a token, compare its readings with the Rust observer's, then retire the Rust observer (ADR-0020). Way back: stop and disable the unit; the core module's tables can stay unused or be rolled back with the migration Down.
