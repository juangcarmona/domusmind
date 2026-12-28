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
| Skill verifier | Runs the named cases with the active and the proposed version, estimates the reach and records the results. The agent that proposed a version never verifies it. It runs under its own principal with no household grant: the named cases hold no household data. Its model is the local model reached through the core's model gateway ([ADR-0028](../09-architecture-decisions/ADR-0028-route-every-model-call-through-the-core.md)), configurable, with no hosted fallback; the production host still registers a stub that always fails until this is built. |
| Context providers | Agent Framework's `TextSearchProvider` and our own `AIContextProvider` and `ChatHistoryProvider`. They fetch permitted passages, remembered facts, agent memory, handoffs and conversation history from the core, which keeps all of them ([ADR-0021](../09-architecture-decisions/ADR-0021-build-knowledge-on-dotnet-libraries.md)). Search runs as a tool when the model needs it, and the history keeps references to passages, never their text. |
| Run log | Keeps each run's status, timing, model and token use in the agents database. It never keeps requests, documents, evidence or answers. |

## Skill changes

1. An agent proposes a version (a person proposing one is not built; see section 11). It is stored as a new version and is not active.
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
- The first skill files are repository files (`skills/owl/v2.md`, `skills/beaver/v1.md`). #449 replaced the code mapping (`SkillFiles`) with the skill store; the files only seed it.

## Built in #449

- **Store.** Tables `skills`, `skill_versions`, `skill_events` and `skill_evaluations` in the agents database. One database trigger rejects any change to a version's content, digest or provenance and any delete, and allows only the lifecycle moves PROPOSED to WAITING, ACTIVE or REJECTED, WAITING to ACTIVE or REJECTED, ACTIVE to RETIRED and RETIRED to ACTIVE (rollback). The event and evaluation tables are append-only and an evaluation must carry the digests of the versions it names. A partial unique index allows one ACTIVE version per skill. The store computes the digest and refuses text that is too large, binary or does not parse in its declared format (markdown, JSON or YAML).
- **Seeding.** At start the seeder inserts the newest repository file as version 1 of a skill that has no version. A repository file that differs from the stored first version is reported and never applied. The seeder is the only code that reads skill text from a file.
- **Running.** The runner reads the active version through the store when a run starts and keeps it for that run. Skill text adds no tool: the tool list comes only from the claim.
- **Verifier.** `SkillVerifier` runs the named cases (YAML files under `skills/<agent>/cases/`, shipped with the build, loaded from that folder only) against the active and the proposed version, with a scripted model in tests, and stores an evaluation bound to the proposed digest. It runs under no work token, so it reaches no household endpoint. A proposer equal to the verifier is refused.
- **Reach and policy.** `ReachEstimator` and `ActivationPolicy` are plain code. Reach is Small only for a text-only change on one agent that touches no never-small topic; a tool or limit change is Wide. `ActivationPolicy.Decide` returns Reject, Activate or Wait.
- **Work kinds.** A proposal and a decision reach the host as the work kinds `skill_proposal` and `skill_decision` (actions approve, reject, rollback and check). These items have no member, no grant and no tools. The host rechecks the exact version, digest, state, evaluation and that the active version is still the one the evaluation compared with, and refuses with `refused:<code>` otherwise.
- **Core side.** An agent proposes through the agent route group (`POST /api/agent/work/{id}/skills/{skill}/proposals`) and can only name a skill it uses. People decide through `POST /api/platform/skill-versions/{versionId}/decision`, roll back through `POST /api/platform/skills/{skill}/rollback`, switch automatic activation with `PUT /api/platform/skill-activation` (operator only, default off) and read `GET /api/platform/operator-notices`. The core checks the operator or manager role before queuing work.
- **Rollback and check.** A rollback makes a named earlier retired version active and retires the current one in one transaction. The post-activation check (`check` action) re-runs the named cases on the active and the replaced version and returns to the earlier one, with an operator notice, when a case is worse.

Family use and development powers stay apart. No code in the store, verifier, policy or the Platform skill use cases references git, GitHub, a process launcher or a deployment client, and the named cases, verifier and policy have no write path at runtime ([architecture tests](../08-crosscutting-concepts/README.md#governed-instructions-and-skills)). They change by pull request only.

## Not decided here

How the agents host's outbound network is limited in each deployment is decided at deployment. The gaps left by #449 are listed in [section 11](../11-risks-and-technical-debt/README.md#skills-slice-issue-449).

<!-- pdac:cite id="BR-AGENT-WORK-IS-GRANTED" digest="sha256:b8a02fc348511bdf54d1358af7636458854d799f8a0d9dea7c51d858e058d698" -->
<!-- pdac:cite id="BR-HOUSEHOLD-CONTENT-PROCESSING" digest="sha256:e4b8dd259463b3e22d475fca4b3b6b6fb073cf02ae90750278a31a6082ceca65" -->
<!-- pdac:cite id="BR-SKILL-ACTIVATION" digest="sha256:880015787057dd484acf11a1e0fb1cdf24146074a8ef28d3e15f1174517032ef" -->
<!-- pdac:cite id="LC-AGENT-SKILL" digest="sha256:1c12c029051ca7b031669f6442a436c836baeefdc681572f295cd20a980d88ae" -->
