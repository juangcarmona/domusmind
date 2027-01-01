---
title: Node program components
description: Accepted C4 component view of the node program that runs on each machine, decided with the owner on 24 December 2026.
---

# Node program components (C4 level 3)

**Accepted target, built in [#453](https://github.com/juangcarmona/domusmind/issues/453) for development and tests.** Subsequent [operator qualification](operator-agents-and-remote-execution.md) exercised the entry point against real host readings and a disposable user service; resident installation, OS confinement and production certificate continuity remain unqualified. Accepted by the owner on 24 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445). [ADR-0019](../09-architecture-decisions/ADR-0019-reach-machines-through-an-outbound-node-program.md) records the decision. One node program runs on each machine; the Rust node observer keeps serving until this program gives the same results ([ADR-0020](../09-architecture-decisions/ADR-0020-migrate-incrementally.md)).

```mermaid
flowchart TB
    accTitle: Components of the node program and its counterpart in the core
    operator["Operator and the operator's agents"]
    policyfile["Local policy file<br/>owned by the machine's administrator"]
    os["Operating system<br/>systemd, /proc"]

    subgraph node["Node program (.NET Native AOT, one per machine)"]
        identity["Identity"]
        poller["Request poller"]
        policy["Policy guard"]
        readers["Readers"]
        actions["Action runner"]
        recipes["Recipe runner"]
        reporter["Result reporter"]
    end

    subgraph core["Core: homes and operation module"]
        registry["Node registry"]
        nodequeue["Node requests"]
        confirm["Change confirmation"]
        maintenance["Maintenance recipes"]
        observations["Observations"]
    end

    operator --> confirm
    operator --> maintenance
    maintenance --> nodequeue
    observations --> maintenance
    confirm --> nodequeue
    poller -- "outbound mutual TLS,<br/>claims requests" --> nodequeue
    identity --> poller
    poller --> policy
    policyfile -. "read-only" .-> policy
    policy --> readers
    policy --> actions
    policy --> recipes
    recipes -- "two fixed units<br/>for each recipe" --> os
    recipes --> reporter
    readers --> os
    actions -- "listed units only" --> os
    readers --> reporter
    actions --> reporter
    reporter -- "results with source and time" --> observations
    registry --> nodequeue
```

| Component | Responsibility |
| --- | --- |
| Identity | Holds the machine's certificate and key, enrolled once with a one-time token from the operator and renewed before it expires. It sends no address or inventory; the core knows the machine only by its node name. |
| Request poller | Calls the core over mutual TLS, on a hostname where the HTTPS edge passes TLS through, and claims the requests addressed to this node. It opens no inbound port; when the core is unreachable it waits and retries. |
| Policy guard | Checks every request against the local policy file, which lists the readings allowed and the actions allowed with their fixed arguments. Anything else is refused on the machine, whatever the core asks. It reports the policy's version and hash, never its contents. |
| Readers | A closed set of readings: service state from systemd, uptime, disk, memory and load from the operating system. They need no root, no shell and no container socket. Metrics and logs are read from Prometheus and Loki, not here. |
| Action runner | Runs a listed action, such as restarting a named service, through systemd. A local authorization rule on the machine lets the program's user restart only the listed services, so the policy is enforced twice. Each request carries an idempotency key and runs at most once. |
| Recipe runner | Lists the recipes that the administrator installed, asks one for its plan and applies an approved one ([ADR-0033](../09-architecture-decisions/ADR-0033-run-reviewed-recipes-and-open-work-on-nodes.md)). The policy names the folder and the digest. Each recipe runs in fixed units with its own account, not the one of this program. |
| Result reporter | Returns each reading with its source and time, and after an action what the machine reports afterwards. If an action's outcome cannot be confirmed, it reports the outcome as unknown and does not retry. |

The program runs as its own unprivileged user under systemd sandboxing: read-only file system, no new privileges, a system-call filter and outbound network only to the core.

## In the core

The Operation module (`DomusMind.Modules.Operation`, schema `operation`, [ADR-0023](../09-architecture-decisions/ADR-0023-own-assembly-and-schema-per-new-module.md)) keeps the node registry, the grants, the requests waiting for each node, the operator's confirmation of each change and the observations with their age. Only the operator and the operator's own agents can create node requests. A reading is shown with its source and age; a node with no recent observation is unknown, never healthy, and a laptop that is often offline is shown as last seen. The node learns nothing from the core except its own requests.

Three route groups serve three kinds of caller:

| Group | Caller | Gate | Use cases |
| --- | --- | --- | --- |
| `/api/operation` | The operator | Policy `OperationOperator` (role claim `operator`) | Register a node, create an enrolment token, disable a node, grant and revoke a capability, list nodes and capabilities, confirm a change, and the maintenance recipes: list, plan, approve, run, start again and withdraw |
| `/api/agent/operation` | The operator's own agent | `IOperatorAgentGate`, default-deny | List nodes, request a reading, propose a change, request a confirmed change |
| `/node/*` (`enrol`, `claim`, `results`) | A node | Mutual TLS on its own listener; certificate fingerprint maps to the node before any handler | Enrol, claim requests, report results |

The agent group has no route that confirms a change: confirming is an operator call. Anyone the gate does not recognise as the operator's agent receives `can_only_observe` and no handler runs.

### A change from proposal to run

1. The agent proposes a change. The core returns the exact text (for example, restart one named service on one named node) and stores nothing. It refuses what could never run: not an action, node not enabled, no usable grant, arguments outside the catalogue.
2. The operator confirms that text. The core records the confirmation only when the text equals the one it builds now.
3. The agent requests the change with the confirmation. The core checks the node, action and arguments against the confirmation, that it is unused and younger than `Operation:ConfirmationLifetime` (ten minutes by default), and that the grant is still usable. It queues one request and marks the confirmation used in the same save.
4. The node claims, guards, runs once and reports. An outcome the node cannot confirm is `Unknown` and nothing queues it again.

### A maintenance recipe

1. The operator asks for a plan. The node runs the plan unit of the recipe, which can change nothing, and returns what would change, what stays and why.
2. The operator approves that version on that machine, with a daily time or without one. The approval keeps the digest and ends the one of an earlier version.
3. `RecipeScheduler` runs every 30 seconds where the node listener is enabled. It queues the runs that are due, reads the answers, writes the private notice and removes records after 90 days. A run that did not start within an hour is missed.
4. When the node claims a run, the core checks the approval again. The node checks its policy and the digest, plans again and applies only within the limit.

The page of the operator is `/administration/machines`. It also registers a machine, creates its enrolment code and grants what maintenance needs.

## What is built and what remains

Built and tested (#453): the protocol and closed catalogue (five readings and `restart-service`), the fail-closed policy guard, readers, the action runner with an idempotency store, the reporter, JSON logs and a Prometheus textfile, mutual TLS identity, enrolment and the backoff poller, the Operation module with its migration and the three route groups, and an end-to-end test of the node program against the core on PostgreSQL. The native AOT binary links on the development machine.

Remains, recorded in [section 11](../11-risks-and-technical-debt/README.md): certificate renewal, the operator's agent in the catalogue (the gate already decides from the work token and refuses every agent without the `operate_nodes` tool), operator screens, a configurable poll interval, lease renewal, observation retention, running the unit file and the polkit rule on a real machine, and the migration from the Rust observer ([ADR-0020](../09-architecture-decisions/ADR-0020-migrate-incrementally.md)).

## Decided in the build

The operator, not the core, holds the authority that signs node certificates; the core holds only the trust anchor. The reading and action catalogue is closed in `DomusMind.Node.Protocol`. Windows and macOS need an equivalent of the systemd confinement before the program runs there.

In Production, the node listener is a separate transport from the household's canonical web origin. The origin middleware admits `/node` only on the configured actual local node port over HTTPS with a client certificate; Kestrel validates its chain and Operation binds its fingerprint before handlers. A supplied Host or forwarded-port header cannot select that boundary. The household listener continues to reject node routes. Node administration accepts an authenticated account explicitly listed in `Operation:Operators:UserIds`, as well as the retained operator-role path. That list defaults empty and is independent of `Platform:Operators:UserIds`, which admits home-connection operators and the configured Suricata owner. Household membership, management or home-connection operator access alone never grants node administration. The owner confirmed on 1 January 2027 that the two lists stay apart ([#568](https://github.com/juangcarmona/domusmind/issues/568)): one platform operator can be in both, and being in one gives nothing of the other. Production BFF sessions retain the local account ID rather than provider roles.

When enabling `Operation:NodeEndpoint`, explicitly configure the household listener too, for example `Kestrel:Endpoints:Household:Url=http://0.0.0.0:8080` alongside the node listener and its certificates. Kestrel's programmatic listener overrides URL-only defaults; `ASPNETCORE_URLS` alone does not preserve the web listener. Publish the node port only on the intended private host address and qualify both listeners before switching production. Enabling this transport does not enroll a node or create a grant.

<!-- pdac:cite id="BR-MACHINE-CHANGES" digest="sha256:fbc9f80691b061b67ef6c76dd8f890a4692d476359b110940c9af7374f14f612" -->
<!-- pdac:cite id="FR-NODE-OBSERVATIONS" digest="sha256:afba9caeea95b0eb38fadd41e6fb163fe599795b0bc6351304e1964f89db2b43" -->
<!-- pdac:cite id="UC-INSPECT-PLATFORM-NODES" digest="sha256:0080d30223dc6cff32793be97d70e59e4ec2d4434ed71b541b1ff93ac8d9715c" -->

## Read-only Suricata profile (#657)

[Operator-agent evolution](operator-agents-and-remote-execution.md) defines the migration and later execution phases. The first operator-owned profile is configured with `Platform:Suricata:OwnerAccountId`, `NodeId` and `Revision` (all required and default empty). Its owner must also be in `Platform:Operators:UserIds`. A changed owner, node or revision invalidates old work. Never use a family-agent name as authority.

The private web surface is `/administration/machines/suricata`. The core admits `operator-node-request` work and only the typed `read_node` tool. Operation queues memory, load and uptime readings against its existing registry, checks reviewed central grants and retains the node's local-policy refusals. It exposes no machine action to this profile. Node request claims recheck the originating operator work so cancelled or expired work cannot start queued reads. Already in-flight reads may finish, but cancelled work cannot disclose their result.

The agent work token remains generation-bound; all model calls use the core with local-only routing. A profile starts disabled until an owner, revision and enrolled node with all three reviewed grants are configured. Real-machine enrollment, policy and certificate continuity must be qualified separately from source tests.

<!-- pdac:cite id="BR-OPERATOR-NODE-DIAGNOSIS" digest="sha256:ebfd89a504d05518fd2097693ac4ccebc6157b33e1b942742918b1f0dc7f6c28" -->
<!-- pdac:cite id="UC-ASK-OPERATOR-SURICATA" digest="sha256:bc81ffc45fe5dc9727b8395913114cd8d70b71fd3297634bbf2f2d1049b749ca" -->
