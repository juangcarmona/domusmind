---
title: Crosscutting Concepts
arc42-section: "08"
description: The shared mechanisms every DomusMind bounded context follows, covering the domain model, mediator, slices, mapping, persistence, events, identifiers, security, errors, validation, time, localization and configuration.
---

# Crosscutting Concepts

The [accepted Telegram safety and delivery architecture](telegram-safety-and-delivery.md) adds a separate boundary that checks everyone in the conversation and bounded durable delivery policy. It describes the target for #394, not mechanisms already implemented by the general concepts below.

Each concept below applies to all six bounded contexts (Family, Responsibilities, Calendar, Tasks, Lists, Meal Planning) in the backend projects described in the [Building Block View](../05-building-block-view/README.md). Where the code does not yet fully realize a concept, the gap is stated here and tracked in [Risks and Technical Debt](../11-risks-and-technical-debt/README.md).

## Domain Model Conventions

### Scope

`DomusMind.Domain`, all contexts. Authentication users, refresh tokens, family access grants, the supported-language catalog and system initialization are infrastructure records, not aggregates.

### Mechanism

- Aggregate roots derive from `AggregateRoot<TId>`, which derives from `Entity<TId>` (identity equality). Value objects derive from `ValueObject` or are records. All of them live in [`Domain/Abstractions`](../../../src/backend/DomusMind.Domain/Abstractions).
- State changes go through methods on the root. The root checks invariants and records domain events with `RaiseDomainEvent`. Value-object factories such as `FamilyName.Create` reject invalid values.
- **One command modifies one aggregate.** A command handler loads or creates one aggregate, calls it, and commits. Work that spans aggregates is separate commands. A handler may also write infrastructure records in the same commit, for example `CreateFamily` granting the creator family access. `RequestShoppingList` is a known exception: it creates a `SharedList` (Lists) and updates the `MealPlan` in the same command.
- Aggregates in other contexts refer to people and households by identifier only and never by object reference, so the Family context remains the only owner of household structure.
<!-- pdac:cite id="BR-FAMILY-OWNS-HOUSEHOLD-STRUCTURE" digest="sha256:063379cd34cc983d03c1d12919164e3908c4584dffa4afc08907b0f5449dbac5" -->
- The domain project references no other project and no framework package.

### Evidence

[`DomusMind.Domain.csproj`](../../../src/backend/DomusMind.Domain/DomusMind.Domain.csproj) has no references. The per-context aggregate folders are under [`src/backend/DomusMind.Domain`](../../../src/backend/DomusMind.Domain). Invariant tests are in [`tests/backend/DomusMind.Domain.Tests`](../../../tests/backend/DomusMind.Domain.Tests).

## Internal Application Mediator

### Scope

Every API request that reaches application behavior. The decision is recorded in [ADR-0001](../09-architecture-decisions/ADR-0001-use-an-internal-application-mediator.md).

### Mechanism

Controllers call `ICommandDispatcher` or `IQueryDispatcher` with an `ICommand<TResponse>` or `IQuery<TResponse>`. The dispatchers in [`Infrastructure/Messaging`](../../../src/backend/DomusMind.Infrastructure/Messaging) build a typed chain per request type (cached) and call it without reflection on the handler, so handler exceptions reach the caller unwrapped. Every handler is registered by hand in [`Application/DependencyInjection`](../../../src/backend/DomusMind.Application/DependencyInjection), with no assembly scanning. A missing registration surfaces as a `HandlerResolutionException`, logged as `failed`, which the global exception handler returns as HTTP 500 with code `handler_resolution_failed`. Handlers never call other handlers.

Current chain, per [ADR-0025](../09-architecture-decisions/ADR-0025-run-commands-and-queries-through-a-fixed-decorator-chain.md): logging wraps validation wraps the handler, built explicitly by the dispatchers without any package. The logging decorator writes one completion entry per request with the request type name, the outcome (`success`, `validation_failed` or `failed`), the elapsed milliseconds and the correlation id (the current trace id), through a `[LoggerMessage]` method (event ID 2501). It never records request or response content or exception messages; a failure logs the exception type name only. The validation decorator runs every registered `IValidator<T>`, collects all error codes and throws `RequestValidationException` without calling the handler. Authorization stays in the handler. The transaction step is deferred until the `platform` schema exists.

### Evidence

[`Application/Abstractions/Messaging`](../../../src/backend/DomusMind.Application/Abstractions/Messaging), [`CommandDispatcher.cs`](../../../src/backend/DomusMind.Infrastructure/Messaging/CommandDispatcher.cs), [`Program.cs`](../../../src/backend/DomusMind.Api/Program.cs).

## Vertical Slices and Thin Controllers

### Scope

All capabilities in `DomusMind.Application/Features/<Context>/<Capability>` and all controllers in `DomusMind.Api/Controllers`. The slice layout is described in the [Building Block View](../05-building-block-view/README.md). The controller style is recorded in [ADR-0005](../09-architecture-decisions/ADR-0005-expose-a-rest-api-through-aspnet-core-controllers.md).

### Mechanism

- A slice is named after the capability in domain language (`ScheduleEvent`, `AssignPrimaryOwner`), not after a storage operation such as `CreateEventRecord`. A slice holds its command or query and its handler. There is no shared service layer between slices and no generic repository. The few repositories that exist (`AuthUserRepository`, `SystemInitializationRepository`) are specific to authentication and setup infrastructure.
- Commands and queries are immutable `sealed record`s that carry only the inputs the capability needs, plus the requesting user's id from `ICurrentUser`.
- Handlers never call other handlers directly. The only handler that dispatches is the orchestration command `SyncMemberExternalCalendarConnections`, which fans out one aggregate-scoped `SyncExternalCalendarConnection` command per connection through `ICommandDispatcher`.
- Controllers are transport adapters. They bind the request model, build the command or query, dispatch it, and translate the result or the context exception into an HTTP response. They contain no domain or persistence logic.
- No slice imports another context's application code. Every `Features` namespace import stays inside its own context. However, all contexts share one `DbContext`, so handlers read other contexts' aggregates directly, for example Calendar and Lists handlers checking `Family` members. Cross-context writes go through domain events (see [Domain Events and the Event Log](#domain-events-and-the-event-log)); the shopping-list derivation is the first registered reaction.

Accepted target: [ADR-0026](../09-architecture-decisions/ADR-0026-write-each-use-case-as-one-file-with-its-endpoint.md) replaces controllers, module by module, with one file per use case holding its Minimal API endpoint, command or query, validator and handler, inside the module's own assembly.

### Evidence

[`Application/Features`](../../../src/backend/DomusMind.Application/Features), [`GetFamily.cs`](../../../src/backend/DomusMind.Modules.Family/GetFamily.cs), [`SyncMemberExternalCalendarConnections.cs`](../../../src/backend/DomusMind.Modules.Calendar/SyncMemberExternalCalendarConnections.cs).

## Testing Strategy

### Scope

All backend projects, with one test project for each under [`tests/backend`](../../../tests/backend). Every test project runs in `backend build` (see [DevOps](../../devops.md#ci-workflows)).

### Mechanism

- **Domain tests** (`DomusMind.Domain.Tests`, organised by context) exercise aggregates directly. They assert state changes, rejected invariants and the domain events raised.
- **Application tests** (`DomusMind.Application.Tests`) run each handler against `DomusMindDbContext` on the EF Core in-memory provider (not PostgreSQL), testing state change, authorization denial, error codes and event-log writes. Separate folders cover the dispatchers and the event log.
- **Infrastructure tests** cover authentication services and the calendar integration. **API tests** cover controllers.
- The selected browser journey runs against the composed API, Vite app and disposable PostgreSQL service in CI. It covers first-run household onboarding, Agenda entry and Agenda-to-Lists navigation at desktop and phone widths; it does not exercise the published container image or all surface behaviors. See [`docs/engineering-e2e.md`](../../engineering-e2e.md).

Accepted target: [ADR-0024](../09-architecture-decisions/ADR-0024-enforce-architecture-with-analyzers-and-tests.md) adds Roslyn analyzers that fail the build when a module, entity or handler rule is broken, and an architecture test project for the rules an analyzer cannot see. Neither exists yet.

### Evidence

[`tests/backend`](../../../tests/backend); domain and application tests assert on the raised `DomainEvents`.

## API Contracts and Explicit Mapping

### Scope

Every HTTP request and response body. Recorded in [ADR-0006](../09-architecture-decisions/ADR-0006-map-explicitly-without-automapper.md).

### Mechanism

- API models live in `DomusMind.Contracts.<Context>` namespaces, grouped by context. No `Model.*` namespace exists. Request models end in `Request`, response models end in `Response`, and composite read items such as timeline entries may drop the suffix. The `Dto` suffix is not used. Domain entities are never serialized.
- Handlers return Contracts response types directly. Mapping is hand-written, either as a constructor call in the handler or as a LINQ `Select` into the response type. No mapping library is referenced.
- Contract evolution is additive: new optional fields may be added, existing fields keep their meaning, and clients must tolerate unknown fields. URL versioning is not used.

### Evidence

[`src/backend/DomusMind.Contracts`](../../../src/backend/DomusMind.Contracts). There is no AutoMapper package in any `*.csproj`. `DomusMind.Contracts.csproj` references `DomusMind.Domain` even though no contract type uses it.

## Persistence and Read Projections

### Scope

All state in PostgreSQL through one EF Core context. Recorded in [ADR-0007](../09-architecture-decisions/ADR-0007-use-ef-core-directly-without-generic-repositories.md).

### Mechanism

- A single `DomusMindDbContext` and a single database serve every context, including the authentication, family-access and system tables. The context is exposed to the application as `IDomusMindDbContext` (`Set<T>()`, `SaveChangesAsync`). There are no repositories over aggregates. Handlers query and add through `Set<T>()`.
- Mapping lives in one `IEntityTypeConfiguration` per type under [`Persistence/Configurations/<Context>`](../../../src/backend/DomusMind.Infrastructure/Persistence/Configurations), applied from the assembly. Tables and columns use snake_case. Strongly typed IDs and value objects are stored through value conversions, and children are owned or mapped inside their aggregate's configuration.
- Reads use `AsNoTracking()` and project straight into response types. No separate read-model store exists.
- Migrations live in [`Persistence/Migrations`](../../../src/backend/DomusMind.Infrastructure/Persistence/Migrations) and are applied at application startup (see [Deployment View](../07-deployment-view/README.md)).
- `SharedList.Version` is an optimistic concurrency token. Each list mutation increments it, so concurrent writes from separate `DbContext` instances cannot silently overwrite a committed list change. Other aggregates remain last-writer-wins.

### Evidence

[`DomusMindDbContext.cs`](../../../src/backend/DomusMind.Infrastructure/Persistence/DomusMindDbContext.cs), [`IDomusMindDbContext.cs`](../../../src/backend/DomusMind.Application/Abstractions/Persistence/IDomusMindDbContext.cs).

## Domain Events and the Event Log

### Scope

All command handlers that change an aggregate. Recorded in [ADR-0008](../09-architecture-decisions/ADR-0008-collaborate-across-modules-through-persisted-domain-events.md). The runtime sequence is shown in the [Runtime View](../06-runtime-view/README.md).

### Mechanism

- Domain events implement `IDomainEvent` (`OccurredAtUtc`) and are buffered on the aggregate root.
- After changing an aggregate root, its handler passes that root to `IEventLogWriter.WriteAsync` and clears its events when the call returns. `EventLogWriter` adds one `event_log` row per event and calls `SaveChangesAsync`. With the production relational provider, it holds a transaction open while dispatching the saved events, allowing reaction handlers to save their aggregates and event rows in the same transaction. A failed reaction rolls the entire command back. Handlers do not save aggregate state before writing its events.
- Meal Planning uses the same `IEventLogCommitParticipant` mechanism as Inbox: its `MealPlanningDbContext` saves on the core connection and transaction, so a meal plan, recipe or weekly template row and its event-log rows commit or roll back together, including the Lists reaction to `ShoppingListRequested`.
- Inbox uses an `IEventLogCommitParticipant` to save its module DbContext on the core connection and transaction before event-log rows are committed. A failed reaction rolls both contexts back; the PostgreSQL commit and rollback test covers this shared transaction.
- Calendar uses the same participant (`CalendarEventCommitParticipant`, owning Plans, Timeline Notes, subscriptions and external connections) so a Calendar change and its event-log rows commit or roll back together; a PostgreSQL test covers both outcomes.
- Lists uses the same participant (`ListsEventCommitParticipant`) so a list change and its event-log rows commit or roll back together; a PostgreSQL test covers both outcomes. The Telegram shopping flow passes its core connection and transaction to Lists through `ListsSession` so its reads and row locks join the same transaction.
- Each event-log row records the originating aggregate type and GUID, the module derived from the aggregate namespace, the event's schema version (currently 1 by default), and the serialized payload. When a W3C `Activity.Current` exists, its trace ID and span ID supply correlation and causation IDs; those columns remain null without a W3C activity. The log is append-only by convention: the application does not update or delete entries, but the database does not prevent direct updates or deletes.
- `IDomainEventDispatcher` resolves `IDomainEventHandler<T>` implementations from DI after the writer saves event rows. `CreateShoppingListFromMealPlanEventHandler` is the first subscriber: it reads the consolidated ingredients of the referenced meal plan through `IShoppingListSourceReader` and creates a Lists-owned `SharedList`. The request event supplies a stable list id; repeated delivery for that id reuses the existing list. Other event types are still audit-only. The event log remains append-only by application convention, not by database constraint.

### Evidence

[`AggregateRoot.cs`](../../../src/backend/DomusMind.Domain/Abstractions/AggregateRoot.cs), [`EventLogWriter.cs`](../../../src/backend/DomusMind.Infrastructure/Events/EventLogWriter.cs), [`EventLogEntryConfiguration.cs`](../../../src/backend/DomusMind.Infrastructure/Persistence/Configurations/EventLog/EventLogEntryConfiguration.cs), [`DomainEventDispatcher.cs`](../../../src/backend/DomusMind.Infrastructure/Messaging/DomainEventDispatcher.cs).

## Identifiers

### Scope

All aggregate and entity identities. Recorded in [ADR-0009](../09-architecture-decisions/ADR-0009-use-guid-backed-strongly-typed-identifiers.md), which supersedes the never-implemented ULID rule of archived [ADR-0009](../09-architecture-decisions/archive/0009-use-ulid-based-strongly-typed-identifiers.md).

### Mechanism

- Each aggregate has its own strongly typed ID, a `readonly record struct` such as `FamilyId(Guid Value)` with `New()` and `From(...)`. IDs of different types cannot be mixed up at compile time.
- The format is `Guid`. `New()` calls `Guid.NewGuid()`, PostgreSQL stores the value as `uuid` through EF value conversions, Contracts type the IDs as `Guid`, and routes constrain IDs with `{id:guid}`.
- Most create commands generate the ID on the server. The Meal Planning create commands (`CreateMealPlan`, `CreateRecipe`, `CreateWeeklyTemplate`, `CopyMealPlanFromPreviousWeek`) take a GUID generated by the web app.
- IDs are immutable and never encode mutable data. They are part of the long-lived data and API contract.

### Evidence

[`FamilyId.cs`](../../../src/backend/DomusMind.Domain/Family/FamilyId.cs), [`FamilyConfiguration.cs`](../../../src/backend/DomusMind.Modules.Family/Persistence/Configurations/FamilyConfiguration.cs).

## Authentication, Authorization and Identity Separation

### Scope

Every API request. Production follows [ADR-0013](../09-architecture-decisions/ADR-0013-production-oidc-and-explicit-access-binding.md), superseding the local-password choice in ADR-0002.

### Mechanism

- **Production authentication.** The configured confidential OIDC client uses code, PKCE, state/nonce validation and MFA assurance 2. A verified identity binds to an existing application user through a single-use invitation or the restricted first-administrator designation. Later sign-in uses issuer+subject. Provider tokens are discarded; the browser receives a Secure, HttpOnly, SameSite=Lax host cookie referencing a server-held ticket. A five-minute pending cookie grants only invitation acceptance. Single-instance tickets have a fixed, operator-selected expiry (30 minutes by default, configurable up to 30 days). An optional private file store encrypts tickets with Data Protection so they survive restart; an optional persistent opaque cookie remembers the browser until that same expiry. [ADR-0014](../09-architecture-decisions/ADR-0014-configurable-household-session-duration.md) defines this bounded session policy. Every authenticated request checks enabled access and its session generation. Browser mutations require exact origin plus CSRF; the CSRF cookie is Secure, HttpOnly and host-only. A same-origin referrer policy preserves the Origin header for form logout while suppressing cross-origin referrers.
- **Development compatibility.** Aspire can still select the development BFF test mapping or the legacy local-JWT/password mode for isolated development. Production requires `Authentication:Mode=oidc-bff` and rejects password login, refresh, reset/provisioning and the old MCP human login. MCP remains a separate in-process issuer with its existing scoped grants; human consent management authenticates through the production BFF.
- **Private Shepherd transport.** The Herd-only, read-only OAuth pilot can use its exact configured HTTPS issuer on a private IPv4 address alongside the existing application origin. Only the delegated OAuth, discovery, MCP and OIDC callback routes accept that additional authority. Application pages, household REST APIs and unknown paths remain unavailable there. The trusted proxy must restrict this listener to the intended LAN/VPN networks and keep these integration routes off the public frontend. Register the exact private OIDC callback without replacing the application's existing callback. Grant management uses the current BFF principal; a legacy MCP login cookie cannot authorize it in production mode. Consent, source authorization and selected-child filtering remain separate requirements.
- **Identity separation.** The authentication `User` is distinct from the domain `Member`. A member may be linked to an `AuthUserId`, and the `user_family_access` table grants a user access to a family. No auth framework type reaches `DomusMind.Domain`. `ICurrentUser` hands the application only the user's ID, email and roles from the token claims.
- **Authorization is family-scoped and enforced in handlers.** Every family-scoped handler calls `IFamilyAuthorizationService.CanAccessFamilyAsync(userId, familyId)` before it acts and throws the context's `AccessDenied` code if the check fails. Handlers then apply the context's role rules themselves, for example manager-only member administration. The household is the isolation boundary for all data.
<!-- pdac:cite id="CON-PRODUCT-HOUSEHOLD-FIRST" digest="sha256:40c8628e2f44fba175c52ed382f24022d58756b9784aeb6d53fc21b0348a2792" -->
- **First-run bootstrap.** A private operator token and same-origin CSRF protect setup. One serializable transaction designates the first administrator email and closes initialization. Only the matching provider-verified account can claim it, within seven days; no household is created automatically. The configuration-driven local-password seed never runs in BFF mode.

### Evidence

[`AuthInfrastructureExtensions.cs`](../../../src/backend/DomusMind.Infrastructure/Auth/AuthInfrastructureExtensions.cs), [`FamilyAuthorizationService.cs`](../../../src/backend/DomusMind.Infrastructure/Auth/FamilyAuthorizationService.cs), [`RefreshTokenStore.cs`](../../../src/backend/DomusMind.Infrastructure/Auth/RefreshTokenStore.cs), [`AuthSeedService.cs`](../../../src/backend/DomusMind.Infrastructure/Auth/AuthSeedService.cs). Every handler performs the family check except the auth, setup and language handlers and the two that resolve or create the caller's own family.

## Governed instructions and skills

### Scope

Instructions that shape agents ([ADR-0022](../09-architecture-decisions/ADR-0022-agents-pull-work-and-use-typed-core-tools.md) decision 9, BR-SKILL-ACTIVATION).

### Mechanism

- First versions and the named cases are repository files shipped with the agents host; every later version is an immutable row in the agents database with its digest, proposer, evaluation and history. The cases, the verifier and the activation policy change only through pull requests and have no runtime write path.
- Authority is split by role. An agent may only propose a version of a skill it uses. Only the verifier evaluates, only the operator turns automatic activation on, and only the operator or a household manager (family-only reach) approves a version that waits. Every decision names the exact version and digest and is rechecked by the host.
- A skill grants no tool, permission or budget. Family use holds no development power: the store, verifier, policy and the Platform skill use cases reference no git, GitHub, process or deployment client.
- Text from documents, memory, tool results and other agents is information, never a proposal.

### Evidence

[`SkillStoreArchitectureTests`](../../../tests/backend/DomusMind.ArchitectureTests/SkillStoreArchitectureTests.cs), [`SkillGovernanceArchitectureTests`](../../../tests/backend/DomusMind.ArchitectureTests/SkillGovernanceArchitectureTests.cs) (each scan asserts a non-zero file count), [`SkillLifecycleEndToEndTests`](../../../tests/backend/DomusMind.Agents.Host.Tests/SkillLifecycleEndToEndTests.cs), [`SkillGovernanceRoundTripTests`](../../../tests/backend/DomusMind.Agents.Host.Tests/SkillGovernanceRoundTripTests.cs), [`ActivationPolicy.cs`](../../../src/backend/DomusMind.Agents.Host/Skills/ActivationPolicy.cs).

## API Conventions and Error Model

### Scope

The REST surface of `DomusMind.Api`.

### Mechanism

- Routes are `api/<plural-resource>` and are nested under `families/{familyId}` or `members/{memberId}` only when ownership is explicit. Queries use `GET` and commands use `POST`, `PUT`, `PATCH` or `DELETE`. Swagger (Swashbuckle) documents every endpoint with a bearer security scheme and is enabled in all environments.
- **Errors do not use RFC 7807 problem details.** Each context defines one exception type with an error-code enum, for example `FamilyException` with `FamilyErrorCode`. Each controller maps codes to statuses: invalid input becomes 400, access denied 403, not found 404, and duplicates or invalid state 409. EF concurrency failures also return 409 with code `concurrency_conflict` so the client can reload the current list. Calendar also uses 422, 502 and 503. Most error bodies are `{ "error": "<message>" }`, a request rejected by the validation decorator returns 400 `{ "code": "validation_failed", "errors": [codes], "traceId" }`, setup returns `{ "code", "message" }`, and other unhandled exceptions return 500 with `{ "code", "message", "traceId" }`. Only model-binding failures produce ASP.NET's default `ValidationProblemDetails`. `DomusMind.Contracts/Errors` holds only `RequestValidationFailedResponse`, the body of the validation 400 described above.

### Evidence

[`Program.cs`](../../../src/backend/DomusMind.Api/Program.cs), [`OpenApiAuthExtensions.cs`](../../../src/backend/DomusMind.Api/OpenApi/OpenApiAuthExtensions.cs), [`Api/Controllers`](../../../src/backend/DomusMind.Api/Controllers).

## Validation

### Scope

All commands.

### Mechanism

Validation has three layers: model binding under `[ApiController]`, request validators run by the dispatcher chain, and invariants in domain factories and aggregate methods. A validator implements `IValidator<T>` ([`Application/Abstractions/Validation`](../../../src/backend/DomusMind.Application/Abstractions/Validation)), sits beside its handler and is registered next to it. The validation decorator reports every error code from every validator together as `RequestValidationException`, which the global exception handler ([`GlobalExceptionHandling.cs`](../../../src/backend/DomusMind.Api/GlobalExceptionHandling.cs)) maps to HTTP 400 with `{ code: "validation_failed", errors: [codes], traceId }` and never echoes submitted values. The decorator throws instead of returning a result because handlers return `TResponse`, not a result type. The handler suppresses the ASP.NET exception-middleware diagnostics, which would log the full exception message and stack, logs unhandled exceptions by type name only, and logs nothing extra for a validation failure; the `traceId` is the same trace id the completion log entry carries. The pilot slice is `RenameList` (`RenameListCommandValidator`). The other slices still check shape at the start of the handler and throw the context's `InvalidInput` code; they move with their module (ADR-0020).

### Evidence

[`CreateFamily.cs`](../../../src/backend/DomusMind.Modules.Family/CreateFamily.cs).

## Time and Dates

### Scope

Domain events, audit fields, scheduling and expiry.

### Mechanism

Instants are UTC `DateTime` values and the property names end in `Utc`. Calendar dates and times of day travel as ISO strings (`yyyy-MM-dd`, `HH:mm`), and the internal `TemporalParser` in [`Application/Temporal`](../../../src/backend/DomusMind.Application/Temporal) parses and round-trips them. `RepeatExpansion` expands recurrences for Calendar, Family and Tasks reads. Display formatting is left to the client. There is no clock abstraction: domain, application and infrastructure code read `DateTime.UtcNow` directly, so time-dependent behavior cannot be controlled in tests.

## Localization

### Scope

Web app text and household language preference.

### Mechanism

Interface text is localized in the client with `react-i18next`. Locale bundles live in [`src/web/app/src/i18n/locales`](../../../src/web/app/src/i18n/locales) (en, de, es, fr, it, ja, zh). The `DomusMind.Modules.Languages` module owns the `supported_languages` catalog in its own `languages` schema (its `LanguagesDbContext` and migration history); `LanguageSeedService` seeds it at startup after the core and module migrations, and `GET /api/languages` serves it anonymously from a one-file Minimal API use case with the path and response models unchanged for the web app. It also validates a family's primary language against that catalog. API error messages are English and are not localized.

## Configuration and Secrets

### Scope

Every runtime environment.

### Mechanism

Standard ASP.NET Core configuration with sections `Authentication`, `Bff`, `ConnectionStrings:domusmind`, `Jwt`, `BootstrapAdmin`, `MicrosoftGraph` and `ExternalCalendarRefresh` (defaults in [`appsettings.json`](../../../src/backend/DomusMind.Api/appsettings.json)). Options are bound and validated before database migrations. A missing JWT signing key or one under 32 characters, an enabled bootstrap admin without credentials, or a partially configured Outlook integration with no valid 32-byte Base64 encryption key and exact callback allow-list stops the application from starting. The Outlook callback URI must be HTTPS (loopback HTTP is accepted for development) and match the configured callback exactly. In the self-hosted stack, values come from `.env` through `Section__Key` environment variables. In development, Aspire injects the connection string and user secrets supply the rest. Secrets are never committed.

OAuth state is a cryptographically random opaque value. The API persists its hash with the initiating user, family, member, exact redirect URI, encrypted PKCE verifier and ten-minute expiry. It atomically consumes this record before exchanging the authorization code, so a callback cannot be replayed or moved to another signed-in user/member. PKCE uses S256. Serialized MSAL cache data and cached access tokens use versioned AES-GCM envelopes with the configured 256-bit key. The OAuth verifier uses the same authenticated encryption while pending.

Only the delegated `Calendars.Read` Graph permission is accepted; write or other Graph scopes are rejected.
<!-- pdac:cite id="CON-CALENDAR-OUTLOOK-PULL-ONLY" digest="sha256:c575d9e19b4520f13a09facea0c1196b6a42ec1f4554865cdb470485d46eb4b0" -->

Inbox interpretation and explicit Chats requests use one household provider route with one to three ordered hosted or local targets. Target configuration is stored by household; saved credentials are encrypted with an ASP.NET Core Data Protection protector and are never returned by the route query. Only household managers can replace the route. Retryable provider availability or capability failures advance to the next target, and the route reports the target that handled a request and whether fallback occurred. Ordinary Chat messages are not sent to a provider. In the Compose deployment, a separate persistent volume retains the Data Protection key ring so protected credentials remain readable after container restarts. <!-- pdac:cite id="FR-ASSISTANT-CONFIGURE-PROVIDERS" digest="sha256:cbc68a46b1c8cdec569c82e15ae1ae4de01a615795e09a8f543c24e2ad215d99" -->

Chat assistant messages persist provider name, hosting and fallback status. An Inbox item created from a household Chat action retains the source Chat message id and the same provider metadata, allowing the member to inspect where the proposal originated. Private-thread action text is not copied to Inbox. <!-- pdac:cite id="QR-ASSISTANT-PROVIDER-PRIVACY" digest="sha256:53c54e57872a7a64589fc061ad86f73f462ff8e234652657ed0b76d068c86b1d" -->

Calendar subscription URLs are 256-bit random bearer secrets. Persistence contains only a SHA-256 verifier; the URL is returned only on creation, the feed route is public by design, and success responses disable HTTP caching. The route template prevents request telemetry from needing a raw token value. The Calendar aggregate records successful access time and count alongside its append-only domain events.
<!-- pdac:cite id="QR-CALENDAR-SUBSCRIPTION-SECURITY" digest="sha256:e7404164d86baa68d2cc524cdb77da384d83aa22a4449f5cf94b4bf8caa02147" -->
<!-- pdac:cite id="BR-CALENDAR-SUBSCRIPTION-ACCESS" digest="sha256:f7db6fc0557ada6415b104ae666d440ece7d3752dab4dcbcfff063274ce987d5" -->

The first migration under this policy clears legacy token-cache and access-token values that were previously stored without authenticated encryption. It retains calendar connections, feeds and imported entries. Members must authorize the same Microsoft account again; the connect handler replaces tokens on the existing connection. Changing the key later makes current caches unreadable and requires the same reconnect.

## Removal and scope in Knowledge

### Scope

Everything the Knowledge module serves (passages, memory entries, handoffs), under [ADR-0021](../09-architecture-decisions/ADR-0021-build-knowledge-on-dotnet-libraries.md), [ADR-0027](../09-architecture-decisions/ADR-0027-keep-removals-in-a-core-wide-ledger.md) and [ADR-0023](../09-architecture-decisions/ADR-0023-own-assembly-and-schema-per-new-module.md).

### Mechanism

- A search runs only inside a `PermittedScope` (the permitted source versions). Its constructor is internal to `ScopeResolver`, which builds it from `IPermittedVersionSource`; an empty or missing scope returns nothing. Passages of a replaced version are never in scope.
- The removal ledger is a separate database. A removal writes the ledger first, then commits; Knowledge applies records at start (`RemovalGuard`), after a restore or rebuild, and on every read (`KnowledgeReadGate` reads records since the last applied sequence). Search, memory and handoffs return 503 while the gate is closed, which includes an unreadable ledger. A ledger record names a source and grants nothing. Documents follows the same rule for its own content: deleting a document writes the ledger first, `DocumentRemovalGuard` applies it at start, after a restore and every 15 seconds, and document reads answer 503 until it has (`IDocumentReadGate`). Narrowing a document audience follows the same rule with member-scoped records ([ADR-0027](../09-architecture-decisions/ADR-0027-keep-removals-in-a-core-wide-ledger.md) amendment 1): removing a reader writes `restricted` for that member, listing them again writes `lifted`, and revoking Telegram search writes `revoked` for the reserved subject `telegram-search`. A record that carries a member id closes nothing for anybody else; Knowledge ignores it, and `DocumentAccess` narrows every read, list, download, search and group search by the net denial of each member, replayed in ledger order. A lift never reopens a deleted document.
- A retired source identity cannot be published again, even before its first publication. Memory derived from a removed source is blocked with it.
- Memory is never authority: an entry has an owner, an audience, a lifetime and a source; a decision or result is usable only after an accepted exact version; a changed or removed source marks the entry "check again" (read-time comparison through `ISourceVersions`; with no registered version source the entry fails closed).
- A handoff lists exact entry ids and is delivered complete or reported incomplete; a private note can never be listed in one; an acknowledgement is not an approval. Withdrawing a memory entry writes the ledger first (source kind `knowledge-memory`, the entry id, retired), so an older backup cannot bring it back.

### Evidence

[`KnowledgeSearch.cs`](../../../src/backend/DomusMind.Modules.Knowledge/Search/KnowledgeSearch.cs), [`ScopeResolver.cs`](../../../src/backend/DomusMind.Modules.Knowledge/Search/ScopeResolver.cs), [`KnowledgeReadGate.cs`](../../../src/backend/DomusMind.Modules.Knowledge/Removal/KnowledgeReadGate.cs), [`RemovalReconciler.cs`](../../../src/backend/DomusMind.Modules.Knowledge/Removal/RemovalReconciler.cs), [`DeferredObligationTests.cs`](../../../tests/backend/DomusMind.ArchitectureTests/DeferredObligationTests.cs) (reconciling modules), [`KnowledgeRemovalEndToEndTests`](../../../tests/backend/DomusMind.Api.Tests/Knowledge/KnowledgeRemovalEndToEndTests.cs) (the real `Program.cs`, both databases, restore of an older schema).

## Agent authority, budget and routing

### Scope

Every call an agent makes to the core, under [ADR-0022](../09-architecture-decisions/ADR-0022-agents-pull-work-and-use-typed-core-tools.md), [ADR-0023](../09-architecture-decisions/ADR-0023-own-assembly-and-schema-per-new-module.md) and [ADR-0028](../09-architecture-decisions/ADR-0028-route-every-model-call-through-the-core.md).

### Mechanism

- A work token names a work item and a lease generation and nothing else. On each call `IAgentAuthority.DeriveAsync` reads the stored item and derives agent (from the code catalogue), member (the requester stored on the root), grant (`IAgentGrants`, the single seam for named grants later), allowed tools and budget. A name, header or body field sent by the host never widens it.
- Refusals: item differs from the token 403, item missing 404, generation or lease expired 409, root cancelled or deadline passed 409, tool not allowed 403 without saying whether the tool exists, budget spent 429 (model calls and delegation only), grant gone 403.
- Agent endpoints exist only through `MapAgentRoutes` (internal to Platform). Web endpoints refuse a work token and agent endpoints refuse a web principal; architecture tests assert a non-zero number of agent routes.
- One budget per request in `work_budgets`, changed only by one conditional `UPDATE ... WHERE used + n <= limit`; a check constraint keeps used within limit.
- Routing is decided when the root is created and stored (`local_only` or `hosted_allowed`); children can only tighten it; endpoint selection takes it and there is no fallback. The member's own text never marks a request document-derived, only passages the core returned.
- A contribution row holds no text; who answered is read from core records, never from the host's words.

### Evidence

[`AgentAuthority.cs`](../../../src/backend/DomusMind.Modules.Platform/Agents/AgentAuthority.cs), [`DelegateWork.cs`](../../../src/backend/DomusMind.Modules.Platform/Agents/DelegateWork.cs), [`ModelRouting.cs`](../../../src/backend/DomusMind.Modules.Platform/Agents/ModelRouting.cs), [`AgentAuthorityTests.cs`](../../../tests/backend/DomusMind.Platform.Tests/AgentAuthorityTests.cs), [`WorkTreeTests.cs`](../../../tests/backend/DomusMind.Platform.Tests/WorkTreeTests.cs), [`ModelRoutingTests.cs`](../../../tests/backend/DomusMind.Platform.Tests/ModelRoutingTests.cs), [`CoordinationEndToEndTests.cs`](../../../tests/backend/DomusMind.Agents.Host.Tests/CoordinationEndToEndTests.cs) (the real `Program.cs` with the agents host in process).

## Scheduled work and occurrence identity

### Scope

Work that starts at a local time on behalf of no request: the work triggers of the Platform module (issue #452). The family Telegram publication schedules, the calendar refresh and routines have their own mechanisms and are not covered here.

### Mechanism

- An occurrence is identified by its trigger and a key: `s:<local calendar date>` for a scheduled slot, `m:<id>` for a manual run, `r:<retried occurrence id>` for a retry. A unique index on both makes the once-only rule hold across restarts, processes and owners; none of them is part of the key.
- Every creator of an occurrence (scheduler, manual run, retry) takes the trigger row lock first, so the check for an active occurrence and the insert are one step. A partial unique index allows one `pending` or `running` occurrence per trigger as the last word.
- Time rules live in `TriggerTiming`: the zone is named and never inferred, a repeated local time is one slot at its first instant, a nonexistent one is recorded as skipped, and only the latest due slot after the date fence and the enable time is recorded after a stop.
- Authority is checked when an occurrence starts and again after the source is read; the owner must still belong to the household and the source, execution and publication grants are three separate flags. A scheduled run's principal has no member and no tool.
- Publication is claimed with a revision check before anything is sent, an uncertain result is checked before a new send, and a claim without an outcome becomes uncertain. Draft text, source text and agent answers are household content and are never logged.

### Evidence

[`OccurrenceScanner.cs`](../../../src/backend/DomusMind.Modules.Platform/Triggers/OccurrenceScanner.cs), [`OccurrenceRunner.cs`](../../../src/backend/DomusMind.Modules.Platform/Triggers/OccurrenceRunner.cs), [`TriggerTiming.cs`](../../../src/backend/DomusMind.Modules.Platform/Triggers/TriggerTiming.cs), [`PublishOccurrence.cs`](../../../src/backend/DomusMind.Modules.Platform/Triggers/PublishOccurrence.cs), [`TriggerConfigurations.cs`](../../../src/backend/DomusMind.Modules.Platform/Persistence/TriggerConfigurations.cs).

<!-- pdac:cite id="BR-TRIGGER-IS-NOT-PUBLICATION" digest="sha256:d7a4bcf25e48bd66612f2a9be8792ece17af7be6da1280416325ef25bf1eae40" -->

## Architecture enforcement

Own Roslyn analyzers (rule IDs `DMARCH001` to `DMARCH006`) and an architecture test project fail the build on violations of the accepted architecture, on the moved module assemblies, under [ADR-0024](../09-architecture-decisions/ADR-0024-enforce-architecture-with-analyzers-and-tests.md). See [architecture enforcement](architecture-enforcement.md) for the rules, tests, suppression policy and rollout.

## Production identity

[ADR-0013](../09-architecture-decisions/ADR-0013-production-oidc-and-explicit-access-binding.md) defines the production BFF, operator-only initialization, explicit invitations, stable external binding, immediate session invalidation and staged deployment. The in-process MCP issuer remains separate. See the [operator runbook](../../../deploy/README-identity.md).

## Operating records of the node program

The node's logs and metrics identify the node, release and request and carry no credential, address, policy content or request payload ([QR-PLATFORM-TELEMETRY-PRIVACY](../../product/model/requirements/quality/qr-platform-telemetry-privacy.md)). Logs are one JSON object per line from a small own `ILoggerProvider` with a closed set of fields, written by source-generated `LoggerMessage` methods with unique event IDs 5301 to 5306 (the solution-wide uniqueness test covers them); exception messages are never written. Metrics (`domusmind_node_polls_total`, `domusmind_node_requests_total`, `domusmind_node_refusals_total`, `domusmind_node_core_reachable`, `domusmind_node_certificate_expiry_days`, `domusmind_node_policy_info`) are written atomically to a Prometheus `.prom` textfile, because the node opens no port. A test sends marker text through a request and proves that no log line and no metric contains it. The core side returns only stable refusal codes (`OperationCodes`), none of which carries node or family content.

<!-- pdac:cite id="QR-PLATFORM-TELEMETRY-PRIVACY" digest="sha256:739264a0b1fb8be8fc991039276ce7b0f25a9c5cb2651c66f068c3eb07ed0338" -->

## Integrated platform proposal — issue #442

The owner selected one DomusMind product/monorepo. Archived [ADR-0024](../09-architecture-decisions/archive/ADR-0024-integrated-platform-and-runtime-boundaries.md) records the proposed boundary transition; [#445](https://github.com/juangcarmona/domusmind/issues/445) owns this section's detailed target view. The [refinement agreement](../../engineering/platform-442-refinement.md) separates selected direction, current evidence and unresolved design. Existing deployed views remain evidence of the preceding runtime, not a completed migration.
