---
id: ADR-0017
title: Run DomusMind as a core, an agents host and a node program
status: Accepted
date: "2026-12-23"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0017: Run DomusMind as a core, an agents host and a node program

The owner selected this direction on 23 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445). The owner accepted it on 23 December 2026. The [target container view](../05-building-block-view/platform-target-containers.md) draws it.

## Context

The product makes DomusMind the only authority over household records and permissions. Agents read and change household information only within a person's request, a trigger or a grant, and every read is checked. Hosted models receive household content only when a manager chose that provider. A household manager decides; agents interpret and propose.

Today the platform runs as many processes: the household app, a family backend and eight agent processes, and a Rust search service. A family generates little data and few requests.

## Decision

DomusMind has four programs of its own and two third-party services.

1. **Web app.** It runs in the browser and talks only to the core.
2. **Core (.NET).** One modular process that holds every household authority:
   - people, Agenda, tasks, lists, meals, things, documents and their permissions;
   - remembered facts, standing permissions and grants;
   - conversations, and the only Telegram receiver;
   - notices, publications and scheduled work;
   - sign-in, through the configured OIDC provider;
   - **knowledge and search** as a module: text extraction, passages, full-text and vector search in PostgreSQL. Heavy extraction runs as background work.
   - Only the core changes household data, and only the core reads the family's files in Nextcloud.
3. **Agents host (.NET).** One process hosts every agent: Owl, Elephant, Squirrel, Beaver, personal agents and the operator's agents. Agents reason, call models and propose. They have no access to household data except by asking the core, which checks the permission on every call. The host keeps only its own operational state: runs without household content, and skill versions. Agent memory and handoffs live in the core ([ADR-0021](ADR-0021-build-knowledge-on-dotnet-libraries.md)).
4. **Node program (.NET, Native AOT).** One per machine. See [ADR-0019](ADR-0019-reach-machines-through-an-outbound-node-program.md).
5. **PostgreSQL.** One server with one database per program: core (with pgvector) and agents, plus the removal ledger, kept apart from the core database so that it outlives a restore ([ADR-0027](ADR-0027-keep-removals-in-a-core-wide-ledger.md)). No program reads another's database.
6. **Model endpoints.** OpenAI-compatible endpoints chosen by the deployment: a gateway such as LiteLLM, llama.cpp servers, or several. Only the core calls them, and the core decides which one each call may use ([ADR-0028](ADR-0028-route-every-model-call-through-the-core.md)).

Communication:

- Web to core: HTTPS with the session cookie.
- Agents host to core: direct calls with a token bound to the claimed work item. Model calls also go through the core. The agents host asks the core for work and uses household data only through the core's typed tools ([ADR-0022](ADR-0022-agents-pull-work-and-use-typed-core-tools.md)). The core is the only place that decides what an agent may read or change.
- The core never calls the agents host. Agent work for a request or a trigger waits in the core's queue until the agents host claims it.
- Work that must survive a restart uses the queue in the core's database ([ADR-0018](ADR-0018-durable-work-in-postgresql.md)).

## Alternatives considered

- **Agents inside the core.** Fewer processes. A stuck or expensive agent would slow the web app and Telegram, and an agent's code would sit next to the household data it must not read directly.
- **Knowledge as its own process.** It was its own process because it was Rust. In .NET its permissions, data and transactions belong with the core, and PostgreSQL does the search. A separate process would add a network hop and a second copy of the permission check.
- **One process per agent.** Agents call models and wait. One host isolates them from the core; eight processes add operations for nothing.
- **One database for everything.** A single database would let the agents host reach household data, which the product forbids.

## Consequences

- The core grows: knowledge moves into it. Its modules keep their boundaries inside one process.
- Agents cannot bypass permissions by design, because they hold no household data access.
- Two program databases to back up and restore, plus the small removal ledger, backed up apart.
- A failure of the agents host leaves the web app, Agenda, lists and reminders working, as the product requires when agents stop.
- The contract between agents host and core is the main internal API. Its types are shared ([ADR-0016](ADR-0016-one-dotnet-platform.md)).

## References

- [Target context](../03-context-and-scope/platform-target-context.md) and [target containers](../05-building-block-view/platform-target-containers.md)
- [ADR-0015](ADR-0015-keep-one-telegram-receiver-and-store-conversations.md), which this keeps: one receiver in the core, conversations in its database

<!-- pdac:cite id="BR-AGENT-WORK-IS-GRANTED" digest="sha256:b8a02fc348511bdf54d1358af7636458854d799f8a0d9dea7c51d858e058d698" -->
<!-- pdac:cite id="BR-HOUSEHOLD-CONTENT-PROCESSING" digest="sha256:e4b8dd259463b3e22d475fca4b3b6b6fb073cf02ae90750278a31a6082ceca65" -->
<!-- pdac:cite id="BR-REMEMBERED-FACTS" digest="sha256:11291ac486db895ce9539bbaca678e8510b54c83e3272069a90a3a746f12d8b3" -->
<!-- pdac:cite id="CON-PRODUCTION-OIDC-SIGN-IN" digest="sha256:eb9059ccb8ca63b54036bb940fc2b5c472e06357b2e2084a9ad7900c88b490a3" -->
