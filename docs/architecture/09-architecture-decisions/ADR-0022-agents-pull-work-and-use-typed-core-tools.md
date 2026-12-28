---
id: ADR-0022
title: Run agents on pulled work with typed core tools and stored skill versions
status: Accepted
date: "2026-12-23"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0022: Run agents on pulled work with typed core tools and stored skill versions

The owner decided this on 23 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445). It details the agents host of [ADR-0017](ADR-0017-platform-containers.md). The [agents host components](../05-building-block-view/platform-agents-host-components.md) draw it.

## Context

The agents host is a separate process with no access to household data ([ADR-0017](ADR-0017-platform-containers.md)). It needs three things from the core: work to do, household data within a grant, and a way to change household data that the core checks.

Every tool offered to a model is sent with every call, with its name, description and parameters. That list, not the protocol that carries the call, is what costs tokens. Microsoft Agent Framework turns tools from an MCP server into the same `AIFunction` objects as tools written in C#, so a tool costs the same tokens either way.

The product lets agents improve their own skills: an agent proposes a version, an independent verifier runs named cases and estimates its reach, a small improvement can be activated on its own, and a version never changes once written. A person can return to an earlier version with one action.

## Decision

1. **Work is pulled.** The agents host claims agent work from the core's API, keeps it while it runs and reports the outcome there. The core never calls the agents host. The queue stays in the core's database ([ADR-0018](ADR-0018-durable-work-in-postgresql.md)).
2. **Tools are typed .NET functions.** Each tool is an `AIFunction` that calls the core's agent endpoints over HTTP with shared .NET types from one agent contracts assembly, `DomusMind.Agents.Contracts`; the agents host references no module's `.Contracts` ([ADR-0016](ADR-0016-one-dotnet-platform.md)).
3. **The core decides who is acting.** The agents host authenticates with its own client credentials. When it claims a work item, the core issues a short-lived token that names the item and its lease generation. On every call the core looks up the item again and derives the agent, the member it acts for, the grant, the allowed tools and the remaining budget, so a revoked grant stops the next read. Handlers see that as an agent principal. Nothing the agents host sends can widen it, and a token from an expired lease is refused.
4. **Agent endpoints live in the use-case file of the capability they expose,** mapped under an agent route group and allowed only to the agent principal; the command, validator and handler are the same as for the web. Agents cannot reach web endpoints.
5. **One budget per request.** When an agent asks another for help, the work is a child of the same item: one shared limit, and cancelling the item stops every part.
6. **An agent gets only its granted tools.** The tool list is built for each run from what the work allows that agent, not from a full catalogue. Tool descriptions are short. A large task goes to another agent offered as a single tool, so each agent carries few tools. The core enforces the same allowlist on every call. Knowledge search runs as a tool the model calls when needed, not before every call.
7. **Models and the web go through the core.** Model calls use the core's model endpoint ([ADR-0028](ADR-0028-route-every-model-call-through-the-core.md)). Web lookups are a core tool that checks the query against the web lookup rule; the agents host has no other outbound network.
8. **MCP stays for outside clients.** The core's `/mcp` endpoint ([ADR-0011](ADR-0011-expose-mcp-through-an-in-process-sdk-endpoint.md)) serves clients outside DomusMind. The agents host does not use it.
9. **Skills start as files and evolve in the agents database.**
   - The first version of each skill and its named cases are files in the repository, changed through pull requests.
   - Every later version is stored in the agents database and never changed. The database also keeps the verifier's results, the estimated reach, who or what proposed and decided it, and which version is active.
   - Going back makes an earlier stored version active again.
   - The named cases, the verifier and the activation policy change only through pull requests, never at runtime.

## Alternatives considered

- **Agents call the core through MCP.** Same token cost and the same permission check, but an extra protocol layer between two .NET programs that share types. Kept for clients outside DomusMind.
- **The core pushes work to the agents host.** The core would need to know whether the agents host is up and retry. Pulled work survives a stopped agents host with no extra logic.
- **Agents inside the core, calling handlers in-process.** No network hop, but agents would run next to household data they must not read directly. Rejected in [ADR-0017](ADR-0017-platform-containers.md).
- **Skills only as files.** Every improvement would need a pull request, so agents could not improve on their own as the product requires.
- **Skills only in the database.** The first versions and the named cases would not be reviewed with the code that uses them.

## Consequences

- Token use depends on how many tools each agent gets; it is measured per run.
- The agent endpoints and their contracts are versioned with the shared types, and the core checks every call.
- A stopped agents host delays agent work and loses none of it.
- Backups of the agents database must include skill versions and their history.

## References

- [ADR-0011](ADR-0011-expose-mcp-through-an-in-process-sdk-endpoint.md), [ADR-0016](ADR-0016-one-dotnet-platform.md), [ADR-0017](ADR-0017-platform-containers.md), [ADR-0018](ADR-0018-durable-work-in-postgresql.md)
- Microsoft Agent Framework: [function tools](https://learn.microsoft.com/agent-framework/agents/tools/function-tools) and [MCP tools](https://learn.microsoft.com/agent-framework/agents/tools/local-mcp-tools)

<!-- pdac:cite id="BR-AGENT-WORK-IS-GRANTED" digest="sha256:b8a02fc348511bdf54d1358af7636458854d799f8a0d9dea7c51d858e058d698" -->
<!-- pdac:cite id="BR-SKILL-ACTIVATION" digest="sha256:880015787057dd484acf11a1e0fb1cdf24146074a8ef28d3e15f1174517032ef" -->
<!-- pdac:cite id="FR-AGENT-SKILL-CHANGES" digest="sha256:5a76435242debf1b382e13207054e192239af6a0c0c62389059be459fdb49ec5" -->
<!-- pdac:cite id="LC-AGENT-SKILL" digest="sha256:1c12c029051ca7b031669f6442a436c836baeefdc681572f295cd20a980d88ae" -->
