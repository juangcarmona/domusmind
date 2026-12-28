# Evidence

<!-- pdac-scope: none reason="Implementation evidence for the issue-447 change; no product behaviour." -->

## Slice 1: Aspire 17, databases, credentials and Telegram guard

### Versions (read from NuGet on 2026-12-24)

| Package | Version | Note |
|---|---|---|
| `Aspire.Hosting.AppHost`, `.Dotnet`, `.PostgreSQL`, `.JavaScript`, `.Testing` | 17.0.2 | latest stable on NuGet |
| `CommunityToolkit.Aspire.Hosting.Ollama` | 13.4.0 | newest stable; only 17.0.x betas exist. It compiles and the model builds with it under Aspire 17. Its runtime behaviour under Aspire 17 was **not** verified (the manual run used `Inbox:Interpreter:Provider=None`, so no Ollama container started). It stays the default provider until the stub arrives (slice 4); if it fails at runtime it becomes opt-in as designed. |
| `YamlDotNet` | 18.1.2 | pinned directly in the AppHost and its test project to clear NU1903 |
| `DomusMind.Deployment` | stays on `Aspire.AppHost.Sdk` 13.6.1 | the release workflow runs `aspire publish` on it; moving the release tooling is outside this ticket. Gap: it must move to Aspire 17 with the release pipeline. |

`Aspire.AppHost.Sdk` 17 reports ASPIRE012 (obsolete SDK). `DomusMind.AppHost` therefore uses `Microsoft.NET.Sdk` with explicit package references, and the core is added with `AddDotnetProject("api", path)` (the generic `AddProject<T>` is obsolete). Aspire 17 keeps generated parameters in `~/.aspire/secrets/<userSecretsId>/Development.json`; existing values from the old user-secrets store were carried over.

### Decisions recorded

- Passwords cannot be templated in a `.sql` file loaded from `docker-entrypoint-initdb.d`, so `infra/dev-postgres/init.sh` passes `DOMUSMIND_CORE_PASSWORD` and `DOMUSMIND_AGENTS_PASSWORD` to `init.sql` as psql variables. Both files are bind-mounted; no password is in the repository.
- The data volume is renamed `domusmind-pgvector-17`. The previous volume belongs to the plain `postgres:17.6` server without roles; init scripts only run on an empty data directory.
- Aspire still issues `CREATE DATABASE` for each `AddDatabase` resource; it logs `database "domusmind" already exists` once and continues. Harmless.
- The role isolation test starts its own Testcontainers pgvector container with the real init script: roles are cluster-wide and the init script only runs on a fresh data directory, so the shared `DOMUSMIND_TEST_POSTGRES` server is not used for it. The AppHost model tests need no Docker.
- Guard: `TelegramBotApi.Enabled` is false in the Development environment unless `Telegram:AllowDevelopmentReceiver` is true; the token read path uses the same property, so no worker and no direct call can reach Telegram.

### Red results

- `TelegramDevelopmentGuardTests`: 2 of 4 failed for the right reason (one Telegram HTTP call made in Development); the production and explicit-switch controls passed.
- `DomusMind.AppHost.Tests`: 6 of 8 model tests failed on assertions (image `postgres`, one database, no role parameters, no mounts, no `Telegram__Enabled`); the role tests failed because `infra/dev-postgres` did not exist. Two model tests passed before Green by design (non-empty model, no tunnel or webhook resource).

### Green results

- `dotnet build DomusMind.slnx --configuration Release --no-incremental`: 0 errors; `MSBuild` warning summary 14 before the two fixes below (CS0618 in the test helper and NU1903 in the new test project), none of the remaining ones new: ASPIRE004 and the NU1902/NU1903 advisories on `DomusMind.Deployment` (Aspire 13.6.1) and the AppHost were all present at baseline. Baseline recorded in the ticket: 18.
- `dotnet test DomusMind.slnx`: Api 211, AppHost 13, Application 563, Analyzers 34, Architecture 35 (+1 pre-existing documented skip), Domain 257, Infrastructure 414 (+10 pre-existing skips that need external Yaker, Herd or restricted services). PostgreSQL-backed tests ran against the local pgvector container.
- Manual run of the AppHost with Docker (web, core, database, Keycloak; provider `None`): all resources started, `postgres` ran `10-init.sh` once, the core migrated 62 tables as `domusmind_core`, `domusmind_core` was refused on `agents` ("User does not have CONNECT privilege"), `vector` was installed and a distance query returned 1. The web app answered 200 on its port. The run was stopped and its containers removed.

### Open after slice 1

- Ollama runtime under Aspire 17 unverified (see table).
- `DomusMind.Deployment` still on Aspire 13.6.1.
- Persisted passwords stay in the AppHost secrets store; deleting that store without deleting the volume leaves roles with the old passwords (documented in `docs/devops.md`).

## Slice 2: Platform module (queue, leases, LISTEN/NOTIFY)

### Red results

`DomusMind.Platform.Tests` (24 tests, none skipped, `DOMUSMIND_TEST_POSTGRES` or a pgvector Testcontainer): with the module skeleton in place, all 22 tests of the first Red commit failed with `42P01: relation "platform.work_items" does not exist` (no migration) behind stubbed queue types. Two more tests (transaction rollback, migration Down) were added with Green.

### Decisions recorded

- Queue operations are single Npgsql statements on the context's connection and transaction (not EF `SqlQuery`): data-modifying CTEs must be top level in PostgreSQL, and a statement that runs inside the caller's open transaction is what lets a command enqueue and change its aggregate atomically (ADR-0018 decision 4). EF is used for the migration and for reads.
- Time comes from `TimeProvider`; the lease, reaper and poll intervals are `Platform:Queue:*` options. Long-poll waiting uses the real clock.
- The long poll reads a signal version before each claim attempt and waits on that version, so a notification between "no work" and "start waiting" is not lost. The listener pulses on connect and on every reconnect, and the 5 s polling fallback covers the time before the first connection.
- `FailAsync(retryable)` requeues while attempts remain and the deadline has not passed, else fails with the caller's code. This is how `model_unavailable` after `max_attempts` 2 will be produced in slice 5.
- Migration `Down` drops `work_items` and keeps the schema: the EF history table lives inside `platform` and must outlive `Down` so EF can delete its own history row. The design note "Down drops the schema" is corrected here.
- `Microsoft.EntityFrameworkCore.Relational` is pinned to 10.0.11 in the module project: `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.1 otherwise resolved Relational 10.0.4 next to EF Core 10.0.11 and produced MSB3277 in every consumer.

### Green results

- `DomusMind.Platform.Tests`: 24 of 24 pass on the shared pgvector server and on a fresh Testcontainer; three consecutive runs were stable (about 6 s).
- Architecture: `PlatformModuleTests` (scan finds more than 10 files and both modules; only `platform` mapped; no other module implementation, no Infrastructure, Domain or core Contracts; `PlatformModule` is the only public type outside migrations; migration has a `Down`; Program.cs migrates core, Languages, Platform in that order). DMARCH001 to 006 report nothing on the module.
- Release build of the solution: 0 errors, 9 distinct warnings (baseline 18), none from the new projects.

### Open after slice 2

- Nothing calls the queue from the core yet: `CreateAgentRequest` and the claim endpoints arrive in slice 3, so the reaper and listener run in the API host with an empty table.
- The queue is not yet the delivery path for domain events (ADR-0008, ADR-0018 decision 4, ADR-0027); only agent work is planned for it in this ticket.
- The transaction decorator of ADR-0025 does not exist yet; `EnqueueAsync` joins a transaction only when the caller opens one on the same `PlatformDbContext`. Cross-context atomicity with the core context needs a shared connection and is part of the decorator work.
- The reaper and listener run in every API process; with a second core process each would LISTEN and the reaper statements are idempotent but redundant (ADR-0018 decision 6 reopens this only for a second consumer).

## Slice 3: Agent API, household request use cases and agent principal

### Red results

`DomusMind.Api.Tests/Platform` (18 tests, none skipped, real PostgreSQL through `DOMUSMIND_TEST_POSTGRES` or a pgvector Testcontainer, real dispatcher chain, real queue, real OpenAPI wiring): with `DomusMind.Agents.Contracts` and the module references in place but no routes, all 18 failed. The failures were 404 for every route and an empty `/api/agent/*` OpenAPI group, which is the right reason (the routes do not exist), not a compile or fixture error.

### Decisions recorded

- Routes: `POST /api/agent-requests` and `GET /api/agent-requests/{id}` (session scheme, `RequireAuthorization`), and `POST /api/agent/token`, `POST /api/agent/work/claim?wait=`, `POST /api/agent/work/{id}/heartbeat|complete|fail`. OpenAPI tags: `Agent requests` and `Agent host`.
- Scheme `AgentHost` is registered but never a default. Policy `AgentHostClaim` accepts only a client token, `AgentHostWork` only a work token, so a client token cannot heartbeat and a work token cannot claim (403). A web session or a JWT bearer on `/api/agent/*` is 401 because the scheme rejects it. A tampered or expired token is 401.
- Tokens are `base64url(payload).base64url(HMAC-SHA256)`, 5 minute life from `TimeProvider`, claims `typ`, `sub`, `exp` and for work tokens `item` and `gen`. Configuration `Agents:ClientId`, `Agents:ClientSecret`, `Agents:WorkTokenKey` (at least 32 characters); with any value missing every token exchange is refused. Credentials are compared as SHA-256 digests in fixed time.
- Every call about an item re-reads it: the token must name the same item (else 403), the item must exist (404) and its stored `lease_generation` must equal the token's (else 409). The queue statements then filter on generation and status again, so a race between the check and the write also ends in 409.
- The host receives only the request text: `WorkItemDto.Input` is rebuilt from the payload and omits the member and household identifiers. `GET` returns 404 for an unknown id and for another member's request alike.
- A refusal inside a handler is a `CallResult` status, not an exception, so the chain logs the request as `success` and the endpoint maps the status to HTTP. Validation failures (empty text, text over 4000 characters, an unknown failure code, an `answeredBy.kind` other than `stub` or `real`) go through the chain's validators and return 400 before anything is written.
- `WorkQueueOptions` gained `RequestDeadline` (90 s) and `RequestMaxAttempts` (2) as the design states.
- The marker test captures every log entry at Trace level (state values and exception text included) and asserts the request text, the answer and the work token appear nowhere, while asserting the capture is live and that the use cases were logged by name.

### Open after slice 3

- The exchange of client credentials for a client token is a custom flow (ADR-0022 decision 3 names client credentials but not the wire form); the form here is the smallest one that fits the design. Rotating `Agents:ClientSecret` needs a restart.
- `GET /api/agent-requests/{id}` identifies the member by the signed-in user id stored in the payload, and the household check on `POST` uses `IUserFamilyAccessReader`. A member who loses household access can still read old requests they made; whether that should end is a product gap to settle with the grant model (ADR-0022 decision 3 lists grants and budgets, not built yet).
- The agent principal today is `AgentCaller` (client id, item, generation). Grants, allowed tools and budget are not derived yet because no tool exists in this change.
- Agent routes are not rate limited. Only a holder of the client secret reaches claim, and only a holder of a work token reaches the rest, but a limiter is not in place.
- The agent API, the token exchange and the reaper run in the core process; Program.cs maps them (`app.MapPlatformEndpoints()`) and the AppHost has not been given the `Agents__*` secrets yet (slice 6).
- Release build: 9 distinct warnings (baseline 18). Full `dotnet test DomusMind.slnx` with PostgreSQL: 0 failures; the 11 skips are the existing live tests (Telegram, YAKER, documents) and the removal-ledger test, unchanged by this slice.

## Slice 4: Model gateway in the core and development stub

### Red results

`DomusMind.Api.Tests/ModelGateway` (18 tests: 14 gateway, 4 stub; none skipped; real PostgreSQL through `DOMUSMIND_TEST_POSTGRES` or a pgvector Testcontainer; real Platform module, dispatcher chain and token flow; an in-process fake upstream as the primary `HttpMessageHandler`): with the module, contracts and stub skeletons in place and no behaviour, all 18 failed. The failures were 404 for `/v1/chat/completions` (and for the stub routes), an empty response body, and `UpstreamTimeout` equal to `default`: the right reasons. The host fixture first failed on the missing `models` schema; its truncate step was made tolerant so the tests reach the endpoint and fail on behaviour. Architecture: 3 of the 8 new `ModelGatewayModuleTests` failed (no DbContext, no migration), each scan asserts a non-zero file count.

### Decisions recorded

- Authentication is the existing `AgentHost` scheme and `AgentHostWork` policy. The Model gateway module cannot reference the Platform implementation, so a new `DomusMind.Modules.Platform.Contracts` assembly (no references) carries the policy name, claim names, `WorkTokenSubject` and `IWorkLeases`. `IWorkLeases` is implemented in the Platform module and answers true only when the item is `claimed` and its stored generation equals the token's (a finished or stale claim is 409 and reaches no model).
- Route `POST /v1/chat/completions`, non-streaming only (`stream: true`, a missing `model` or empty `messages` are 400 through the chain's validator). The body is passed to the endpoint unchanged and the endpoint's answer is returned unchanged. The call to the endpoint carries the endpoint's own key and never the work token (tested).
- Selection: the first configured endpoint that is allowed and lists the model. Allowed means `Kind == Local`, a non-empty name and an absolute `BaseUrl`, and, for `IsStub`, the Development environment. No match is 503 `no_allowed_endpoint`; nothing else is tried (tested with a hosted endpoint first and a hosted endpoint alone).
- Upstream call: one named `HttpClient` (`Timeout` infinite, no resilience handler, so no retry), bounded by a linked `CancellationTokenSource` with `Models:UpstreamTimeout` (default 20 s). A refused connection, a non-success status or an unparseable body is 502 `model_unavailable`; the bound being hit is 504 `model_unavailable`; a client disconnect is not turned into either.
- Successful answers carry `X-DomusMind-Endpoint` and `X-DomusMind-Answered-By` (`stub` or `real`, from `IsStub`); the names are constants in `DomusMind.Agents.Contracts` for the host to read in slice 5.
- `models.model_calls`: id, item id, endpoint name and kind (null for `no_allowed_endpoint`), model id, status (`ok`, `model_unavailable`, `no_allowed_endpoint`, check constraint), upstream HTTP status, duration, prompt and completion token counts, time. No prompt, no answer, no token (a test compares the exact column set and searches the row and every captured log for a unique prompt marker, answer marker and the work token). No foreign key to `platform.work_items`: modules share no schema.
- The schema test of `ModuleObligationTests` derived the schema from the module name; `ModelGateway` maps to `models` (ADR-0028) through one explicit entry, not by loosening the rule.
- Stub `DomusMind.Dev.ModelStub`: `POST /v1/chat/completions` and `GET /health`; key from `Stub:ApiKey` (a missing key refuses everything); answer `STUB: this is a development stub, not a model. It received a message of N characters.`, model `dev-stub-1`, usage derived from lengths; it never repeats request text. It references no project, so it knows no household or core type (architecture test).

### Green results

- `ModelGatewayTests` and `ModelStubTests`: 18 of 18 pass. The stub-behind-gateway test runs the real stub app in memory as the gateway's upstream: it answers `stub`, a wrong key becomes `model_unavailable`.
- Release build of the solution: 0 errors, 9 distinct warnings (baseline 18), none from the new projects.

### Open after slice 4

- A hosted endpoint cannot be selected: the manager-selection record does not exist (ADR-0028 decision 3 and 5, gap carried from the proposal). Routing by document content and marking of stored content (decisions 3 and 4) are not implemented; no document tool exists yet.
- "Endpoints accept calls only from the core" (decision 5) is a deployment and network property: in the AppHost the stub is reachable only by the core (slice 6), nothing enforces it for other deployments.
- The gateway does not stream, does not cap the size of an upstream answer and does not meter tokens against a budget; the call record keeps counts only.
- A failure to write the call record fails the call (500): the record is an audit trail, so no answer is returned without one.
- The 20 s bound is per attempt; two attempts (`max_attempts` 2) can wait up to 40 s on the endpoint inside the 90 s request deadline.

## Slice 5: Agents host and the end-to-end round trip

### Versions (re-read from NuGet on 2026-12-24 and from learn.microsoft.com)

| Package | Version | Note |
|---|---|---|
| `Microsoft.Agents.AI` | 1.29.0 | latest stable; `ChatClientAgent` takes an `IChatClient`, which is the form learn.microsoft.com documents for the OpenAI Chat Completion client (`AsAIAgent` is the shortcut over the same type) |
| `Microsoft.Extensions.AI`, `.OpenAI` | 11.1.0 | latest stable; `AsIChatClient()` on the OpenAI `ChatClient`, `UseOpenTelemetry` with `EnableSensitiveData = false` |
| `OpenAI` | 2.15.0 | transitive of `Microsoft.Extensions.AI.OpenAI` |
| OpenTelemetry (`Extensions.Hosting`, `Exporter.OpenTelemetryProtocol`, `Instrumentation.AspNetCore`, `.Http`, `.Runtime`) | 1.22.0 | in `DomusMind.ServiceDefaults` only; the core stays on 1.20.0 until its own upgrade |
| `Aspire.Hosting.AppHost` | 17.0.2 | unchanged since slice 1 |

The Microsoft Learn page for the OpenAI provider recommends the Responses client and keeps Chat Completion for broad compatibility. The core's gateway speaks Chat Completions only (the wire format every local server shares), so the host uses the Chat Completion client; moving to Responses is a later decision tied to hosted tools, which this change does not have.

### Red results

`DomusMind.Agents.Host.Tests` (7 tests; the real core composed as in the Api tests on PostgreSQL, the real stub, the real host with an in-memory network): with the host skeleton compiling and its worker claiming nothing, 5 of 6 unconditional tests failed with a timeout and the request still `queued` (right reason: nobody claims). `With_no_host_the_request_expires_as_agents_unavailable` passed as the control. The real-model test is skipped without `DOMUSMIND_REAL_MODEL_ENDPOINT`. Architecture: `AgentsHostTests` failed once (no `GetConnectionString("agents")` in the host yet); each scan asserts a non-zero project and file count.

### Decisions recorded

- Host wiring: `AgentsHostApp.Create` returns a `WebApplication` (health endpoints from `ServiceDefaults`, one `BackgroundService`). The core address is `Core:BaseUrl`; client credentials `Core:ClientId` and `Core:ClientSecret`; database `ConnectionStrings:agents`; options `Agents:Model`, `Agents:ClaimWait`, `Agents:HeartbeatInterval`, `Agents:RetryDelay`.
- The `IChatClient` is an `OpenAIClient` whose endpoint is the core's `/v1`, whose key is the work token and whose transport is the host's `core` `HttpClient`, with no retries. A pipeline policy reads `X-DomusMind-Endpoint` and `X-DomusMind-Answered-By` from the response and the host passes them to `complete` as `answeredBy`.
- Failure mapping: 502/504 and transport errors become `model_unavailable` (retryable, so the core's `max_attempts` 2 produces the second try); 503 becomes `no_allowed_endpoint` (not retryable); 401, 403, 404 and 409 mean the lease is gone and nothing is reported.
- The heartbeat is a task started per claim. A refused heartbeat cancels the run through a linked token, the run row ends as `lease_lost`, and neither `complete` nor `fail` is called. The test steals the lease by bumping `lease_generation` while the model call is held, and observes the cancellation in the endpoint handler.
- `runs` columns: `item_id`, `generation` (primary key), `agent`, `status` (check constraint), `started_at`, `finished_at`, `model`, `prompt_tokens`, `completion_tokens`. The marker test dumps every row of every table in the agents database and every captured log and span and finds neither the request text nor the answer.
- The skill file `skills/owl/v1.md` is copied to the output and read per run; an agent name that is not a plain folder name, or has no file, is refused.
- `DomusMind.ServiceDefaults` registers OpenTelemetry logs, traces and metrics, enables the OTLP exporter only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set, and adds no body or sensitive data.

### Green results

- `DomusMind.Agents.Host.Tests`: 6 pass, 1 deliberate skip (real model, needs an endpoint); the suite takes about 6 s.
- Release build of the solution with `--no-incremental`: 0 errors, 9 distinct warnings (baseline 18), none from the new projects.

### Open after slice 5

- The real-model test has not been run (no endpoint available here); it asserts `kind == real` and is the only skip this slice adds.
- The host does not cache the client token (one exchange per claim); the token lives five minutes, so this is correct but chatty.
- A `LeaseGone` caused by a host shutdown is recorded as `cancelled`; the core's reaper requeues the item after the lease expires (at most 30 s).
- The run record has no attempt number beyond the lease generation; the core owns attempts.
- The agents host has no Dockerfile or deployment entry; slice 6 adds only the AppHost wiring.

## Slice 6: AppHost wiring, real run and documentation

### Red results

`ProgramWiringTests` (7 tests in `DomusMind.AppHost.Tests`): with no `agents-host`, `model-stub` or health checks in the model, all 6 first tests failed on missing resources and annotations (`Sequence contains no matching element`, empty `HealthCheckAnnotation`), the right reason. After the first real run a seventh test (work token key length) failed with `Expected value!.Length to be >= 32, but found 24`.

### Green results

- `DomusMind.AppHost` adds `model-stub`, `agents-host` and parameters `agents-client-secret`, `agents-work-token-key` (48 characters) and `model-stub-api-key`; a health check on every program; the core selects the stub through `Models__Endpoints__0__*` with `IsStub=true`; the host gets `ConnectionStrings__agents` (role `domusmind_agents`), the core address and its client credentials only; optional second endpoint `dev-ollama` when `AppHost:AgentsOllamaModel` is set.
- The core gained `GET /health` (anonymous, no data), needed for its health check.

### Real run (AppHost started from the built DLL with Docker, `AppHost:PersistData=false`, provider `OpenAiCompatible` so no Ollama container; Keycloak, pgvector, the core, stub, host and Vite all up)

The first real run found two defects that no in-memory test had shown, because the real `Program.cs` pipeline differs from the test hosts:

1. The host's `POST /api/agent/token` got **403**: the BFF request boundary demands an origin and an anti-forgery token on every non-GET `/api` call, and a service client sends neither. Fixed in `BffRequestBoundary` (the `/api/agent` segment is exempt, because the `AgentHost` scheme never accepts a cookie); Red test `OnlyTheAgentHostRoutesSkipTheBrowserTokenBecauseTheyCarryNoCookie`, including `/api/agent-requests` and `/api/agentx/token` still protected.
2. The host then got **401**: the generated work token key had 24 characters and the core requires 32, so it treated the agent API as unconfigured. Fixed by generating 48 characters; test `The_work_token_key_is_long_enough_for_the_core_to_accept_it`. An already persisted parameter keeps its old length: the local `agents-work-token-key` entry was removed from the AppHost secrets store once.

After the fixes (login through Keycloak as the development member, household created, request posted to the core):

- `POST /api/agent-requests` returned 202 `queued`; the next poll showed `completed`, answer `STUB: this is a development stub, not a model. It received a message of 41 characters.`, `answeredBy {"endpoint":"dev-stub","kind":"stub"}`.
- The `model-stub` process was then stopped. A new request was claimed within 2 seconds and the poll showed `claimed` until it ended `failed` with `outcomeCode: model_unavailable`, 41 seconds after the request (two attempts, inside the 90 second deadline). The member sees the failure; nothing else answered.
- Telegram: every program carried `Telegram__Enabled=false`; no Telegram variable, tunnel or token existed in the start.

The AppHost was stopped with SIGINT after the run; its containers were removed.

### Automated start test: tried and removed

A `DistributedApplicationTestingBuilder` test that starts everything and waits for `Healthy` never completed in 4 to 8 minutes in three attempts (with and without the dashboard, with node and compiler server reuse disabled): the AppHost's nested `dotnet build` of the project resources stalled after six projects. The manual run above did not hit it. The test was removed rather than left skipped; the model tests assert the same wiring and the health check annotations. Recorded in section 11.

### Validation

- `dotnet build DomusMind.slnx --configuration Release --no-incremental`: 0 errors, 9 distinct warnings (ASPIRE004, NU1902, NU1903; baseline 18), none new.
- `dotnet test DomusMind.slnx` with `DOMUSMIND_TEST_POSTGRES`: Agents.Host 6 (+1 skip, the real-model test gated on `DOMUSMIND_REAL_MODEL_ENDPOINT`), Api 251, AppHost 20, Application 563, Analyzers 34, Architecture 57 (+1 pre-existing skip), Domain 257, Infrastructure 414 (+10 pre-existing skips needing external services), Platform 24. The first full run showed 48 Infrastructure failures, all `53300: too many clients already` on the shared PostgreSQL container while other sessions ran tests against it; the project alone, rerun, passed 414 of 414.
- `scripts/check-broken-architecture-fixture.sh` and `scripts/check-module-baseline-only-shrinks.sh` pass.
- ProductShape `validate` (0 errors), `citations verify --provider openspec` (0 stale), `citations verify docs/architecture` (0 stale), `arcshape validate --links --citations`: no errors; the warnings are existing draft-confidence and unconsumed-rule notices.
- No web project file changed; web checks not run.

## Final validation and completeness (re-run on claude/epic-442-dev-start)

### Command results

- `dotnet build DomusMind.slnx --configuration Release --no-incremental -m:1 --disable-build-servers -nodeReuse:false`: Build succeeded, 0 errors, 9 warnings (ASPIRE004 x2, NU1902 x4, NU1903 x12 across the restore/build passes; baseline 18). No new warning code.
- `dotnet test DomusMind.slnx --no-build` with `DOMUSMIND_TEST_POSTGRES` set to the local pgvector container: exit 0. Agents.Host 6 passed, 1 skipped (real model, gated on `DOMUSMIND_REAL_MODEL_ENDPOINT`); Api 251; AppHost 20; Application 563; ArchitectureAnalyzers 34; Architecture 57 passed, 1 skipped (pre-existing); Domain 257; Infrastructure 414 passed, 10 skipped (pre-existing, gated on a Linux private volume, the restricted pilot or external services); Platform 24. Zero failures.
- `npx -y @prodshape/cli@0.22.0 validate`: 0 errors, 4 warnings (PRODUCT111 draft confidence, pre-existing).
- `npx -y @prodshape/cli@0.22.0 citations verify --provider openspec`: 950 current, 0 stale, 0 tampered, 0 unresolved.
- `npx -y @prodshape/cli@0.22.0 citations verify docs/architecture`: 182 current, 0 stale, 0 unresolved.
- `npx --no-install arcshape validate --links --citations`: exit 0; warnings only (PRODUCT105, PRODUCT111, pre-existing).
- `scripts/check-broken-architecture-fixture.sh` and `scripts/check-module-baseline-only-shrinks.sh`: exit 0.
- Web checks: not run, no web project file changed in this PR.

### Completeness checklist (issue #447 acceptance)

- [covered by a manual run] One command starts every program. `src/backend/DomusMind.AppHost/AppHost.cs` (resources, databases, secret parameters). The default command (no provider override) was run once after round 1 and recorded under Stage fix round 1. The automated start test was tried and removed (slice 6); there is no automated start test. Gap.
- [partial] Aspire dashboard shows health, logs and traces. Health checks: `AppHost.cs:43`, `:51`, `:61`, `:97`, `:129`; OpenTelemetry defaults: `src/backend/DomusMind.ServiceDefaults/ServiceDefaults.cs`. The dashboard itself was not separately recorded in this pass. Gap to verify.
- [covered] Own development credentials, no production secret: `AppHost.cs:10-17` (generated secret parameters per program, `Generated(48)` for the work token key).
- [partial] Real model versus stub answer test: the core derives `answeredBy` from `models.model_calls`, tested for stub, real and none in `ModelGatewayTests` (a host that claims `real` after a stub answer is ignored); stub path end to end in `DomusMind.Agents.Host.Tests` (`answeredBy.kind == stub`). The real-model test is skipped without `DOMUSMIND_REAL_MODEL_ENDPOINT` and has not been run. Gap.
- [covered] Gateway down gives bounded visible outcome: `RoundTripTests.When_the_gateway_is_down_the_request_fails_as_model_unavailable_inside_its_deadline` (`tests/backend/DomusMind.Agents.Host.Tests/RoundTripTests.cs`) and the real-run paragraph of slice 6 (41 seconds, two attempts, `model_unavailable`); the status constant is `ModelCall.cs` `ModelCallStatuses.ModelUnavailable`.
- [covered] No Telegram receiver against production: `AppHost.cs:53`, `:73`, `:99` set `Telegram__Enabled=false`; development guard `src/backend/DomusMind.Infrastructure/Integrations/Telegram/TelegramBotApi.cs:14-16` with `TelegramDevelopmentGuardTests`.

### Operator steps and open gaps

- Run the real-model test with a real endpoint before treating the round trip with a real model as proven.
- Re-run the Aspire dashboard check and record its screenshot or status in this file.
- A one-command automated start test remains open (the Testcontainers/Aspire start test hung in CI-like runs); the manual run is the only start evidence.
- Task 6.5 is done only for the commands above; the two partial items keep the PR not done.

## Stage fix round 1

Rebased onto the current `claude/epic-442-first-module` (53e58554): `git diff claude/epic-442-first-module...claude/epic-442-dev-start` is now 123 files (the 17 #447 commits only), not 196.

- **Answer provenance is the core's, not the host's (ADR-0022 decision 3, ADR-0028 decision 5).** `CompleteWorkRequest` carries only the answer. `CompleteWork` asks `IModelAnswers` (new assembly `DomusMind.Modules.ModelGateway.Contracts`, no cross-schema read) for the last successful `models.model_calls` row of the item and lease generation. `model_calls` gained `generation` and `is_stub` (migration `RecordGenerationAndStubOnModelCalls`, existing rows default to generation 0 and not stub). With no successful call recorded `answeredBy` is null. A body that still contains `answeredBy` is ignored. Tests: `The_origin_shown_to_the_member_is_the_core_record_even_when_the_host_claims_real_after_a_stub_answer`, `A_real_endpoint_is_shown_as_real_and_a_claim_without_a_successful_model_call_shows_no_origin`. `Platform` registers a null implementation when the gateway module is not composed.
- **Agents host cannot be stopped by one bad claim.** The claim loop catches every exception except cancellation and retries. The run row always gets `finished_at` and a status (`finally`). A completion the core refuses ends the item as `agents_unavailable` (best effort) and the run as `failed`. An answer longer than `AgentLimits.MaxAnswerLength` (20,000) is cut on purpose and ends with `...`. Tests in `RoundTripTests`: long answer, refused completion (400), 503 from a proxy.
- **503 is mapped by the code in the gateway's body**, not the status: only `no_allowed_endpoint` is final; any other 502/503/504 is `model_unavailable` and retried. Test `A_503_that_is_not_the_gateway_is_model_unavailable_and_retried`, `A_model_the_core_does_not_allow_fails_as_no_allowed_endpoint_and_is_not_retried`.
- **Default start run once, then Ollama made opt-in.** The default command with no override started pgvector 1.0.0-pg17, Keycloak, pgAdmin, the core, the stub, the host and Vite; `/health` of the core, stub, host and web app answered 200. With the previous default the AppHost tried to pull the Ollama image (about 10 minutes without finishing); the docker disk had 8 GB free, so that run was stopped (SIGINT, its containers removed) and Ollama became opt-in: `AppHost:StartOllama=true`. Its runtime under Aspire 17 stays unverified (section 11).
- **Idempotency.** `POST /api/agent-requests` accepts an optional `Idempotency-Key` header (at most 100 characters), scoped to the member; without it every call is a new request. Tests in `AgentRequestEndpointTests`.
- **Architecture test** `Every_route_under_api_agent_requires_an_AgentHost_policy_except_the_token_exchange` (scans every route under `/api/agent/`, at least 5 found).
- **pgvector pinned** to `1.0.0-pg17` in `AppHost.cs`, `AppHostModelTests` and `DevPostgresRoleTests`.
- **Token subject.** `AgentTokens.Validate` refuses a token whose `sub` differs from the configured client id (`AgentTokensTests`), so a client-id change invalidates old tokens at once.
- **Docs.** Section 11 says the core requires 32 characters and the AppHost generates 48; runtime view step 5, building block view and devops updated.
- The `DevPostgresRoleTests` need the bind-mounted `infra/dev-postgres` files readable by the container user (`chmod o+rx` on this machine); not a code change.
- Validation after round 1: `dotnet build DomusMind.slnx --configuration Release`: 0 errors, 9 warnings (same as before, none new). `dotnet test DomusMind.slnx` with `DOMUSMIND_TEST_POSTGRES` set: all projects pass (Agents.Host 10 passed 1 skipped, Api 255, AppHost 20, Application 563, Analyzers 34, Architecture 58 passed 1 skipped, Domain 257, Infrastructure 414 passed 10 skipped, Platform 25). ProductShape `validate` 0 errors; `citations verify --provider openspec` and `docs/architecture` 0 stale; `arcshape validate --links --citations` clean apart from the existing PRODUCT111 warnings. Web checks not run: no web project file changed.

## Stage fix round 2

- **Every run row is finished.** `AgentRunner.RunAsync` now maps any non-cancellation exception (missing skill file, invalid agent name, input without text, any framework failure) to `Failed(agents_unavailable, retryable: false)`, so the report and the `finally` that sets `finished_at` always run. New option `Agents:SkillsRoot` (empty means the `skills` folder next to the host) lets a test run an agent with no skill file. Test `An_agent_without_a_skill_file_ends_the_run_row_and_the_item_with_a_visible_code`.
- **Report timeouts.** `AgentsWorker` now skips `TryFailAsync` only when the host itself is stopping (`stoppingToken`), so a report that times out inside the host fails the item with `agents_unavailable` instead of waiting for the lease.
- **Architecture test** statement scan for `/api/agent/*` routes now stops at the next `.Map` as well, so a later route's policy cannot satisfy an earlier route.
- **Docs.** `devops.md` says what a member sees when Ollama is not started (Inbox interpretation fails visibly; there is no `None` provider yet; gap) and that a repeated `Idempotency-Key` with different text returns the first request.
- Validation: `dotnet build DomusMind.slnx --configuration Release`: 0 errors, 9 warnings (unchanged). Agents.Host 11 passed 1 skipped, Architecture 58 passed 1 skipped; the other projects passed before the last change set (Api 255, AppHost 20, Application 563, Analyzers 34, Domain 257, Infrastructure 414 passed 10 skipped, Platform 25) and none of them reference the changed files.

## Stage fix round 3

- **A model-call timeout is a visible failure, not a lost lease.** `AgentsWorker` maps an `OperationCanceledException` to `LeaseGone` only when the run's own token was cancelled (lease lost or host stopping). A timeout inside the model call cancels neither token, so it now ends the run as `Failed(model_unavailable, retryable: true)` and is reported to the core. The item is no longer left to wait for its lease to expire.
- Validation: `dotnet build DomusMind.slnx --configuration Release -m:1 --disable-build-servers -nodeReuse:false`: 0 errors, 9 warnings (unchanged, all in `DomusMind.Deployment` and existing).
