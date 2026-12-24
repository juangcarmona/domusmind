# Design

<!-- pdac-scope: none reason="Engineering design for ADR-0017, 0018, 0022 and 0028; product behaviour is unchanged." -->

## Context

Today `DomusMind.AppHost` (Aspire 13.6.1) starts PostgreSQL 17.6 with one database `domusmind`, Keycloak, the API, an optional Ollama resource and the Vite web app. The core already has the Telegram ingress, answer and publication workers, disabled unless `Telegram:Enabled` is true. There is no agents host, no `platform` schema, no model endpoint in the core. Herd and YAKER were read only as behaviour reference (lease and long-poll vocabulary); no code is copied.

## Programs and dependencies

```
web-app --> api (core) --> postgres: domusmind (pgvector)
                 ^   \--> model endpoint: dev-stub (or optional Ollama)
                 |
agents-host ------+   (pulls work, model calls, heartbeat: all to the core)
     \--> postgres: agents
```

The core never calls the agents host. The agents host knows one outbound URL, the core. The stub is reachable only from the core in the Aspire network (the host gets no reference to it).

## Decisions

### Versions

Aspire 17.0.2 on `net10.0`; `Microsoft.Agents.AI` 1.29.0; `Microsoft.Extensions.AI` and `.OpenAI` 11.1.0; `Npgsql.EntityFrameworkCore.PostgreSQL` stays at the core's version unless a package forces the same major (one version per solution); `Pgvector.EntityFrameworkCore` 0.3.0 in the core test only. Every version is re-read from NuGet and learn.microsoft.com at the start of the slice that adds it and the result goes in the evidence note. If Aspire 17 and the Ollama community integration do not work together, Ollama becomes an opt-in resource added only when `Models:Local` is set, and the stub stays the default (baseline: "decides the upgrade and the Ollama replacement").

### Databases and credentials

- Image `pgvector/pgvector` with a 17-based tag. One init script (`infra/dev-postgres/init.sql`, mounted by `WithInitFiles`) creates roles `domusmind_core` and `domusmind_agents`, databases `domusmind` and `agents` owned by them, `REVOKE CONNECT ... FROM PUBLIC`, and `CREATE EXTENSION vector` in `domusmind`.
- Passwords are Aspire parameters (`secret: true`) with generated development values, one per role, plus `agents-client-secret`, `work-token-key` and `stub-api-key`. No value is a production secret; none is written to the repository.
- The core connection string uses `domusmind_core`; the agents host uses `domusmind_agents`. A test connects with each role to the other database and expects refusal.

### Platform module (`DomusMind.Modules.Platform`, schema `platform`)

Table `work_items`: `id` uuid, `kind` text (`agent-request`), `agent` text, `payload` jsonb (request text, never logged), `status` (`queued`, `claimed`, `completed`, `failed`, `expired`), `outcome_code`, `outcome` jsonb (answer text and `answeredBy`), `attempts`, `max_attempts`, `deadline_at`, `lease_generation` int, `lease_expires_at`, `claimed_by`, `idempotency_key` unique, timestamps. Index on `(status, lease_expires_at)`.

- **Enqueue:** one insert; `SELECT pg_notify('platform_work', '')` in the same statement batch and transaction, so waiters wake only for committed items.
- **Claim:** `UPDATE ... WHERE id = (SELECT id ... WHERE status = 'queued' AND deadline_at > now() ORDER BY created_at FOR UPDATE SKIP LOCKED LIMIT 1) RETURNING ...` increments `lease_generation` and `attempts` and sets `lease_expires_at`.
- **Heartbeat, complete, fail:** each statement filters on `id`, `lease_generation` and `status = 'claimed'`; zero rows affected maps to 409 (stale lease). Complete and fail are idempotent for the same generation and key.
- **Reaper (`BackgroundService`):** every 5 s, claimed items with an expired lease return to `queued` while attempts remain, else become `failed` with `outcome_code = lease_lost`; queued or claimed items past `deadline_at` become `expired` with `outcome_code = agents_unavailable`. This is the visible bounded outcome when the host is down.
- **Long poll:** one dedicated Npgsql connection per core process holds `LISTEN platform_work`; waiters register a `TaskCompletionSource` list; a notification or a 25 s timeout releases them; each released waiter retries the claim. If the listener drops it reconnects and wakes everyone (polling fallback every 5 s inside the wait loop), so a lost notification cannot stall work.
- Module form per ADR-0023: own assembly, `PlatformDbContext`, history table `platform.__ef_migrations_history`, `PlatformModule` with register, migrate and map methods; `DomusMind.Modules.Platform.Contracts` (added with the gateway, slice 4) holds only the work-token policy name, the claim names, `WorkTokenSubject` and `IWorkLeases`, so the Model gateway module can accept a work token and re-read the lease without referencing the Platform implementation (DMARCH002).

### Agent API and principal

`DomusMind.Agents.Contracts` holds request and response records (`ClaimWorkRequest`, `WorkItemDto`, `HeartbeatResponse`, `CompleteWorkRequest`, `FailWorkRequest`, outcome codes) and no household types. Routes under `/api/agent`: `POST /work/claim?wait=`, `POST /work/{id}/heartbeat`, `POST /work/{id}/complete`, `POST /work/{id}/fail`. Authentication scheme `AgentHost`: client credentials (`client_id`, secret from parameters) are exchanged at `POST /api/agent/token` only for a claim; the claim response carries a work token (HMAC-SHA256, 5 minute life, claims `item` and `gen`). Complete, heartbeat and the model endpoint accept only a work token and re-read the item: wrong generation or non-`claimed` status gives 409, an unknown token 401. Web sessions cannot reach these routes (separate scheme and policy; an OpenAPI test lists the routes under the agent group).

### Model gateway (`DomusMind.Modules.ModelGateway`, schema `models`)

- `POST /v1/chat/completions` (OpenAI wire format; non-streaming only in this change) allowed only to a work token. The gateway selects the first configured endpoint whose models include the requested model and that is allowed; none gives 503 `no_allowed_endpoint` (ADR-0028 decision 3, no fallback).
- Configuration `Models:Endpoints[]`: `Name`, `BaseUrl` (including `/v1`), `ApiKey`, `Models[]`, `Kind` (`Local` or `Hosted`), `IsStub`; `Models:UpstreamTimeout` (default 20 s). Hosted endpoints stay unselectable because the manager-selection record does not exist (gap). A stub endpoint is selectable only when `IHostEnvironment.IsDevelopment()`. A successful answer carries the headers `X-DomusMind-Endpoint` (name) and `X-DomusMind-Answered-By` (`stub` or `real`), which the host reports as `answeredBy`.
- Upstream call through a named `HttpClient` with a 20 s timeout and no automatic retry; failure or timeout gives 502/504 to the host with code `model_unavailable`.
- `models.model_calls`: item id, endpoint name, kind, status code, duration, tokens when present. No prompt, no answer.
- Dev stub `DomusMind.Dev.ModelStub`: minimal ASP.NET app answering `/v1/chat/completions` with `STUB: ` plus a deterministic summary of the last user message length (not the text), model id `dev-stub-1`; refuses calls without its API key; used by tests and Aspire.

### Agents host (`DomusMind.Agents.Host`)

- Worker: loop of claim (long poll), start a heartbeat task, run, complete or fail, stop heartbeat. A `CancellationTokenSource` linked to the heartbeat: a 409 cancels the run.
- Agent runner: `ChatClientAgent` built from an `IChatClient` (`OpenAIClient` with the core's `/v1` as endpoint and the work token as the key, via `Microsoft.Extensions.AI.OpenAI`), instructions from a repository file `skills/owl/v1.md` (first skill version as a file, ADR-0022 decision 9; no skill store yet). No tools in this change.
- Agents database: `AgentsDbContext`, table `runs` (item id, agent, status, started and finished times, model name, token counts); no text. Migrated at startup. Its connection string is the only database the host can reach.
- References only `DomusMind.Agents.Contracts` and `DomusMind.ServiceDefaults` among project references; architecture test enforces it.
- Telemetry: `EnableSensitiveData` false; a marker test sends a unique string as request text and asserts it is in no log, trace or metric captured in memory.

### Household request

`CreateAgentRequest` and `GetAgentRequest` use cases in the Platform module (ADR-0026 form: one file each with endpoint, record and handler), dispatched through the ADR-0025 chain. Authorization stays in the handler: only a signed-in household member, and `GET` only for the requesting member. `GET` returns `{ id, status, outcomeCode, answer, answeredBy: { endpoint, kind } }`.

Outcomes: `completed`; `failed` with `model_unavailable` (gateway down, after `max_attempts` 2); `failed` with `lease_lost`; `expired` with `agents_unavailable`; `failed` with `no_allowed_endpoint`. Worst case end to end is bounded by `deadline_at` (90 s). The member sees the code and a plain sentence from the web app later; this change returns the code.

### Telegram guard

`Telegram:Enabled` already defaults to false. Two more protections: (1) the AppHost sets `Telegram__Enabled=false` on every project resource and does not read a bot token parameter; (2) `TelegramIngressWorker` and the publication and answer workers refuse to run when `IHostEnvironment.IsDevelopment()` unless `Telegram:AllowDevelopmentReceiver` is true. A test starts the worker in Development with `Enabled=true` and asserts that no Telegram HTTP call is made (fake handler), and an AppHost model test asserts that no resource carries a variable whose name contains `Telegram` other than the disabling flag, and that no resource defines `setWebhook`, tunnels or proxy routes. The production bot is never contacted from a development start, so its routes cannot change.

### Aspire dashboard

Programs added with `AddProject`, `WithHttpHealthCheck("/health")` and `WaitFor` on their database; `DomusMind.ServiceDefaults` adds `/health` (readiness) and `/alive` (liveness), OpenTelemetry logs, traces and metrics through `OTEL_EXPORTER_OTLP_ENDPOINT` injected by Aspire. Redaction follows ADR-0025 decision 5. The AppHost test builds the model with `DistributedApplicationTestingBuilder` and asserts each program resource has a health annotation and each database a parent server; a gated start test (Docker present) starts the whole graph and asserts `Healthy` for each program.

## Test strategy

- Platform: PostgreSQL tests (Testcontainers pgvector image, or `DOMUSMIND_TEST_POSTGRES`): two concurrent claimers get distinct items; stale generation refused; lease expiry requeues; deadline gives `expired`; `NOTIFY` wakes a long poll in under a second; an empty poll returns after the wait; idempotent complete.
- Agent API: `WebApplicationFactory` tests for auth failures, route group and OpenAPI.
- Gateway: in-process fake upstream; selection, refusal, timeout, recorded endpoint, no-content marker.
- End to end (Agents.Host.Tests): core factory plus the real host worker plus the real stub app in memory; asserts `answeredBy.kind == stub`, gateway down gives `failed/model_unavailable` within the bound, no host gives `expired/agents_unavailable`, a second test class gated by `DOMUSMIND_REAL_MODEL_ENDPOINT` asserts `kind == real`.
- Architecture: new modules clean under DMARCH rules; agents host references; every scan asserts a non-zero count of projects or files before checking the rule (lesson from #474, inside `.claude/worktrees` too).
- Real `Program.cs` run: start the core pipeline against PostgreSQL, post a request, run the host, read the answer; and one `dotnet run` of the AppHost with Docker, recorded in the evidence note.

## Risks and trade-offs

- Aspire 13 to 17 is four majors; hosting APIs may have changed. Mitigation: slice 1 does only the move, with its own build and test pass, before anything else is added.
- A single listening connection per core process is simple and enough for one process (ADR-0018 decision 6 only reopens for a second consumer). Mitigation: polling fallback.
- The work token is custom. Mitigation: HMAC with a dev key, 5 minute life, and every call re-reads the item, so the token alone grants nothing.
- Stub answers can hide integration faults real models expose. Mitigation: the optional real-model test and the recorded manual run.

## Migration plan

Nothing in production changes: no production deployment, host or secret is touched. New schemas `platform` and `models` appear in the core database on the next startup; they are created by migrations whose Down drops the tables (the history table keeps the schema alive). Rollback is to revert the pull request and drop the two schemas; the AppHost version change only affects development.
