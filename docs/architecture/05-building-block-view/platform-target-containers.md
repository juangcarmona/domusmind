---
title: Target platform containers
description: Accepted C4 container view of DomusMind as one .NET platform, decided with the owner on 23 December 2026.
---

# Target platform containers (C4 level 2)

**Accepted target, not current state.** Accepted by the owner on 23 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445). [ADR-0017](../09-architecture-decisions/ADR-0017-platform-containers.md) records the decision. The [current building blocks](README.md) describe what runs today. Components inside each container (C4 level 3) are designed when that container's work starts ([ADR-0020](../09-architecture-decisions/ADR-0020-migrate-incrementally.md)). The [agents host components](platform-agents-host-components.md) are designed.

```mermaid
flowchart TB
    accTitle: Target containers of DomusMind
    people["Family, managers, operator"]
    telegram["Telegram"]
    idp["OIDC provider"]
    ha["Home Assistant"]
    files["Family filesystem"]
    outlook["Outlook"]
    pubweb["Public web pages"]
    metrics["Prometheus and Loki"]
    providers["Model providers"]
    gateway["Model endpoints<br/>OpenAI-compatible,<br/>deployment's choice"]

    subgraph dm["DomusMind"]
        webapp["Web app<br/>TypeScript, in the browser"]
        core["Core<br/>.NET, modular<br/>household authority, permissions,<br/>conversations and Telegram receiver,<br/>knowledge and search, durable work"]
        agents["Agents host<br/>.NET, Microsoft Agent Framework<br/>Owl, Elephant, Squirrel, Beaver,<br/>personal and operator agents"]
        coredb[("Core database<br/>PostgreSQL with pgvector")]
        agentsdb[("Agents database<br/>PostgreSQL")]
    ledgerdb[("Removal ledger<br/>PostgreSQL, backed up apart")]
        node["Node program<br/>.NET Native AOT, one per machine"]
    end

    people --> webapp
    people <--> telegram
    webapp -- "HTTPS" --> core
    telegram <-- "Bot API" --> core
    core -- "sign-in" --> idp
    agents -- "claims work, typed tools, models,<br/>token bound to the work item" --> core
    core --> coredb
    agents --> agentsdb
    core --> ledgerdb
    core -- "every model call,<br/>endpoint chosen by the core" --> gateway
    gateway --> providers
    core --> ha
    core --> files
    core --> outlook
    core -- "web lookups" --> pubweb
    core --> metrics
    node -- "outbound, mutual TLS" --> core
```

| Container | Owns | Does not |
| --- | --- | --- |
| Web app | Screens for members, managers and the operator | Hold data or call anything but the core |
| Core | Every household record and permission; conversations; remembered facts, agent memory and handoffs; knowledge and search; durable work; sign-in; access to Home Assistant, the family filesystem and Outlook | Run agents |
| Agents host | Agent reasoning, model calls, runs and skill versions | Read or change household data except through the core, or keep household content |
| Node program | Observations and listed actions on its own machine, under its local policy | Accept inbound connections or run anything outside its list |
| Core database | Household data, queue, passages and vectors | Get read by another program |
| Agents database | Agent operational state | Hold household records |
| Removal ledger | Every removal record, kept apart so that it outlives a restore of the core database | Hold household content |
| Model endpoints | Local and hosted models behind OpenAI-compatible endpoints: a gateway, llama.cpp or several, chosen by the deployment and called only by the core | Decide which provider a request may use |

Durable work uses a queue in the core database ([ADR-0018](../09-architecture-decisions/ADR-0018-durable-work-in-postgresql.md)). Machines are reached only through the node program ([ADR-0019](../09-architecture-decisions/ADR-0019-reach-machines-through-an-outbound-node-program.md)).

<!-- pdac:cite id="BR-AGENT-WORK-IS-GRANTED" digest="sha256:b8a02fc348511bdf54d1358af7636458854d799f8a0d9dea7c51d858e058d698" -->
<!-- pdac:cite id="BR-HOUSEHOLD-CONTENT-PROCESSING" digest="sha256:e4b8dd259463b3e22d475fca4b3b6b6fb073cf02ae90750278a31a6082ceca65" -->
<!-- pdac:cite id="FR-NODE-OBSERVATIONS" digest="sha256:afba9caeea95b0eb38fadd41e6fb163fe599795b0bc6351304e1964f89db2b43" -->
