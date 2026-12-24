---
title: Node program components
description: Accepted C4 component view of the node program that runs on each machine, decided with the owner on 24 December 2026.
---

# Node program components (C4 level 3)

**Accepted target, not current state.** Accepted by the owner on 24 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445). [ADR-0019](../09-architecture-decisions/ADR-0019-reach-machines-through-an-outbound-node-program.md) records the decision. One node program runs on each machine; the Rust node observer keeps serving until this program gives the same results ([ADR-0020](../09-architecture-decisions/ADR-0020-migrate-incrementally.md)).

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
        reporter["Result reporter"]
    end

    subgraph core["Core: homes and operation module"]
        registry["Node registry"]
        nodequeue["Node requests"]
        confirm["Change confirmation"]
        observations["Observations"]
    end

    operator --> confirm
    confirm --> nodequeue
    poller -- "outbound mutual TLS,<br/>claims requests" --> nodequeue
    identity --> poller
    poller --> policy
    policyfile -. "read-only" .-> policy
    policy --> readers
    policy --> actions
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
| Request poller | Calls the core over mutual TLS and claims the requests addressed to this node. It opens no inbound port; when the core is unreachable it waits and retries. |
| Policy guard | Checks every request against the local policy file, which lists the readings allowed and the actions allowed with their fixed arguments. Anything else is refused on the machine, whatever the core asks. It reports the policy's version and hash, never its contents. |
| Readers | A closed set of readings: service state from systemd, uptime, disk, memory and load from the operating system. They need no root, no shell and no container socket. Metrics and logs are read from Prometheus and Loki, not here. |
| Action runner | Runs a listed action, such as restarting a named service, through systemd. A local authorization rule on the machine lets the program's user restart only the listed services, so the policy is enforced twice. Each request carries an idempotency key and runs at most once. |
| Result reporter | Returns each reading with its source and time, and after an action what the machine reports afterwards. If an action's outcome cannot be confirmed, it reports the outcome as unknown and does not retry. |

The program runs as its own unprivileged user under systemd sandboxing: read-only file system, no new privileges, a system-call filter and outbound network only to the core.

## In the core

The homes and operation module keeps the node registry, the requests waiting for each node, the operator's confirmation of each change and the observations with their age. Only the operator and the operator's own agents can create node requests. A reading is shown with its source and age; a node with no recent observation is unknown, never healthy, and a laptop that is often offline is shown as last seen.

## Not decided here

Who holds the authority that signs node certificates, the enrolment screens, the reading and action catalogue, and how the HTTPS edge passes client certificates to the core are designed when the node program is built ([#453](https://github.com/juangcarmona/domusmind/issues/453)). Windows and macOS need an equivalent of the systemd confinement before the program runs there.

<!-- pdac:cite id="BR-MACHINE-CHANGES" digest="sha256:6539b699e0f505e07a405174d6de0f73c2dc824b04471c9429d3a66595119252" -->
<!-- pdac:cite id="FR-NODE-OBSERVATIONS" digest="sha256:afba9caeea95b0eb38fadd41e6fb163fe599795b0bc6351304e1964f89db2b43" -->
<!-- pdac:cite id="UC-INSPECT-PLATFORM-NODES" digest="sha256:0080d30223dc6cff32793be97d70e59e4ec2d4434ed71b541b1ff93ac8d9715c" -->
