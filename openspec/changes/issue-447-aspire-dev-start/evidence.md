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
