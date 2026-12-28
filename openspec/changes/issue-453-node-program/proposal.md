# Proposal

<!-- pdac-scope: cited -->

## Why

Issue #453 asks for a way to observe real machines and to change them only through the operator's own agents, after one confirmation. ADR-0019 decides how: one outbound node program per machine, .NET Native AOT, mutual TLS with a certificate per machine, a local policy file, a closed action list, systemd confinement and results with source and time. The [node program components view](../../../docs/architecture/05-building-block-view/platform-node-components.md) draws it and leaves open the signing authority, enrolment, and the reading and action catalogue ("designed when the node program is built"). This change builds the program and the core side (registry, grants, requests, observations), developed and tested locally only. The Rust observer keeps serving until this program gives the same results (ADR-0016 decision 5, ADR-0020); nothing here retires it.

The behaviour this serves:

<!-- pdac:cite id="FR-NODE-OBSERVATIONS" digest="sha256:afba9caeea95b0eb38fadd41e6fb163fe599795b0bc6351304e1964f89db2b43" -->

<!-- pdac:cite id="UC-INSPECT-PLATFORM-NODES" digest="sha256:0080d30223dc6cff32793be97d70e59e4ec2d4434ed71b541b1ff93ac8d9715c" -->

<!-- pdac:cite id="BR-MACHINE-CHANGES" digest="sha256:6539b699e0f505e07a405174d6de0f73c2dc824b04471c9429d3a66595119252" -->

<!-- pdac:cite id="BR-CONFIGURED-IS-NOT-AUTHORIZED" digest="sha256:41526ec53a90ed9cfe1da24249f24e8c46a793bc39bb07f6113e62a37402c60a" -->

## What Changes

- New program `DomusMind.Node` (Native AOT, no ASP.NET Core server, no inbound listener) and a small wire contract assembly `DomusMind.Node.Protocol` shared with the core. Neither references Application, Domain, Infrastructure or any `DomusMind.Modules.*` assembly.
- Node components as in the L3 view: Identity, Request poller, Policy guard, Readers, Action runner, Result reporter.
- A closed catalogue: readings `service-state`, `uptime`, `disk`, `memory`, `load`; action `restart-service` with the unit chosen from the local policy's fixed list. Nothing else exists to be asked for.
- A systemd unit file with the ADR-0019 sandbox, and a polkit rule template that lets the program's user restart only listed units.
- Operating records: structured JSON logs on stdout (journald, read by Loki) and Prometheus text metrics written to a textfile (read by the existing collector), so the program stays without a listening port.
- New core module `DomusMind.Modules.Operation` (+ `.Contracts` only if another module needs it; none does yet) with schema `operation`: node registry, enrolment tokens, capability catalogue and grants with review state, node requests with claim lease and idempotency key, observations with source and time. Endpoints are one-file use cases (ADR-0026): operator endpoints, an agent route group for the operator's own agents (ADR-0022), and node endpoints behind mutual TLS.
- Docs: sections 05, 06, 08 and 11 and the node view describe what is built and what is not.

## Capabilities

### New Capabilities

- `platform-nodes`: observation of nodes with source and age, closed-list changes after one confirmation, grants separate from configuration, node identity, operating records without family content.

### Modified Capabilities

None.

## Open decisions of the issue, resolved from the docs

| Open decision | Answer | Source |
| --- | --- | --- |
| "Confirm the actual inventory including Rover XPS and remote/mobile devices before promising topology or operation coverage" | Nothing is promised and no inventory is stored here. The core knows a machine only by its node name and certificate; addresses and inventory stay in the private infrastructure authority. A machine without an installed, enrolled node program is "configured, never observed", never running. Coverage is therefore whatever enrols, and the register starts empty. Tests use synthetic names such as `node-a` | Node view "Identity" row and "In the core"; FR-NODE-OBSERVATIONS (private addresses and inventory stay in the infrastructure authority); ADR-0019 context |
| Observed facts versus desired topology | Observed facts are `operation.observations` (source, time, value). Configured facts are the registry and grants. They are separate columns and separate API fields; no desired-topology model is built | FR-NODE-OBSERVATIONS ("what was observed ... and what is only configured") |
| Trust zones, addressing, discovery | No discovery: nodes enrol by a one-time token and call the core on a dedicated passthrough hostname. The trust zone is the certificate authority the operator configures; the node sends no address | Node view Identity and Request poller; ADR-0019 decisions 2 and 5 |
| Operation permissions | Read grants and action grants per node and catalogue entry; both the core grant and the local policy must allow | ADR-0019 context and decision 2; FR-NODE-OBSERVATIONS; BR-CONFIGURED-IS-NOT-AUTHORIZED |
| Reuse of existing Rust observers | Not reused as code. The Rust observer stays in service until the .NET program gives the same results; its behaviour is read as reference only. No removal here | ADR-0016 decision 5; ADR-0019 alternatives; ADR-0020 |
| Remote actions need explicit grants and auditable results | Action grant plus one operator confirmation per change; every request and result is stored with who, when and the idempotency key | BR-MACHINE-CHANGES; BR-CONFIGURED-IS-NOT-AUTHORIZED |
| Who may create node requests | Only the operator and the operator's own agents; others are refused | Node view "In the core"; BR-MACHINE-CHANGES |
| Metrics and logs | Node does not duplicate Prometheus and Loki readings of the machine; it only emits its own operating metrics and logs in their formats | ADR-0019 decision 6 |
| Node program and AOT | .NET Native AOT, one per machine, no inbound port | ADR-0016 decision 4; ADR-0019 decision 1 |
| Module shape of the core side | Own assembly, schema and DbContext; one-file use cases; handlers internal | ADR-0023, ADR-0024, ADR-0026 |

## Docs silent: smallest reversible option, recorded as gaps

- **Authority that signs node certificates** (node view "Not decided here"). Option taken: the core never holds a signing key. The operator supplies a trust anchor (a CA certificate file in configuration) and issues node certificates out of band; the core accepts a client certificate only if it chains to that anchor and its SHA-256 fingerprint is bound to a registered node. A later decision can add core-side issuance without changing the node protocol.
- **Enrolment.** Option taken: the operator creates a node and a one-time token (stored as a hash, short expiry). The node's first call over mutual TLS carries the token; the core binds that certificate fingerprint to the node name. Renewal: a new certificate for the same node is bound by a second token. Automatic renewal before expiry is a gap: the node reports days to expiry as a metric; the renewal automation is not built.
- **Node requests and the `platform` queue (ADR-0018).** The queue and lease code is built in #447 on another branch and is not in this stack. Option taken: `operation.node_requests` with the same lease semantics (claim, renew, expiry returns to queue, idempotency key) so it can be re-pointed to the platform queue when the branches meet. Recorded as an open reconciliation, not a second queue design.
- **Enrolment screens** (node view "Not decided here"): no web screens; the operator API only. UI follows with its own change.
- **Windows and macOS confinement**: not built; the program refuses to start in action mode on a platform without a recorded equivalent (readings only).
- **Where the node's mutual-TLS listener runs.** Option taken: a second Kestrel endpoint on a separate port of the core process that requires a client certificate, and routes only the node route group. ADR-0019 decision 5 requires a dedicated hostname with TLS passthrough at the edge; the edge configuration is operations work and not in this repository. The Aspire AppHost is not changed in this change (it is shared with #447); the endpoint is configured by options and tested in-process.
- **Operator's own agents** are not built yet (agents host, other tickets). The agent route group authorizes by a token bound to the work item (ADR-0022); this change implements the check against an `IOperatorAgentGate` port whose default denies, and tests with a fake. Unknown how the agents host identifies the "operator's own" agent: gap for the agents host change.
- **Freshness window per reading** is not in the docs. Option taken: configurable, default three poll intervals of the node (default 5 minutes poll, so 15 minutes).
- **Closed catalogue contents.** Node view: "service state from systemd, uptime, disk, memory and load" and "restarting a named service". Taken as the whole v1 catalogue; more entries need a catalogue version bump and a new review.

## ADR obligations that depend on code not yet written (open gaps)

- ADR-0025 transaction decorator and ADR-0018 `platform` schema: not built on this stack; handlers here write their own change and queue row in one DbContext transaction. Carried to the point where #447 merges.
- ADR-0027 removal ledger: nodes hold no household content; nothing to reconcile.
- ADR-0022 token bound to the work item and `DomusMind.Agents.Contracts`: not built here; port plus fake (above).
- ADR-0024 rule that a module's `.Contracts` assembly exists only when another module uses it: none does, so none is created.
- ADR-0019 decision 4 on Windows and macOS: see above.
- Real machines: no real node is enrolled and no production host is touched. The production rollout (install, enrol, retire the Rust observer after identical results) is an operator step recorded in the evidence note.
- AOT publish needs a native linker toolchain. This machine has gcc and zlib headers but no clang; slice 1 first tries `dotnet publish -p:PublishAot=true` (the SDK can link with gcc via `LinkerFlavor` or `ObjCopyName` settings); if it cannot link here, the AOT publish check runs in CI only and the local check is `IsAotCompatible` trim and AOT analyzers with zero warnings.

## Impact

New: `src/backend/DomusMind.Node`, `DomusMind.Node.Protocol`, `DomusMind.Modules.Operation`; `deploy/node/` (unit file, polkit template, example policy, example config); tests `DomusMind.Node.Tests`, Operation tests in `DomusMind.Api.Tests`, architecture tests. Shared files touched minimally: `DomusMind.slnx` (project lines only) and `Program.cs` (one module composition call). Not touched: AppHost, `Directory.Build.props`, analyzers.
