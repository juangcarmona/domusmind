---
title: Operator agents and isolated remote execution
description: Owner-approved phased evolution from Herd, with a bounded read-only Suricata first slice.
---

# Operator agents and remote execution

The owner approved this direction on 29 December 2026 and authorized implementation on `feat/656-operator-agents-remote-execution`, one issue at a time, with one final PR to main. [#656](https://github.com/juangcarmona/domusmind/issues/656) tracks phases [#657](https://github.com/juangcarmona/domusmind/issues/657) through [#662](https://github.com/juangcarmona/domusmind/issues/662). Product behavior lives in the model and Structured Behaviours; no new specs are created. Later execution profiles remain future architecture until their owning product changes are accepted.

The first slice is governed by BR-OPERATOR-NODE-DIAGNOSIS and UC-ASK-OPERATOR-SURICATA. One configured owner/profile/node tuple is the first operator-agent instance; family and tool-free personal-agent admission paths stay separate. The dedicated `read_node` tool cannot choose a node, execute an action or inherit family tools. The core queues memory, load and uptime readings and checks current permission before returning evidence or publishing completion.

## Recommendation

Evolve DomusMind's existing Platform and Operation modules and its Native AOT node program. Reuse Herd's specialist roles, observation contracts and operating experience as migration inputs. Do not build a second control plane or expand the Rust observer into a general execution service. Keep any installed Rust observer until its replacement has demonstrated equivalent observations and operational continuity.

Add technical operator agents separately from family agents. Introduce remote coding execution as an isolated, optional workload with an explicit execution profile. Codex, Claude Code and OpenCode are execution engines used by a specialist; they are not new household identities and do not decide permissions.

Start with one operator specialist, Suricata, doing read-only diagnosis through existing node capabilities. Then qualify one existing deterministic action. Introduce coding engines first against a curated evidence workspace, then an isolated writable copy of an enrolled repository source export. Changes to live infrastructure continue through confirmed, closed operations.

## Review basis and limits

Read revisions fetched from the authoritative repositories on 29 December:

- `juangcarmona/domusmind`, repository ID `1176806574`, main `6a76d97725b0b359c990813404677688f8329a55`.
- `juangcarmona/herd`, repository ID `1491140602`, main `2d2868d383b692dfa4b99de2aa45ffb48a0047a8`.

The existing local checkouts contain other work and lag behind these references. They were not reset or edited. CodeGraph returned another project's symbols, so this review used revision-specific Git reads. No live node, credential, service state or CLI installation was inspected. Existing tests were read as source evidence; no runtime suite was run. Historical issue evidence does not establish current deployment health.

The governing architecture is DomusMind ADR-0016 (one .NET platform), ADR-0018 (durable work), ADR-0019 (outbound node program), ADR-0020 (incremental migration), ADR-0022 (pulled agent work and typed core tools), and ADR-0028 (core-mediated model calls). These live under `docs/architecture/09-architecture-decisions/` at the reviewed revision. The corresponding building-block documents are `platform-agents-host-components.md` and `platform-node-components.md` under section 05.

Product references are `BR-MACHINE-CHANGES`, `FR-NODE-OBSERVATIONS`, `UC-INSPECT-PLATFORM-NODES`, and `UC-STOP-AGENTS`. Their model files still carry `status: draft`; accepted ADRs and recorded owner decisions do not by themselves resolve that metadata discrepancy. Reconcile product status through the owning Product Change before implementation admission. This slice does not promote unrelated draft artifacts; its new product artifacts carry their own approved Product Change.

## What exists

| Area | Source evidence | Implication |
| --- | --- | --- |
| Herd node registry | `src/Herd.Core/EdgeRegistry.cs`: persisted nodes, heartbeat, bounded observations, batch replay checks | The remembered registry exists. It is the legacy Edge path, not identical to the Rust node-read transport. |
| Herd Rust observer | `run/prototypes/node-observer/src/{main,connect,protocol,runtime}.rs`, `src/Herd.Core/NodeGateway.cs`, `src/Herd.Contracts/NodeGatewayContracts.cs` | Outbound polling and reporting, per-machine mTLS identity, independent local permission, fixed `node.inventory.read / inventory`; no general execution contract. |
| Herd confinement | `run/isolate_node.py`; accepted Herd ADR 013 | Linux Landlock/seccomp and bounded credentials/state access. Its transport and sandbox are not a ready-made CLI executor. |
| Herd operations | `src/Herd.Core/{MaintenanceAdapter,PackMaintenance}.cs`, `agents/castor/agent.json`, ADR 012 | Narrow temporary-maintenance capability, not a generic administrative agent. |
| DomusMind family agents | `src/backend/DomusMind.Modules.Platform/Agents/AgentCatalogue.cs` | Owl, Beaver, Elephant, Squirrel and Gecko; none has `operate_nodes`. |
| DomusMind agent execution | `DomusMind.Agents.Host/Running/{AgentRunner,ToolSet}.cs`, `DomusMind.Modules.Platform/Agents/AgentAuthority.cs`, `DomusMind.Agents.Contracts/AgentContracts.cs` | Work tokens bind item/generation; the core re-derives agent, requester and tools. Delegates share root authority and budgets. |
| DomusMind node registry and requests | `DomusMind.Modules.Operation/Domain/{OperationNode,NodeGrant,NodeWorkRequest,ChangeConfirmation}.cs`; `ClaimRequests.cs`, `GrantCheck.cs`, `CapabilitySeeder.cs` | Existing owner for registration, grants, requests and single-use change confirmations; PostgreSQL persistence. |
| Operator gate | `DomusMind.Modules.Operation/OperatorAgentGate.cs` | Requires a live derived principal with `operate_nodes`. Every present catalogue agent is refused. Adding a display name cannot enable operation. |
| Node implementation | `DomusMind.Node`, `DomusMind.Node.Protocol` | Already has polling, mTLS identity, policy, five readings and `restart-service`; policy chooses the permitted service. |
| Node action recovery | `DomusMind.Node/Actions/{ActionRunner,FileIdempotencyStore}.cs` | Records intent before restart; ambiguous interruption returns Unknown. This is a starting point, not proof of exactly-once execution for arbitrary processes. |
| Tests present | `tests/backend/DomusMind.Node.Tests`, `DomusMind.Api.Tests/Operation`, `DomusMind.ArchitectureTests/NodeProgramTests.cs` | Includes policy/action tests and node/core PostgreSQL scenarios. Presence is not a fresh passing result. |

Paths beginning `DomusMind.*` in this table are under `src/backend/`. DomusMind section 05 explicitly records its node implementation as local development/test delivery, with real-machine installation, renewal and migration still outstanding. Herd #42 records historical observations of Bastion, Node Home and Node Almorox, with Edge Hub enrollment outstanding. Verify the estate before selecting a pilot.

## Agent collisions and ownership

| Existing role | Proposed disposition |
| --- | --- |
| DomusMind Owl | Retain family coordination. A family Owl token never becomes an operator token. An authenticated operator can explicitly open a separate technical conversation. |
| Herd Owl and family-owl | Historical coordination profiles. Migrate useful conversation behavior; do not activate another competing default Owl. |
| DomusMind Beaver | Knowledge search. Keep this identity and meaning. |
| Herd Castor | Potential operator maintenance specialist. Castor and Beaver are translations of the same animal but have different current capabilities; never alias them by name or translate identifiers. |
| DomusMind Gecko / Herd Shepherd | Overlap in Home Assistant observation. Gecko is the current family home specialist; migrate useful adapters and behavior after review. Keep node administration outside both family profiles. |
| DomusMind Elephant / Herd agenda-specialist | Agenda overlap. Preserve the current DomusMind role and review old behavior rather than duplicate it. |
| DomusMind Squirrel / Herd shopping-specialist | Shopping overlap. Preserve the current DomusMind role. |
| Herd Suricata | First proposed operator specialist: machine/service diagnosis with attributable observations. |
| Herd Hawk | Later operator specialist: inventory/topology. |
| Herd Spider | Later operator specialist: connectivity, routing and VPN diagnosis. Network scanning is separately scoped to approved targets. |
| Herd Cricket and Dolphin | Conference/public-source and newsletter work. Outside the remote-operation slice. |

Use immutable instance IDs for future operator agents, with owner ID, scope and versioned profile. Animal names are display/profile identifiers. Keep current family identifiers compatible. Do not put an operator agent into `GetFamilyAgents()` or widen `ToolsForRequest()` for ordinary family requests.

Ordinary personal agents run through a separate admission path and the host rejects their claims with tools. Phase 1 adds a deliberate operator-only admission path, independently configured and outside the family catalogue. Simply assigning `operate_nodes` to an existing personal agent remains insufficient. Additional operator instances and action-capable profiles require their own product change.

## Target structure

```mermaid
flowchart TD
    accTitle: Operator work, node admission and isolated execution
    Chat[Authenticated private operator chat] --> Platform[Platform: admission, agent work and shared budgets]
    Platform --> Host[Existing Agents.Host: specialist reasoning]
    Host --> Operation[Operation: nodes, grants, confirmations and execution records]
    Node[Existing Node program: outbound mTLS] --> Operation
    Node --> Local[Independent node policy]
    Local --> Read[Existing readers and fixed actions]
    Local --> Dispatch[Fixed local executor admission]
    Dispatch --> Runner[Isolated per-run .NET worker]
    Runner --> CLI[Codex / Claude Code / OpenCode]
    CLI --> Workspace[Selected evidence bundle or disposable worktree]
    CLI --> Model[Core-mediated model endpoint, when compatible]
    Runner --> Node
```

Platform owns conversational work, agent instances, root cancellation and budgets. Operation owns node identity, effective grants, confirmations, execution state and result provenance. The existing node program owns polling and independent local admission. A new small .NET executor worker owns process lifetime, sandbox setup, engine adaptation and bounded artifacts. It has no family database, policy editing or administrative credentials.

Use existing PostgreSQL schemas and outbound node transport. No new message broker, duplicate agent catalogue or alternative node enrollment. Protocol additions are versioned and negotiated; old Rust or .NET nodes cannot claim executor work. Keep the node's machine key outside executor credentials and mounts. A local fixed dispatcher can communicate over a private Unix socket authenticated by peer credentials; it accepts typed execution IDs/profile IDs only and is not reachable by the CLI sandbox.

## Execution profiles and permissions

Distinguish three locations: the specialist reasoning host, the target being inspected, and the node running the coding process. They can be different. Store all three; a target named in a question does not choose where code executes.

Advertise configured engine/version and execution-profile availability per enrolled node. Availability is evidence, not permission. Effective admission is the intersection of authenticated operator request, agent-instance authority, central node/profile grant, node-local profile policy, current lifecycle state and available resource budget. No silent fallback to another node, engine or provider.

Proposed closed profiles:

| Profile | Accessible data and effects | Result |
| --- | --- | --- |
| Evidence diagnosis | Read-only curated metrics/configuration excerpts and source files; private writable scratch only; no live service APIs | Cited diagnosis and proposed next action |
| Repository preparation | An isolated copy of an enrolled UTF-8 repository export at an identified base revision, with bounded disposable writes; no live configuration mounts or production credentials | Diff, test evidence, untracked-file inventory and artifact manifest |
| Infrastructure apply | Existing fixed operation, such as a named service restart; no coding CLI | Confirmed action receipt and observed postcondition |

Evidence diagnosis may run on Bastion even when it concerns Node Home. Remote execution is selected when local source/build tools or data locality provide value. A laptop offline at admission remains unavailable; queued jobs expire rather than migrating invisibly.

Writing a disposable workspace is still an effect. The Product Change must explicitly decide whether confirming a bounded preparation run covers those writes. Under the current rule, do not infer that a general request permits workspace mutation. Applying a reviewed diff to live configuration or restarting a service requires its own concrete change confirmation. A changed artifact, target revision or execution profile invalidates the prior confirmation.

Do not expose an open-ended `run-command`, path, URL, shell argument or engine flag to model tools. Core tools request an approved profile and workspace ID. A local administrator maps those IDs to executables, mounts, destinations and limits. Model task text is input data, supplied without shell interpolation, and never modifies that mapping.

## Engine adapters and model routing

All three products document noninteractive execution: `codex exec`, `claude -p` and `opencode run`. Their flags, authentication and configuration loading differ. Pin and qualify a particular version per adapter; do not claim a shared permission model.

- Codex adapter: parse its documented machine-readable event stream and final result. Configure its sandbox explicitly and test subprocess, MCP and configuration behavior in the outer sandbox.
- Claude Code adapter: use documented print/structured output; explicitly control loaded tools, hooks, plugins and configuration. Exit code alone is insufficient to classify a successful task.
- OpenCode adapter: qualify its automation output and configuration for the selected release. Ensure execution does not join a shared user background server or inherit another session's permissions or state.

Provider compatibility is a blocking decision. ADR-0028 requires model calls through the core. Codex and OpenCode integrations must demonstrate compatibility with the actual protocol and work-scoped core endpoint. Claude Code's native provider protocol must not be assumed compatible with an OpenAI-compatible endpoint. The first adapter is whichever passes this integration and isolation spike; all three remain explicit design targets, not promised equally ready integrations.

If an engine requires direct vendor authentication or model access, it remains disabled under the current architecture. Enabling it requires a reviewed Product Change and ADR amendment defining data scope, provider consent, billing, accounting and cancellation enforcement. Do not copy the owner's CLI login or general API credentials onto nodes as an implementation shortcut. Hosted provider choice does not make household documents eligible for export; prepared evidence and conversation history must also satisfy the existing content rule.

Official references checked on 29 December 2026:

- [Codex noninteractive mode](https://developers.openai.com/codex/non-interactive-mode/).
- [Claude Code programmatic execution](https://code.claude.com/docs/en/headless).
- [OpenCode CLI](https://opencode.ai/docs/cli/) and [permissions](https://opencode.ai/docs/permissions/).

These establish candidate integration surfaces, not compatibility with DomusMind or a verified local installation.

## Durable execution contract

Proposed new types, not current wire fields:

`ExecutionSpec`: execution ID, root work ID, agent-instance ID, operator identity reference, target node ID, executor node ID, engine/profile ID and version, workspace ID and base revision, instruction artifact reference, input classification, allowed model endpoint class, policy version, confirmation reference when required, not-after time and resource limits.

The core derives identity fields. Node policy resolves workspace and executable IDs locally. The model cannot supply credential, path or authority fields. Bind approval to the immutable specification and, for application, to the exact diff/artifact and preconditions. Any changed specification needs fresh admission and applicable approval.

`ExecutionEvent`: execution ID, monotonically increasing sequence, lease generation, event kind, source timestamp and bounded typed summary. `ExecutionResult`: terminal outcome, engine/version, sandbox profile, executor/target IDs, exit classification, artifact references, tests reported versus witnessed, timestamps and any unknown effects. Keep raw reasoning streams out of user timelines and central telemetry.

Use lifecycle `Queued -> Claimed -> Starting -> Running -> Succeeded | Failed | Refused | Cancelled | Unknown`. Cancellation is a request until the worker confirms its process group has stopped. Lost connectivity is a separate observation; it is not proof of cancellation. Retain the latest confirmed state and classify uncertain effects explicitly.

Required extensions beyond current short node requests:

1. A versioned execution protocol, bounded admission limits and supported-profile negotiation.
2. Renewable, generation-fenced leases and heartbeats while the process runs; node polling and result delivery must stay responsive. The current poller processes and reports requests serially and is unsuitable for a long inline CLI call.
3. A durable local reservation before starting, an exclusive per-execution lock and a stable systemd unit/process-group identity. Replayed claims never launch a second process. Core generations fence stale events; local checks prevent parallel launch.
4. An outbox for numbered progress/final events, acknowledged by the core. Re-delivery of events is idempotent and never restarts execution.
5. On restart, reconcile the local journal with the actual process/unit. An unprovable outcome becomes Unknown; it is not put back into the execution queue automatically.
6. Cancellation/revocation is checked centrally and locally before start and during lease renewal. An executor disconnected beyond its local lease stops itself, preserving any uncertain-effect result. Stop/restart scope follows the existing operator-versus-family distinction and needs manual journey acceptance.

Do not promise exactly-once side effects. Reservation and fencing prevent duplicate starts within the qualified model; they do not prove that an external command completed when its receipt was lost. Reconciliation, artifact checks and deterministic postconditions are required.

## Isolation, observability and cleanup

Start each run with a dedicated identity/container or systemd unit, private home/config/state/tmp, fixed executable and argument construction, read-only runtime, selected mounts and explicit CPU/RAM/process/disk/inode/time limits. Constrain child processes as well as the CLI. Deny Docker sockets, SSH agents, host administration, policy writes, machine keys and unrelated homes. Permit network only to required core endpoints; package downloads require a separately qualified profile. Plain read-only filesystem access does not prevent network or service mutations.

Prefer an existing container mechanism if its isolation requirements can be met without granting the worker a Docker socket; otherwise qualify a constrained systemd launcher. The launcher may instantiate fixed templates only. Never grant broad sudo/systemd management. These constraints differ from the current observer sandbox and require independent tests.

Record operator/agent attribution, root work/trace/execution IDs, nodes, engine/profile versions, policy revision, times, state, limits and result references. Central metrics/logs exclude prompts, secrets, household content and raw tool output. Sensitive evidence and artifacts remain access-controlled with an explicit retention/recovery policy. Output is untrusted: render safely, cap size, redact credentials and keep source attribution.

Before admission, use the existing storage guard and check local disk/inodes including scratch space. After termination, remove task-owned disposable state only after artifacts are retained and no process, mount or service references it. A committed worktree is removed only after its exact work is verified integrated. Preserve unknown or unpublished work and report it; no broad prune or shared-cache deletion.

## Implementation sequence

Each slice should be completed and reviewed before the next issue starts. Proposed file names below are implementation targets, not files created by this review.

| Slice | Concrete work | Acceptance |
| --- | --- | --- |
| 0. Authority and migration baseline | Reconcile product status; review current Herd deployment and node certificates; record node-ID mapping and role dispositions in existing architecture views and Product Change | One registry owner and explicit keep/retire decisions; no inferred live coverage |
| 1. Operator diagnosis | Extend `Platform/Agents/PersonalAgentWorkAdmission.cs`, `AgentAuthority.cs`, `AgentCatalogue.cs` as required by the approved operator-instance design; add a separate operator profile; extend `Agents.Contracts` and `Agents.Host/Running/ToolSet.cs`; reuse Operation reads | Operator-only Suricata reads one node with source/age; family and tool-free personal claims fail; cancellation/revocation work |
| 2. Existing action | Reuse Operation proposal/confirmation/request flow and Node `restart-service`; qualify a disposable named test service | One exact confirmation, one start, witnessed postcondition; no repeat on timeout; real installation separately authorized |
| 3. Engine integration spike | Disposable harness for the three pinned CLI versions with curated synthetic evidence and core routing | Document each engine's protocol, auth, output, config loading, cost and cancellation; select first adapter based on results |
| 4. Durable remote diagnosis | Extend `DomusMind.Node.Protocol`; add Operation execution state and migration; extend Node poller for nonblocking dispatch; add small `DomusMind.Node.Executor` .NET project and per-engine files under `Engines/` | One remote evidence-only run, bounded output, progress, node disconnect/restart and duplicate delivery; incompatible engines refuse |
| 5. Repository preparation | Add a reviewed writable profile and immutable diff/test artifacts; expose preparation confirmation and result in operator chat | Only allowed worktree changes; base-revision checks, artifact review, budget enforcement and cleanup |
| 6. Confirmed application | Add only specifically reviewed fixed operations for approved artifacts; preserve the existing confirmation boundary | Exact artifact and target preconditions checked locally; observed result or Unknown; no autonomous repeated apply |

Architecture updates belong in DomusMind sections 05/06/07/08/11 and proposed ADR amendments for 0019/0022/0028. Product behavior and concrete acceptance examples belong in a Product Change and Structured Behaviours before model application. No new OpenSpec files are added. Herd receives migration corrections only as needed, not a competing new roadmap.

## Verification plan and representative flows

Extend existing Operation and Node tests for authority, policy, confirmations and recovery. Add adapter fixture tests with fake executables for event parsing, malformed output, process trees, quota exhaustion and errors. Add integration tests for node isolation, distinct engine state and forbidden outbound paths. Qualification of a real CLI/provider is a separate bounded experiment; fake executable success is not provider compatibility.

Success journey for owner acceptance: the operator asks Suricata privately why a selected service is slow; it reads node state and permitted telemetry, cites observations, runs an approved evidence diagnosis on the chosen executor, and offers a concrete remediation. The operator confirms the displayed action. The node checks local policy and executes the fixed operation, then reports its observed postcondition.

Failure journey: a writable preparation starts, then connectivity is lost. The core retains the last confirmed state and signals uncertainty. The local worker stops when its lease expires; its durable journal remains, and the separate custodian retains the bounded workspace across process or connectivity loss. A host or daemon unmount can lose uncaptured tmpfs contents; the preparation runtime then reports artifact unavailable. Reconnect delivers the same execution's remaining events/artifacts. No second CLI run or infrastructure apply is launched. The operator sees any unverified changes and chooses the next action.

Owner-run manual cases: ordinary family member asks for host access; operator changes a target after preview; revoked grant during a run; stopped agent with active children; laptop offline; machine restarts after reservation but before result; provider unavailable; credential-like tool output; workspace full; attempt to access another session. Automate deterministic contracts and permissions; retain conversational acceptance on the real candidate for the owner.

Implementation checks will include the repository-required Release build, full backend tests, affected web checks, ProductShape validation/citation checks and architecture checks. The initial review did not execute implementation checks. Phase evidence must report actual checks against the integration branch revision.

## Decisions still needed before the affected slices

- Define additional operator-instance/admission semantics beyond the approved single-owner read-only profile, preserving the distinction between family and operator-personal agents.
- Phase 5 requires concrete per-run preparation confirmation under `BR-OPERATOR-REPOSITORY-PREPARATION`; [its runtime design](../06-runtime-view/repository-preparation.md) preserves separate exact-artifact approval for live application.
- Select pilot node/profile after current operational inspection, and select the first engine after the compatibility spike.
- Decide whether any direct-provider exception to ADR-0028 is acceptable. Default recommendation: preserve core routing and leave incompatible adapters disabled.
- Define artifact retention, access and recovery needs, and review certificate renewal before real remote operation.

## Phase 1 implementation and runtime evidence

The approved Product Change `CHG-OPERATOR-NODE-READ` is applied on the integration branch. Platform admits a separate `operator-node-request` for the configured owner, node and profile revision. Operation queues only memory, load and uptime; `read_node` rechecks the live work lease and current grants. The private surface is `/chats/operator/suricata`. The profile defaults disabled and requires explicit installation configuration and reviewed node grants.

On 30 December 2026, an isolated qualification on Bastion joined the production Agents.Host and Node entry points through the core. The node enrolled with an ephemeral client certificate, polled over real mTLS, enforced a read-only local policy and collected real Linux `/proc` observations. The local `qwen4-ninfer` provider completed two core-mediated model calls with non-stub receipts; three successful readings retained their source, observation time and policy version. No action was queued.

`tests/backend/DomusMind.Api.Tests/Operation/SuricataRuntimeTests.cs` covers the joined transport with a scripted provider. `SuricataLocalModelSmoke.cs` opts into the real local provider with `DOMUSMIND_SURICATA_LIVE=1`, an explicit loopback endpoint and model. It checks mechanical completion and receipts; conversational acceptance remains owner-run. Optional raw evidence is written outside the repository to a new owner-readable file only.

Manual inspection of the first real-provider reply found an incorrect conversion of the correctly quoted uptime seconds into days and hours. Suricata's skill now requires original numeric units and forbids unverified conversions, percentages and calculated durations. Owner acceptance must compare the reply against actual readings, including original values, sources and timestamps; a passing transport smoke does not establish numeric or conversational fidelity.

These runs use isolated databases, a synthetic authenticated operator session and the node entry point in the test process. They establish live local readings, transport and model integration. They do not establish deployment as a resident node, OS confinement, production certificate continuity, or acceptance through the owner's real login. Existing observers and production settings remain in place. Phase 2 and later profiles require their own product changes and qualification; the final combined PR remains tracked by #656.

## Phase 2: qualification of the existing fixed restart

Issue #658 qualifies the existing Operation proposal/confirmation/request flow and Node `restart-service` implementation. It introduces no action-capable agent, tool, endpoint or production grant. `BR-MACHINE-CHANGES` retains its existing draft status; the qualification does not promote its metadata or admit a new product profile. Any later operator action profile still needs its owning Product Change before implementation.

`tests/backend/DomusMind.Api.Tests/Operation/ConfirmedRestartQualification.cs` opts in with `DOMUSMIND_NODE_ACTION_LIVE=1`. It creates a uniquely named transient systemd user unit with a bounded lifetime and a private start receipt. The real Operation module uses an isolated PostgreSQL store; an enrolled node polls over mTLS. The production policy loader/guard, action runner, file journal and systemctl adapter handle a local policy allowing only that disposable unit. A test executable prefixes `systemctl --user`; it cannot qualify the system manager's polkit rules.

The qualification checks the exact preview, one consumed confirmation, one changed systemd invocation and the node's observed active state with source and policy version. Reopening the journal and replaying the same key returns the stored receipt without another start. An intent without a receipt returns Unknown without another start; a different unit is refused locally. Ordinary HTTP tests separately check that a real Suricata work token cannot propose, queue or confirm a change.

The operator-agent gate and human confirmation are stand-ins in the joined action fixture. This is bounded technical evidence for the existing deterministic action; it does not establish a real authenticated operator journey, resident installation, system-manager permission or OS confinement. No existing service is selected. Cleanup stops and verifies the transient unit before deleting its private files; uncertain cleanup retains the files. Optional runtime evidence is written outside the repository to a new owner-readable file only.

## Phase 3: CLI protocols and first adapter candidate

On 30 December 2026, #659 exercised the installed native binaries below in isolated containers. `tools/engine-qualification/` pins each executable by SHA-256 and verifies its version inside the runtime. Refusal captures use a synthetic gateway, with no upstream model; cancellation captures hold an inference stream open before stopping the client and checking that the container stopped.

| Engine | Observed native request | Current core contract | Qualification disposition |
| --- | --- | --- | --- |
| Codex 0.179.0 | Responses SSE, `/v1/responses` | No Responses endpoint | Disabled; requires its own Responses/tool-loop qualification |
| Claude Code 2.1.353 | Anthropic Messages, `/v1/messages`; streaming and blocking retry observed | No Messages endpoint | Disabled; requires its own Messages/tool-loop qualification |
| OpenCode 2.1.0 | Chat Completions SSE | `/v1/chat/completions` explicitly rejects `stream: true` | First adapter candidate, after the bounded adaptation below; no production profile admitted |

The observed protocols agree with the official [Codex gateway requirements](https://developers.openai.com/codex/enterprise/gateway-compatibility/), [Claude Code gateway protocol](https://code.claude.com/docs/en/llm-gateway-protocol) and [OpenCode provider documentation](https://opencode.ai/docs/providers/). Version-specific execution flags come from each installed CLI's help. A version upgrade needs renewed qualification.

OpenCode's prototype uses a private loopback Chat Completions-to-SSE adapter inside a network-none container. Its only external conduit is one private model socket. A parent broker retains the actual work token, fixes the model alias and forwards nonstreaming requests to the existing core. The core retains routing, lease checks, budget charges and model receipts under ADR-0028. The adapter buffers each accounted completion, then emits its function calls, IDs, finish reason and usage as SSE. It does not provide incremental upstream streaming or a direct-provider exception.

The opt-in `OpenCodeCoreCompatibilitySmoke.cs` joins the actual CLI, core and local `qwen4-ninfer` endpoint. A synthetic identifier exists only in one mounted read-only file. The qualified run completed a real read/tool-result loop and returned that identifier; the core recorded two non-stub local calls with positive token usage. A different broker key/model and a call after work cancellation are refused without another upstream call. The operator session and node permission are stand-ins; this proves bounded model/CLI interoperability, not a resident remote executor or a real operator conversation.

The container has a read-only root, private home/tmp, UID 10000, dropped capabilities, no privilege escalation, one CPU, 1 GiB RAM and 128 processes. Only its loopback interface exists; owner homes, credentials, repositories and Docker sockets are absent. OpenCode uses a standalone private server. A fixed title avoids an observed auxiliary title-model call. An initial Claude alias probe attempted another model ID; explicit model IDs and broker-side alias checks are required. No cost or successful action is inferred from CLI output; the actual core's receipts own accounting.

Keep the two unsupported engines disabled. Select OpenCode 2.1.0 as the first implementation candidate for #660, porting the model bridge into the .NET runtime. A new approved product profile, durable execution protocol, independent node policy, fixed launcher admission, lease/restart reconciliation and isolation tests still precede production execution. The Node-based qualification harness remains test tooling, not a second product runtime.

<!-- pdac:cite id="BR-OPERATOR-NODE-DIAGNOSIS" digest="sha256:ebfd89a504d05518fd2097693ac4ccebc6157b33e1b942742918b1f0dc7f6c28" -->
<!-- pdac:cite id="UC-ASK-OPERATOR-SURICATA" digest="sha256:bc81ffc45fe5dc9727b8395913114cd8d70b71fd3297634bbf2f2d1049b749ca" -->

- Phase 6 uses a separately confirmed, fixed single-file replacement under `BR-OPERATOR-ARTIFACT-APPLICATION`; [its runtime design](../06-runtime-view/repository-application.md) binds the retained artifact, enrolled target, base and prior contents and preserves Unknown without retry.
