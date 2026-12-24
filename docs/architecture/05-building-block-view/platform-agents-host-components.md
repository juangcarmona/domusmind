---
title: Agents host components
description: Accepted C4 component view of the agents host, decided with the owner on 23 December 2026.
---

# Agents host components (C4 level 3)

**Accepted target, not current state.** Accepted by the owner on 23 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445). [ADR-0022](../09-architecture-decisions/ADR-0022-agents-pull-work-and-use-typed-core-tools.md) records the decisions. The [target containers](platform-target-containers.md) place the agents host in the platform.

```mermaid
flowchart TB
    accTitle: Components of the agents host
    core["Core<br/>queue, permissions, household data"]
    agentsdb[("Agents database")]
    repo["Repository files<br/>first skill versions, named cases"]

    subgraph host["Agents host"]
        intake["Work intake"]
        runner["Agent runner"]
        tools["Tool set"]
        coreclient["Core client"]
        skills["Skill store"]
        verifier["Skill verifier"]
        runs["Run log"]
        context["Context providers"]
    end

    intake -- "claims work, reports outcome" --> coreclient
    intake --> runner
    runner -- "active skill version" --> skills
    runner -- "granted tools" --> tools
    tools --> coreclient
    coreclient -- "typed HTTP, token bound to the work item" --> core
    runner -- "model calls" --> coreclient
    runner --> runs
    runner -- "search, memory, history" --> context
    context --> coreclient
    runner -- "proposed version" --> skills
    verifier -- "runs named cases" --> runner
    verifier --> skills
    skills -- "asks a person, tells the operator" --> coreclient
    skills --> agentsdb
    runs --> agentsdb
    repo -. "seeds" .-> skills
```

| Component | Responsibility |
| --- | --- |
| Work intake | Claims agent work from the core with a long poll, renews its lease while it runs, and reports the outcome or the failure. With each item the core issues a short-lived token that fixes the agent, the member it acts for, the grant, the allowed tools and the budget. |
| Agent runner | Builds a Microsoft Agent Framework agent for one run from the agent's active skill versions, and its tool set, and runs it. The core chooses the model endpoint for every call. Another agent can be offered to it as one tool. |
| Tool set | Builds, for each run, only the tools the work allows that agent. Each tool is an `AIFunction` with a short description. |
| Core client | Calls the core's agent endpoints and its model endpoint with the work item's token and shared .NET types. Every change carries an idempotency key. It holds no household data between runs and is the host's only outbound connection. |
| Skill store | Keeps every skill version unchanged, the active version of each skill, and who or what proposed, verified and activated it. It seeds the first versions from the repository. Going back makes an earlier version active. |
| Skill verifier | Runs the named cases with the active and the proposed version, estimates the reach and records the results. The agent that proposed a version never verifies it. It runs under its own principal with no household grant: the named cases hold no household data. |
| Context providers | Agent Framework's `TextSearchProvider` and our own `AIContextProvider` and `ChatHistoryProvider`. They fetch permitted passages, remembered facts, agent memory, handoffs and conversation history from the core, which keeps all of them ([ADR-0021](../09-architecture-decisions/ADR-0021-build-knowledge-on-dotnet-libraries.md)). Search runs as a tool when the model needs it, and the history keeps references to passages, never their text. |
| Run log | Keeps each run's status, timing, model and token use in the agents database. It never keeps requests, documents, evidence or answers. |

## Skill changes

1. An agent or a person proposes a version. It is stored as a new version and is not active.
2. The verifier runs it in a separate run. The named cases and the verifier's code come only from the repository.
3. If the reach is small, the version does no worse on any case and automatic activation is on, the skill store activates it and tells the operator through the core.
4. Otherwise the skill store asks a person through the core: the operator, or a household manager when only the family is affected. The answer comes back as work.
5. Agents use the new active version from their next run.

Automatic activation starts off. Only the operator turns it on, after seeing the verifier's results.

## Decided in #450

- Typed tools: `search_knowledge` (Beaver), `ask_specialist` and `read_specialist_result` (Owl). The claim lists the tool names; the tool set builds only those, each with a one-line description, and none takes a member, an agent or a scope.
- Another agent is offered to Owl as the tool `ask_specialist`; a specialist cannot delegate further. Owl waits by polling `read_specialist_result` inside the request deadline and reports a part that did not finish as missing.
- The host runs several claim loops (`Agents:Concurrency`, default 4) so that a part can be claimed while Owl waits.
- A tool call that the core answers 401, 404 or 409 ends the run and reports nothing; the lease check on every call replaces the need for the host to learn of expiry by itself.
- The first skill files are repository files (`skills/owl/v2.md`, `skills/beaver/v1.md`) mapped to a version in code until the skill store exists.

## Not decided here

The tables of the agents database beyond the run log, the format of stored skill versions and how skills are verified, and how the agents host's outbound network is limited in each deployment are designed when the skill store is built ([#449](https://github.com/juangcarmona/domusmind/issues/449)) and at deployment.

<!-- pdac:cite id="BR-AGENT-WORK-IS-GRANTED" digest="sha256:b8a02fc348511bdf54d1358af7636458854d799f8a0d9dea7c51d858e058d698" -->
<!-- pdac:cite id="BR-HOUSEHOLD-CONTENT-PROCESSING" digest="sha256:e4b8dd259463b3e22d475fca4b3b6b6fb073cf02ae90750278a31a6082ceca65" -->
<!-- pdac:cite id="BR-SKILL-ACTIVATION" digest="sha256:880015787057dd484acf11a1e0fb1cdf24146074a8ef28d3e15f1174517032ef" -->
<!-- pdac:cite id="LC-AGENT-SKILL" digest="sha256:1c12c029051ca7b031669f6442a436c836baeefdc681572f295cd20a980d88ae" -->
