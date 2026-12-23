---
title: Crosscutting Concepts
arc42-section: "08"
description: The shared mechanisms every DomusMind bounded context follows, covering the domain model, mediator, slices, mapping, persistence, events, identifiers, security, errors, validation, time, localization and configuration.
---

# Crosscutting Concepts

Each concept below applies to all six bounded contexts (Family, Responsibilities, Calendar, Tasks, Lists, Meal Planning) in the backend projects described in the [Building Block View](05-building-block-view.md). Where the code does not yet fully realize a concept, the gap is stated here and tracked in [Risks and Technical Debt](11-risks-and-technical-debt.md).

## Domain Model Conventions

### Scope

`DomusMind.Domain`, all contexts. Authentication users, refresh tokens, family access grants, the supported-language catalog and system initialization are infrastructure records, not aggregates.

### Mechanism

- Aggregate roots derive from `AggregateRoot<TId>`, which derives from `Entity<TId>` (identity equality). Value objects derive from `ValueObject` or are records. All of them live in [`Domain/Abstractions`](../../src/backend/DomusMind.Domain/Abstractions).
- State changes go through methods on the root. The root checks invariants and records domain events with `RaiseDomainEvent`. Value-object factories such as `FamilyName.Create` reject invalid values.
- **One command modifies one aggregate.** A command handler loads or creates one aggregate, calls it, and commits. Work that spans aggregates is separate commands. A handler may also write infrastructure records in the same commit, for example `CreateFamily` granting the creator family access. `RequestShoppingList` is a known exception: it creates a `SharedList` (Lists) and updates the `MealPlan` in the same command.
- Aggregates in other contexts refer to people and households by identifier only and never by object reference, so the Family context remains the only owner of household structure.
<!-- pdac:cite id="BR-FAMILY-OWNS-HOUSEHOLD-STRUCTURE" digest="sha256:661a8bfff912e490d64710e11b333119cb4143fdf597ca2672523e0bd7fae034" -->
- The domain project references no other project and no framework package.

### Evidence

[`DomusMind.Domain.csproj`](../../src/backend/DomusMind.Domain/DomusMind.Domain.csproj) has no references. The per-context aggregate folders are under [`src/backend/DomusMind.Domain`](../../src/backend/DomusMind.Domain). Invariant tests are in [`tests/backend/DomusMind.Domain.Tests`](../../tests/backend/DomusMind.Domain.Tests).

## Internal Application Mediator

### Scope

Every API request that reaches application behavior. The decision is recorded in [ADR-0001](../adr/0001-use-an-internal-application-mediator.md).

### Mechanism

Controllers call `ICommandDispatcher` or `IQueryDispatcher` with an `ICommand<TResponse>` or `IQuery<TResponse>`. The dispatchers in [`Infrastructure/Messaging`](../../src/backend/DomusMind.Infrastructure/Messaging) resolve the closed handler type from DI and invoke it by reflection. There is no pipeline or behavior chain, so validation, authorization and event logging happen inside each handler. Every handler is registered by hand in [`Application/DependencyInjection`](../../src/backend/DomusMind.Application/DependencyInjection), with no assembly scanning. A missing registration shows up only at runtime as a `HandlerResolutionException`, which the global exception handler returns as HTTP 500 with code `handler_resolution_failed`. Handlers never call other handlers.

### Evidence

[`Application/Abstractions/Messaging`](../../src/backend/DomusMind.Application/Abstractions/Messaging), [`CommandDispatcher.cs`](../../src/backend/DomusMind.Infrastructure/Messaging/CommandDispatcher.cs), [`Program.cs`](../../src/backend/DomusMind.Api/Program.cs).

## Vertical Slices and Thin Controllers

### Scope

All capabilities in `DomusMind.Application/Features/<Context>/<Capability>` and all controllers in `DomusMind.Api/Controllers`. The slice layout is described in the [Building Block View](05-building-block-view.md). The controller style is recorded in [ADR-0005](../adr/0005-expose-a-rest-api-through-aspnet-core-controllers.md).

### Mechanism

- A slice is named after the capability in domain language (`ScheduleEvent`, `AssignPrimaryOwner`), not after a storage operation such as `CreateEventRecord`. A slice holds its command or query and its handler. There is no shared service layer between slices and no generic repository. The few repositories that exist (`AuthUserRepository`, `SystemInitializationRepository`) are specific to authentication and setup infrastructure.
- Commands and queries are immutable `sealed record`s that carry only the inputs the capability needs, plus the requesting user's id from `ICurrentUser`.
- Handlers never call other handlers directly. The only handler that dispatches is the orchestration command `SyncMemberExternalCalendarConnections`, which fans out one aggregate-scoped `SyncExternalCalendarConnection` command per connection through `ICommandDispatcher`.
- Controllers are transport adapters. They bind the request model, build the command or query, dispatch it, and translate the result or the context exception into an HTTP response. They contain no domain or persistence logic.
- No slice imports another context's application code. Every `Features` namespace import stays inside its own context. However, all contexts share one `DbContext`, so handlers read other contexts' aggregates directly, for example Calendar and Lists handlers checking `Family` members. Cross-context writes go through domain events (see [Domain Events and the Event Log](#domain-events-and-the-event-log)); the shopping-list derivation is the first registered reaction.

### Evidence

[`Application/Features`](../../src/backend/DomusMind.Application/Features), [`FamiliesController.cs`](../../src/backend/DomusMind.Api/Controllers/FamiliesController.cs), [`SyncMemberExternalCalendarConnectionsCommandHandler.cs`](../../src/backend/DomusMind.Application/Features/Calendar/SyncMemberExternalCalendarConnections/SyncMemberExternalCalendarConnectionsCommandHandler.cs).

## Testing Strategy

### Scope

All backend projects, with one test project for each under [`tests/backend`](../../tests/backend). Every test project runs in `backend build` (see [DevOps](../devops.md#ci-workflows)).

### Mechanism

- **Domain tests** (`DomusMind.Domain.Tests`, organised by context) exercise aggregates directly. They assert state changes, rejected invariants and the domain events raised.
- **Application tests** (`DomusMind.Application.Tests`) run each handler against `DomusMindDbContext` on the EF Core in-memory provider (not PostgreSQL), testing state change, authorization denial, error codes and event-log writes. Separate folders cover the dispatchers and the event log.
- **Infrastructure tests** cover authentication services and the calendar integration. **API tests** cover controllers.
- The selected browser journey runs against the composed API, Vite app and disposable PostgreSQL service in CI. It covers first-run household onboarding, Agenda entry and Agenda-to-Lists navigation at desktop and phone widths; it does not exercise the published container image or all surface behaviors. See [`docs/engineering-e2e.md`](../engineering-e2e.md).

### Evidence

[`tests/backend`](../../tests/backend); domain and application tests assert on the raised `DomainEvents`.

## API Contracts and Explicit Mapping

### Scope

Every HTTP request and response body. Recorded in [ADR-0006](../adr/0006-map-explicitly-without-automapper.md).

### Mechanism

- API models live in `DomusMind.Contracts.<Context>` namespaces, grouped by context. No `Model.*` namespace exists. Request models end in `Request`, response models end in `Response`, and composite read items such as timeline entries may drop the suffix. The `Dto` suffix is not used. Domain entities are never serialized.
- Handlers return Contracts response types directly. Mapping is hand-written, either as a constructor call in the handler or as a LINQ `Select` into the response type. No mapping library is referenced.
- Contract evolution is additive: new optional fields may be added, existing fields keep their meaning, and clients must tolerate unknown fields. URL versioning is not used.

### Evidence

[`src/backend/DomusMind.Contracts`](../../src/backend/DomusMind.Contracts). There is no AutoMapper package in any `*.csproj`. `DomusMind.Contracts.csproj` references `DomusMind.Domain` even though no contract type uses it.

## Persistence and Read Projections

### Scope

All state in PostgreSQL through one EF Core context. Recorded in [ADR-0007](../adr/0007-use-ef-core-directly-without-generic-repositories.md).

### Mechanism

- A single `DomusMindDbContext` and a single database serve every context, including the authentication, family-access and system tables. The context is exposed to the application as `IDomusMindDbContext` (`Set<T>()`, `SaveChangesAsync`). There are no repositories over aggregates. Handlers query and add through `Set<T>()`.
- Mapping lives in one `IEntityTypeConfiguration` per type under [`Persistence/Configurations/<Context>`](../../src/backend/DomusMind.Infrastructure/Persistence/Configurations), applied from the assembly. Tables and columns use snake_case. Strongly typed IDs and value objects are stored through value conversions, and children are owned or mapped inside their aggregate's configuration.
- Reads use `AsNoTracking()` and project straight into response types. No separate read-model store exists.
- Migrations live in [`Persistence/Migrations`](../../src/backend/DomusMind.Infrastructure/Persistence/Migrations) and are applied at application startup (see [Deployment View](07-deployment-view.md)).
- `SharedList.Version` is an optimistic concurrency token. Each list mutation increments it, so concurrent writes from separate `DbContext` instances cannot silently overwrite a committed list change. Other aggregates remain last-writer-wins.

### Evidence

[`DomusMindDbContext.cs`](../../src/backend/DomusMind.Infrastructure/Persistence/DomusMindDbContext.cs), [`IDomusMindDbContext.cs`](../../src/backend/DomusMind.Application/Abstractions/Persistence/IDomusMindDbContext.cs).

## Domain Events and the Event Log

### Scope

All command handlers that change an aggregate. Recorded in [ADR-0008](../adr/0008-collaborate-across-modules-through-persisted-domain-events.md). The runtime sequence is shown in the [Runtime View](06-runtime-view.md).

### Mechanism

- Domain events implement `IDomainEvent` (`OccurredAtUtc`) and are buffered on the aggregate root.
- After changing an aggregate root, its handler passes that root to `IEventLogWriter.WriteAsync` and clears its events when the call returns. `EventLogWriter` adds one `event_log` row per event and calls `SaveChangesAsync`. With the production relational provider, it holds a transaction open while dispatching the saved events, allowing reaction handlers to save their aggregates and event rows in the same transaction. A failed reaction rolls the entire command back. Handlers do not save aggregate state before writing its events.
- Each event-log row records the originating aggregate type and GUID, the module derived from the aggregate namespace, the event's schema version (currently 1 by default), and the serialized payload. When a W3C `Activity.Current` exists, its trace ID and span ID supply correlation and causation IDs; those columns remain null without a W3C activity. The log is append-only by convention: the application does not update or delete entries, but the database does not prevent direct updates or deletes.
- `IDomainEventDispatcher` resolves `IDomainEventHandler<T>` implementations from DI after the writer saves event rows. `CreateShoppingListFromMealPlanEventHandler` is the first subscriber: it reads the referenced meal plan and recipes, consolidates ingredients and creates a Lists-owned `SharedList`. The request event supplies a stable list id; repeated delivery for that id reuses the existing list. Other event types are still audit-only. The event log remains append-only by application convention, not by database constraint.

### Evidence

[`AggregateRoot.cs`](../../src/backend/DomusMind.Domain/Abstractions/AggregateRoot.cs), [`EventLogWriter.cs`](../../src/backend/DomusMind.Infrastructure/Events/EventLogWriter.cs), [`EventLogEntryConfiguration.cs`](../../src/backend/DomusMind.Infrastructure/Persistence/Configurations/EventLog/EventLogEntryConfiguration.cs), [`DomainEventDispatcher.cs`](../../src/backend/DomusMind.Infrastructure/Messaging/DomainEventDispatcher.cs).

## Identifiers

### Scope

All aggregate and entity identities. Recorded in [ADR-0010](../adr/0010-use-guid-backed-strongly-typed-identifiers.md), which supersedes the never-implemented ULID rule of [ADR-0009](../adr/0009-use-ulid-based-strongly-typed-identifiers.md).

### Mechanism

- Each aggregate has its own strongly typed ID, a `readonly record struct` such as `FamilyId(Guid Value)` with `New()` and `From(...)`. IDs of different types cannot be mixed up at compile time.
- The format is `Guid`. `New()` calls `Guid.NewGuid()`, PostgreSQL stores the value as `uuid` through EF value conversions, Contracts type the IDs as `Guid`, and routes constrain IDs with `{id:guid}`.
- Most create commands generate the ID on the server. The Meal Planning create commands (`CreateMealPlan`, `CreateRecipe`, `CreateWeeklyTemplate`, `CopyMealPlanFromPreviousWeek`) take a GUID generated by the web app.
- IDs are immutable and never encode mutable data. They are part of the long-lived data and API contract.

### Evidence

[`FamilyId.cs`](../../src/backend/DomusMind.Domain/Family/FamilyId.cs), [`FamilyConfiguration.cs`](../../src/backend/DomusMind.Infrastructure/Persistence/Configurations/Family/FamilyConfiguration.cs).

## MCP Capability Boundary

### Scope

The remote MCP endpoint, its OAuth boundary, and every MCP tool exposed by the
application.

### Mechanism

- `DomusMind.Mcp` is a protocol adapter hosted by `DomusMind.Api`; it does not
  access EF Core, domain entities, or authentication persistence directly.
- Tools call the existing internal query/command dispatcher and return explicit
  MCP output records. A capability is registered only when its configuration flag,
  MCP OAuth, and resource authorization are enabled.
- The OAuth server issues resource-bound tokens with separate read/write scopes.
  Each request resolves the trusted `AuthUser`, selected household claim and
  current `FamilyAuthorizationService` decision again; a grant does not freeze
  household membership or permissions.
- Origin validation, rate limiting, token validation, current domain authorization,
  write confirmation and audit events are separate controls. The endpoint can be
  exposed over a LAN or reverse proxy without making the network itself a trust
  boundary.

### Evidence

[`DomusMindMcpServiceCollectionExtensions.cs`](../../src/backend/DomusMind.Mcp/DependencyInjection/DomusMindMcpServiceCollectionExtensions.cs), [`McpOAuthController.cs`](../../src/backend/DomusMind.Api/Controllers/McpOAuthController.cs), [`McpOAuthResourceAuthorizationMiddleware.cs`](../../src/backend/DomusMind.Mcp/DependencyInjection/McpOAuthResourceAuthorizationMiddleware.cs), [`DomusMindReadOnlyTools.cs`](../../src/backend/DomusMind.Mcp/Tools/DomusMindReadOnlyTools.cs), [`DomusMindConfirmedWriteTools.cs`](../../src/backend/DomusMind.Mcp/Tools/DomusMindConfirmedWriteTools.cs).
<!-- pdac:cite id="FR-MCP-EXPOSE-HOUSEHOLD-CAPABILITIES" digest="sha256:4144d2db3a380895c326cfe48c4c564e3c0907f54b55b54a9662851e6f781419" -->
<!-- pdac:cite id="QR-MCP-AUTHORIZATION-AND-PRIVACY" digest="sha256:e501a4b762adffa8e9f433e0985699fb4be337682aa503ba15ea2667ba8bfd54" -->
<!-- pdac:cite id="QR-MCP-SAFE-AI-OPERATIONS" digest="sha256:e71232709179f2a5f8e064181ef34a551779a1386d1b4410e703b18ac01b67f3" -->

## Authentication, Authorization and Identity Separation

### Scope

Every API request. Recorded in [ADR-0002](../adr/0002-keep-authentication-local-and-separate-from-member-identity.md).

### Mechanism

- **Authentication** is local to the monolith. `AuthUser` records in Infrastructure store the email and a PBKDF2 password hash. Login issues a JWT bearer access token signed with a symmetric key (`Jwt:SigningKey`, 60-minute default lifetime) and a refresh token stored server-side, which is rotated on each refresh, with the old token revoked. `[Authorize]` is declared per controller; there is no fallback policy. The anonymous endpoints are auth health, login, refresh and logout, setup, the language catalog and `GET /api/system/ping`, whose controller carries no `[Authorize]`. The registration route returns a fixed 403 code and does not dispatch account creation.
- **Identity separation.** The authentication `User` is distinct from the domain `Member`. A member may be linked to an `AuthUserId`, and the `user_family_access` table grants a user access to a family. No auth framework type reaches `DomusMind.Domain`. `ICurrentUser` hands the application only the user's ID, email and roles from the token claims.
- **Authorization is family-scoped and enforced in handlers.** Every family-scoped handler calls `IFamilyAuthorizationService.CanAccessFamilyAsync(userId, familyId)` before it acts and throws the context's `AccessDenied` code if the check fails. Handlers then apply the context's role rules themselves, for example manager-only member administration. The household is the isolation boundary for all data.
<!-- pdac:cite id="CON-PRODUCT-HOUSEHOLD-FIRST" digest="sha256:9ffd7fd5d31817890e9263cea8286b25102bd41092769a0cfe3e0765792808b3" -->
- **First-run bootstrap.** A `system_initialization` record gates the anonymous setup endpoint, which can succeed only once. An optional configuration-driven bootstrap admin is disabled by default and does nothing once the system is initialized.

### Evidence

[`AuthInfrastructureExtensions.cs`](../../src/backend/DomusMind.Infrastructure/Auth/AuthInfrastructureExtensions.cs), [`FamilyAuthorizationService.cs`](../../src/backend/DomusMind.Infrastructure/Auth/FamilyAuthorizationService.cs), [`RefreshTokenStore.cs`](../../src/backend/DomusMind.Infrastructure/Auth/RefreshTokenStore.cs), [`AuthSeedService.cs`](../../src/backend/DomusMind.Infrastructure/Auth/AuthSeedService.cs). Every handler performs the family check except the auth, setup and language handlers and the two that resolve or create the caller's own family.

## API Conventions and Error Model

### Scope

The REST surface of `DomusMind.Api`.

### Mechanism

- Routes are `api/<plural-resource>` and are nested under `families/{familyId}` or `members/{memberId}` only when ownership is explicit. Queries use `GET` and commands use `POST`, `PUT`, `PATCH` or `DELETE`. Swagger (Swashbuckle) documents every endpoint with a bearer security scheme and is enabled in all environments.
- **Errors do not use RFC 7807 problem details.** Each context defines one exception type with an error-code enum, for example `FamilyException` with `FamilyErrorCode`. Each controller maps codes to statuses: invalid input becomes 400, access denied 403, not found 404, and duplicates or invalid state 409. EF concurrency failures also return 409 with code `concurrency_conflict` so the client can reload the current list. Calendar also uses 422, 502 and 503. Most error bodies are `{ "error": "<message>" }`, setup returns `{ "code", "message" }`, and other unhandled exceptions return 500 with `{ "code", "message", "traceId" }`. Only model-binding failures produce ASP.NET's default `ValidationProblemDetails`. `DomusMind.Contracts` defines no shared error model.

### Evidence

[`Program.cs`](../../src/backend/DomusMind.Api/Program.cs), [`OpenApiAuthExtensions.cs`](../../src/backend/DomusMind.Api/OpenApi/OpenApiAuthExtensions.cs), [`Api/Controllers`](../../src/backend/DomusMind.Api/Controllers).

## Validation

### Scope

All commands.

### Mechanism

Validation has three layers: model binding under `[ApiController]`, shape checks at the start of each handler (which throw the context's `InvalidInput` code), and invariants in domain factories and aggregate methods. The `IValidator<T>` and `ValidationResult` abstractions exist in [`Application/Abstractions/Validation`](../../src/backend/DomusMind.Application/Abstractions/Validation), but nothing implements or calls them. There are no separate validator classes in the slices.

### Evidence

[`CreateFamilyCommandHandler.cs`](../../src/backend/DomusMind.Application/Features/Family/CreateFamily/CreateFamilyCommandHandler.cs).

## Time and Dates

### Scope

Domain events, audit fields, scheduling and expiry.

### Mechanism

Instants are UTC `DateTime` values and the property names end in `Utc`. Calendar dates and times of day travel as ISO strings (`yyyy-MM-dd`, `HH:mm`), and the internal `TemporalParser` in [`Application/Temporal`](../../src/backend/DomusMind.Application/Temporal) parses and round-trips them. `RepeatExpansion` expands recurrences for Calendar, Family and Tasks reads. Display formatting is left to the client. There is no clock abstraction: domain, application and infrastructure code read `DateTime.UtcNow` directly, so time-dependent behavior cannot be controlled in tests.

## Localization

### Scope

Web app text and household language preference.

### Mechanism

Interface text is localized in the client with `react-i18next`. Locale bundles live in [`src/web/app/src/i18n/locales`](../../src/web/app/src/i18n/locales) (en, de, es, fr, it, ja, zh). The server owns the `supported_languages` catalog, which `LanguageSeedService` seeds at startup and `GET /api/languages` serves anonymously. It also validates a family's primary language against that catalog. API error messages are English and are not localized.

## Configuration and Secrets

### Scope

Every runtime environment.

### Mechanism

Standard ASP.NET Core configuration with sections `ConnectionStrings:domusmind`, `Jwt`, `BootstrapAdmin`, `MicrosoftGraph` and `ExternalCalendarRefresh` (defaults in [`appsettings.json`](../../src/backend/DomusMind.Api/appsettings.json)). Options are bound and validated before database migrations. A missing JWT signing key or one under 32 characters, an enabled bootstrap admin without credentials, or a partially configured Outlook integration with no valid 32-byte Base64 encryption key and exact callback allow-list stops the application from starting. The Outlook callback URI must be HTTPS (loopback HTTP is accepted for development) and match the configured callback exactly. In the self-hosted stack, values come from `.env` through `Section__Key` environment variables. In development, Aspire injects the connection string and user secrets supply the rest. Secrets are never committed.

OAuth state is a cryptographically random opaque value. The API persists its hash with the initiating user, family, member, exact redirect URI, encrypted PKCE verifier and ten-minute expiry. It atomically consumes this record before exchanging the authorization code, so a callback cannot be replayed or moved to another signed-in user/member. PKCE uses S256. Serialized MSAL cache data and cached access tokens use versioned AES-GCM envelopes with the configured 256-bit key. The OAuth verifier uses the same authenticated encryption while pending.

Only the delegated `Calendars.Read` Graph permission is accepted; write or other Graph scopes are rejected.
<!-- pdac:cite id="CON-CALENDAR-OUTLOOK-PULL-ONLY" digest="sha256:a631bcb19c09716b7cbee7b25563b55eec7ca4287de67c84cb1081144d29deb9" -->

Inbox interpretation and explicit Chats requests use one household provider route with one to three ordered hosted or local targets. Target configuration is stored by household; saved credentials are encrypted with an ASP.NET Core Data Protection protector and are never returned by the route query. Only household managers can replace the route. Retryable provider availability or capability failures advance to the next target, and the route reports the target that handled a request and whether fallback occurred. Ordinary Chat messages are not sent to a provider. In the Compose deployment, a separate persistent volume retains the Data Protection key ring so protected credentials remain readable after container restarts. <!-- pdac:cite id="FR-ASSISTANT-CONFIGURE-PROVIDERS" digest="sha256:6f46b897ec17ba34fa6027cdfa95a01a41d176d06edb4e69daced913c924bdc8" -->

Chat assistant messages persist provider name, hosting and fallback status. An Inbox item created from a household Chat action retains the source Chat message id and the same provider metadata, allowing the member to inspect where the proposal originated. Private-thread action text is not copied to Inbox. <!-- pdac:cite id="QR-ASSISTANT-PROVIDER-PRIVACY" digest="sha256:769c170bfea0d620610f7d331581c0c5c7685f962bcaba4060442dba5a2eb4b2" -->

Calendar subscription URLs are 256-bit random bearer secrets. Persistence contains only a SHA-256 verifier; the URL is returned only on creation, the feed route is public by design, and success responses disable HTTP caching. The route template prevents request telemetry from needing a raw token value. The Calendar aggregate records successful access time and count alongside its append-only domain events.
<!-- pdac:cite id="QR-CALENDAR-SUBSCRIPTION-SECURITY" digest="sha256:e1d9579e065244b2ee489c776fe6a3cf2ffd3c586666b7f2b9127101d64bd62f" -->
<!-- pdac:cite id="BR-CALENDAR-SUBSCRIPTION-ACCESS" digest="sha256:f23e6df00c9fa568487a80d9a9aabcbb42cad4892c2307a8925fe1ee4a786da3" -->

The first migration under this policy clears legacy token-cache and access-token values that were previously stored without authenticated encryption. It retains calendar connections, feeds and imported entries. Members must authorize the same Microsoft account again; the connect handler replaces tokens on the existing connection. Changing the key later makes current caches unreadable and requires the same reconnect.
