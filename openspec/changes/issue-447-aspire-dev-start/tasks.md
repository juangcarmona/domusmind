# Tasks

<!-- pdac-scope: none reason="Procedural implementation checklist for ADR-0017, 0018, 0022 and 0028; no product behaviour." -->

Every command uses `-m:1 --disable-build-servers -nodeReuse:false` and `DOMUSMIND_TEST_POSTGRES='Host=127.0.0.1;Port=55447;Database=postgres;Username=postgres'`. Each slice is Red then Green, leaves build and tests passing, adds no build warning (baseline 18) and keeps new tests unskipped. Before each Red step check that every architecture scan finds a non-zero number of files and that the baseline files the scripts use exist on the parent branch.

## 1. Aspire 17, databases, credentials and Telegram guard (Red: AppHost model tests, PostgreSQL role tests, Telegram worker test)

- [x] 1.1 Red: `DomusMind.AppHost.Tests` builds the AppHost model with `DistributedApplicationTestingBuilder` and asserts: pgvector image, databases `domusmind` and `agents`, secret parameters for every credential, no Telegram variable other than `Telegram__Enabled=false`, no tunnel or webhook. PostgreSQL test: role isolation and the `vector` extension.
- [x] 1.2 Red: Infrastructure test that the Telegram workers make no Telegram call in Development without `Telegram:AllowDevelopmentReceiver`.
- [x] 1.3 Green: move `DomusMind.AppHost` to Aspire SDK and hosting packages 17.0.2 (Ollama integration kept or made opt-in, recorded); keep `DomusMind.Deployment` building and record its Aspire version; add `infra/dev-postgres/init.sql`; wire parameters, roles and connection strings; add the Telegram guard.
- [x] 1.4 Run the existing AppHost manually once with Docker (web, core, database) and record the warning count change.

## 2. Platform module: queue, leases, notify (Red: PostgreSQL tests)

- [x] 2.1 Red: `DomusMind.Platform.Tests` for concurrent claim, generation checks, heartbeat, expiry requeue, attempt limit, deadline `expired`, idempotent complete and fail, and `NOTIFY` wake of a waiter, empty poll timeout, listener reconnect.
- [x] 2.2 Green: `DomusMind.Modules.Platform` (assembly, `PlatformDbContext`, schema `platform`, migration with Down, `work_items`, claim and lease services, reaper, listener) with DMARCH rules clean.
- [x] 2.3 Architecture test: the module passes the analyzer rules and `platform` is mapped only by its context; register it in `Program.cs` (migrate order: core, Languages, Platform).

## 3. Agent API, request use cases and principal (Red: endpoint, auth and OpenAPI tests)

- [x] 3.1 Red: tests for `POST /api/agent-requests` (member only, 202), `GET /api/agent-requests/{id}` (owner only, 404 for others), `/api/agent/*` auth failures (no credentials 401, web session 403 or 404, stale generation 409), long poll returns an item, OpenAPI lists the agent group apart from the web routes.
- [x] 3.2 Green: `DomusMind.Agents.Contracts`; use-case files `CreateAgentRequest`, `GetAgentRequest`, claim, heartbeat, complete, fail; `AgentHost` authentication scheme, client credentials exchange, HMAC work token; handlers dispatched through the chain.
- [x] 3.3 Marker test: request text appears in no captured log.

## 4. Model gateway and development stub (Red: gateway tests)

- [x] 4.1 Red: `/v1/chat/completions` accepts only a work token; selects a configured endpoint; refuses with `no_allowed_endpoint`; maps upstream refusal and timeout to `model_unavailable` within the bound; records endpoint name and kind in `models.model_calls`; stores no content; marker test; the stub refuses a wrong key.
- [x] 4.2 Green: `DomusMind.Modules.ModelGateway` (schema `models`, DbContext, migration with Down, endpoint, selection, call record) and `DomusMind.Dev.ModelStub`.
- [x] 4.3 Record in evidence that a hosted endpoint cannot be selected yet (ADR-0028 gap list).

## 5. Agents host and the round trip (Red: end-to-end tests)

- [x] 5.1 Re-check `Microsoft.Agents.AI`, `Microsoft.Extensions.AI` and `Aspire` versions on NuGet and learn.microsoft.com; write them in the evidence note.
- [x] 5.2 Red: `DomusMind.Agents.Host.Tests` end to end with the core factory, the real host worker and the stub: `completed` with `answeredBy.kind == stub`; gateway down gives `failed/model_unavailable` before the deadline; no host gives `expired/agents_unavailable`; lease loss cancels the run; marker test across the agents database and telemetry; real-model test gated on `DOMUSMIND_REAL_MODEL_ENDPOINT`; architecture test that the host references only `DomusMind.Agents.Contracts` and `DomusMind.ServiceDefaults`.
- [x] 5.3 Green: `DomusMind.ServiceDefaults`, `DomusMind.Agents.Host` (worker, runner on `ChatClientAgent`, heartbeat, `AgentsDbContext` and `runs` migration, first skill file `skills/owl/v1.md`).

## 6. AppHost wiring, dashboard, documentation and validation

- [x] 6.1 Red: AppHost model test extended: resources `api`, `agents-host`, `model-stub`, `web-app`, `postgres` present, health checks on each program, the host has a reference to the core and the agents database only, the stub is not referenced by the host; the Docker-gated start test was tried and removed (see evidence, slice 6).
- [x] 6.2 Green: add `agents-host`, `model-stub` and their environment to `DomusMind.AppHost`; Aspire model selection for the core's `Models:Endpoints`; optional Ollama endpoint.
- [x] 6.3 Real run: start with the AppHost, post a request through the core, read the answer, stop the stub and read the bounded failure; run the real `Program.cs` pipeline test; record both in `evidence.md`.
- [x] 6.4 Documentation: section 05 (new modules and the agents host as built), section 06 (the request flow and failure flows), section 07 and `docs/devops.md` (one-command start, credentials, Telegram guard), section 11 (all gaps from the proposal), architecture-enforcement page; check every claim against the code.
- [x] 6.5 Validation: `dotnet build DomusMind.slnx --configuration Release` with warnings at or below 18; `dotnet test DomusMind.slnx` with the PostgreSQL tests run and zero new skips; `scripts/check-broken-architecture-fixture.sh`, `scripts/check-module-baseline-only-shrinks.sh`; ProductShape `validate`, `citations verify --provider openspec`, `citations verify docs/architecture`; `npx --no-install arcshape validate --links --citations`; web `npm run build`, lint and tests only if the web project changed.
