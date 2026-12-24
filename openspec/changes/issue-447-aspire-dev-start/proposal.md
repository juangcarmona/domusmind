# Proposal

<!-- pdac-scope: cited -->

## Why

Issue #447 gives a clean checkout one repeatable development start for every program of the accepted platform: web app, core, agents host, PostgreSQL with one database per program, and a model gateway. ADR-0017 defines the programs, ADR-0018 the queue in the core database, ADR-0022 the pulled work, and ADR-0028 the model calls through the core. ADR-0020 decision 2 requires the move to a supported Aspire version before the platform is built on it; the AppHost still uses Aspire 13.6.1.

This change builds the smallest vertical thread that proves the topology: one household request goes core to queue to agents host and back through the core's model endpoint, with a visible bounded outcome when the model or the agents host is not available. It adds no agent capability: no typed household tools, no skills, no memory.

The thread serves the private-conversation journey, including its failure condition that unavailable agents or models leave the message in place, change nothing and tell the member:

<!-- pdac:cite id="UC-CHAT-ASK-ASSISTANT" digest="sha256:e66df42eb85e087fea2b76508e54a34508dd8ac39bbefc902e9d03a6a7faf19d" -->

<!-- pdac:cite id="BR-AGENT-WORK-IS-GRANTED" digest="sha256:b8a02fc348511bdf54d1358af7636458854d799f8a0d9dea7c51d858e058d698" -->

<!-- pdac:cite id="BR-HOUSEHOLD-CONTENT-PROCESSING" digest="sha256:e4b8dd259463b3e22d475fca4b3b6b6fb073cf02ae90750278a31a6082ceca65" -->

Product behaviour does not change; no Product Change is needed. The request endpoint is an engineering vehicle for the thread (see gaps); #438 and #450 attach the real conversation entry points.

## What Changes

- **Aspire 17.0.2** replaces 13.6.1 in `DomusMind.AppHost` (SDK and hosting packages), on .NET 10 (`net10.0`, LTS supported until November 2028). `DomusMind.Deployment` (production packaging, out of scope) is kept building on the version its own build requires; see gaps.
- **PostgreSQL** uses the pgvector image. One server, two databases: `domusmind` (core, `vector` extension) and `agents`. One login role per program, each owning only its database, none able to connect to the other. All passwords are dev-only Aspire parameters.
- **New projects:** `DomusMind.Modules.Platform` (schema `platform`: queue, leases, notify), `DomusMind.Modules.ModelGateway` (schema `models`: model endpoints in use, call records), `DomusMind.Agents.Contracts` (shared types, ADR-0022 decision 2), `DomusMind.Agents.Host` (Microsoft Agent Framework, own database), `DomusMind.Dev.ModelStub` (OpenAI-compatible stub, development only), `DomusMind.ServiceDefaults` (OpenTelemetry and health endpoints for the new programs).
- **Queue (ADR-0018):** `platform.work_items` written by the enqueue use case; claim with `FOR UPDATE SKIP LOCKED`; lease with generation and expiry; heartbeat; expiry returns the item to the queue; deadline and attempt limit produce a visible final state; `pg_notify` on enqueue and a long poll that `LISTEN` wakes.
- **Agent API (ADR-0022):** the agents host authenticates with client credentials; claiming issues a short-lived work token naming the item and its lease generation; the core re-reads the item on every call.
- **Model gateway (ADR-0028):** the core exposes an OpenAI-compatible chat endpoint to the agents host only. Configured endpoints (name, models, local or hosted) sit behind it; in development the one configured endpoint is the stub, or a local Ollama model when the developer selects it. The core records the endpoint name and kind of each call, without content.
- **Household request:** `POST /api/agent-requests` (signed-in member) enqueues; `GET /api/agent-requests/{id}` returns status, outcome code and which endpoint answered.
- **Telegram:** the AppHost passes no bot token and sets `Telegram__Enabled=false`; the core's receiver refuses to start in the Development environment unless `Telegram:AllowDevelopmentReceiver` is true, which no development configuration sets.
- **Observability:** every program exposes health endpoints and exports logs, traces and metrics to the Aspire dashboard; no household content or request text enters telemetry (ADR-0025 decision 5).
- Documentation: sections 05, 06 (new runtime flow), 07, 11, `docs/devops.md` local development.

## Capabilities

### New Capabilities

- `agent-request-roundtrip`: a household request queued in the core, pulled by the agents host, answered through the core's model endpoint, with bounded visible outcomes.
- `development-start`: one command starts every program with dev-only credentials, and never touches Telegram production.

### Modified Capabilities

None.

## Open decisions of the issue, resolved from the docs

| Open decision | Answer | Source |
| --- | --- | --- |
| Which Aspire, .NET and Agent Framework versions | Aspire 17.0.2 (latest stable on NuGet, supports `net10.0`; ADR-0020 says 13.6 is unsupported and 17 is the supported major); .NET stays 10 (LTS to November 2028, the installed SDK 10.0.116, and every package below lists `net10.0`); `Microsoft.Agents.AI` 1.29.0 (stable, `net10.0`) with `Microsoft.Extensions.AI` 11.1.0 and `Microsoft.Extensions.AI.OpenAI` 11.1.0 as the `IChatClient` base, re-checked against learn.microsoft.com and NuGet at the start of slice 5 | ADR-0020 decision 2; baseline "Aspire 17, the only supported version"; Microsoft Learn "Releases and support for .NET"; NuGet metadata read on 24 December 2026 |
| Does the node program or Rust take part | No | Issue scope; ADR-0016 decisions 1, 4, 5 |
| One database per program | `domusmind` (core, pgvector) and `agents`, one role each, one server | ADR-0017 decision 5 |
| Where the queue lives | `platform` schema in the core database; no broker | ADR-0018 decisions 1, 4, 6 |
| Who calls whom | The agents host claims work through the core's HTTP API; the core never calls the host | ADR-0017 communication; ADR-0022 decision 1 |
| How a claim is held | Lease with generation, renewed by heartbeat; expiry requeues; every change carries an idempotency key | ADR-0018 decision 5; ADR-0022 decision 3 |
| How the host waits for work | Long poll woken by `LISTEN`/`NOTIFY` | ADR-0018 decision 5 |
| Who calls models | Only the core; the host uses an ordinary `IChatClient` against the core's OpenAI-compatible endpoint | ADR-0028 decision 1; ADR-0022 decision 7 |
| What the gateway is in development | A deployment choice, configured as an endpoint: a stub program in development, optionally a local model; DomusMind records name, models and local or hosted only | ADR-0028 decision 2; ADR-0017 decision 6 |
| Refusal when no endpoint can answer | The call is refused; never another provider | ADR-0028 decision 3 |
| Agents host data access | Own database for operational state only; run log without content | ADR-0017 decision 3; agents-host components "Run log" |
| Module form of new core parts | Own assembly, schema, DbContext, history table in its schema | ADR-0023 decisions 1, 3 |
| Request vehicle | Command and query as one-file use cases with Minimal API endpoints, dispatched through the chain | ADR-0026 decisions 1, 2, 5; ADR-0025 |
| Telegram in development | No receiver in a development start | ADR-0015 decision 1 (one receiver); issue acceptance |

## Docs silent: smallest reversible option, recorded as gaps

- How a test tells stub from real: the ADRs record the endpoint name and local or hosted. The stub is a configured endpoint named `dev-stub`; the outcome returns `answeredBy` with the endpoint name and `kind` (`stub` or `real`), where `kind` comes from the endpoint configuration flag `IsStub` that only the development configuration sets. Reversible: remove the flag and the field.
- What the request endpoint is: the product defines Chats and Telegram as the entry points, both unbuilt in the platform. `POST /api/agent-requests` accepts a short text and a fixed agent name (`owl`), returns 202 and an id. It is a development vehicle behind the normal sign-in and household membership checks; #438 and #450 replace it.
- How a running run learns its lease expired (named "not decided" in the agents-host components): the heartbeat response and the next core call return 409 for a stale generation; the host cancels the run through its `CancellationToken`.
- Bounds: lease 30 s, heartbeat every 10 s, long poll 25 s, model call timeout 20 s, 2 attempts, request deadline 90 s. Configurable, development values only.
- Development service credentials for the agents host: client id and secret parameters, with the work token an HMAC-signed value from a development key. ADR-0013 (production OIDC) does not cover service principals.
- The agents-host project layout, Contracts type names and the `platform` table columns: not in the docs; taken from the design below.
- pgvector: the extension is created by the development init script (needs superuser); production creation is an operator step.
- Testcontainers versus `DOMUSMIND_TEST_POSTGRES`: as decided in #474, Testcontainers by default and the variable overrides. Acceptance for this change counts PostgreSQL-backed tests that ran, with zero skipped among the new tests.
- Warning baseline: 18 from #474 (NU1902/NU1903 advisories and ASPIRE004). Acceptance is no new warning; fewer is welcome and the Aspire 17 move is expected to remove some.

## ADR obligations that depend on code not yet written (open gaps)

- ADR-0025 transaction decorator: still not built. The enqueue command writes only the `platform` schema, so it needs none. The obligation "a change that also queues work commits in one transaction" (ADR-0018 decision 4, ADR-0023 shared connection) is not exercised; carried to the first module that queues work.
- ADR-0018 decision 4: the event log in the `platform` schema and delivery of cross-module domain events from the queue: not built.
- ADR-0018 decision 3: agent work in the same table is built; scheduled triggers, notices, extraction and uncertain-send items are not.
- ADR-0022 decisions 2, 4, 5, 6, 9: typed tools, agent route group inside capability use-case files, child items with a shared budget, granted tool lists and skill versions: not built (#449, #450). The agent endpoints here live in the Platform module.
- ADR-0022 decision 3: the principal carries item and generation only; agent, member, grant, tool allowlist and budget are not derived yet (no grants exist).
- ADR-0028 decisions 3, 4, 5: routing by document content, marking stored content, hosted-provider selection by a manager and "endpoints accept calls only from the core" (network-level) are not built. Only the refusal when no endpoint can answer and the no-fallback rule are.
- ADR-0017: the agents host's outbound network limit is a deployment concern; development only passes the core's URL, and no test proves isolation.
- ADR-0021: pgvector is installed and tested for availability; no knowledge schema.
- BR-STOPPING-AGENTS: no stop switch; #450.
- ADR-0024: new modules must pass DMARCH001, 002, 003, 005, 006 and DMARCH004 for `.Contracts` with no suppression; an architecture test for "the agents host references only `DomusMind.Agents.Contracts`" is added and must find a non-zero number of projects and files.
- `DomusMind.Deployment` (production compose packaging) stays on the Aspire version its build supports if 17 cannot publish Docker Compose yet; recorded in evidence.
- Real-model run: the stub proves the topology. A run against a local Ollama model is a manual step recorded in evidence; it is not a CI test.

## Impact

`DomusMind.AppHost`, `DomusMind.slnx`, new projects under `src/backend/`, `DomusMind.Api` (Program.cs composition, Telegram guard), `DomusMind.Infrastructure` (Telegram worker guard), tests (new `DomusMind.Platform.Tests`, `DomusMind.AppHost.Tests`, `DomusMind.Agents.Host.Tests`; `DomusMind.ArchitectureTests`), `infra/` (development init script), sections 05, 06, 07, 11 and `docs/devops.md`.
