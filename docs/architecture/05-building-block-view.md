---
title: Building Block View
arc42-section: "05"
description: Static decomposition of DomusMind into deployable parts, backend projects and bounded-context modules, with their responsibilities and dependency direction.
---

# Building Block View

## Whitebox Overall System

### Overview

DomusMind is one backend process, one relational database, a browser front end, and an MCP protocol endpoint for remote AI clients. The public site is a separate static marketing site with no runtime dependency on the backend. The AppHost composes the backend, database, configured text interpreter and web app for local development only.

```mermaid
flowchart LR
    person([Household member])
    visitor([Site visitor])
    aiClient([Remote MCP client])
    msgraph[(Microsoft Graph)]
    interpreter["Configured text interpreter<br/>Ollama or OpenAI-compatible"]

    subgraph domusmind [DomusMind]
        web["Web app<br/>React + Vite SPA"]
        api["DomusMind API<br/>ASP.NET Core modular monolith"]
        mcp["DomusMind.Mcp<br/>in-process SDK adapter"]
        db[("DomusMind database<br/>PostgreSQL")]
        apphost["AppHost<br/>.NET Aspire, development only"]
    end

    site["Public site<br/>Astro static site"]

    person --> web
    visitor --> site
    web -- "HTTPS/JSON, JWT bearer" --> api
    aiClient -- "MCP Streamable HTTP /mcp" --> mcp
    mcp --> api
    api -- "EF Core / Npgsql" --> db
    api -- "delegated OAuth, delta queries" --> msgraph
    api -- "structured interpretation" --> interpreter
    apphost -. "starts and wires" .-> api
    apphost -. "starts and wires" .-> web
    apphost -. "provisions" .-> db
    apphost -. "provisions local mode" .-> interpreter
```

### Decomposition Rationale

The backend is a single deployable modular monolith rather than a set of services, see [ADR-0004](../adr/0004-build-a-domain-centric-modular-monolith.md). The web app is built separately but, in the published container image, is served as static files by the API process, so production has one application container plus the database (topology in [section 07](07-deployment-view.md)). The public site is decoupled so it can be deployed and changed independently of the product.

### Contained Building Blocks

| Building block | Responsibility | Interfaces | Source location |
| --- | --- | --- | --- |
| Web app | Household-facing single-page application: Agenda, Chats, Inbox, Lists, Areas, Meal Planning, Settings; holds the session tokens client-side | Consumes the REST API; browser routes | [`src/web/app`](../../src/web/app) |
| DomusMind API | Product composition root: authentication, authorization, commands, queries, domain model, persistence, configured Inbox interpreter and Chats assistant, external calendar ingestion and its background worker | REST API documented with Swagger ([ADR-0005](../adr/0005-expose-a-rest-api-through-aspnet-core-controllers.md)); hosts MCP endpoint; serves web bundle in production | [`src/backend/DomusMind.Api`](../../src/backend/DomusMind.Api) |
| DomusMind.Mcp | Thin MCP protocol adapter; maps Streamable HTTP, Origin checks, request identity and rate limiting; registers the configuration-gated household tool catalog | `/mcp` through the official .NET MCP SDK; tools map to explicit application queries/commands and output models, never EF Core or domain entities ([ADR-0011](../adr/0011-expose-mcp-through-an-in-process-sdk-endpoint.md), [ADR-0012](../adr/0012-protect-mcp-with-in-process-openiddict.md)) | [`src/backend/DomusMind.Mcp`](../../src/backend/DomusMind.Mcp) |
| Configured language-model providers | Inbox interpretation and explicitly invoked Chats answers or action proposals; each household can order one to three hosted or local targets, with a deployment default for existing households | Ollama local API or configured OpenAI-compatible endpoint; Infrastructure routes requests and protects saved credentials | Infrastructure adapters and `assistant_provider_routes` persistence |
| DomusMind database | Operational state of every aggregate, authentication records, user-to-household access grants and the append-only event log, in one schema | PostgreSQL connection string `domusmind` | EF Core migrations in [`DomusMind.Infrastructure/Persistence`](../../src/backend/DomusMind.Infrastructure/Persistence) |
| Public site | Static product and marketing pages | Static hosting only; no API calls | [`src/web/public`](../../src/web/public) |
| AppHost | Local orchestration: PostgreSQL with pgAdmin, the API and the Vite dev server, wired by references | .NET Aspire app model | [`src/backend/DomusMind.AppHost`](../../src/backend/DomusMind.AppHost) |

### Important Interfaces

- **Web app to API**: JSON over HTTPS under `/api`, authenticated with a bearer access token issued by the API itself ([ADR-0002](../adr/0002-keep-authentication-local-and-separate-from-member-identity.md)). The web app keeps hand-written typed wrappers under [`src/web/app/src/api`](../../src/web/app/src/api); the OpenAPI document is the contract.
- **API to Microsoft Graph**: outbound only, delegated per connected member, read-only calendar scope ([ADR-0003](../adr/0003-use-delegated-graph-auth-for-outlook-calendar-ingestion.md)). The external interface itself is owned by [section 03](03-context-and-scope.md).
- **Remote MCP client to API host**: MCP Streamable HTTP at `/mcp`, implemented by the SDK-owned endpoint. A present Origin must match the configured origin allowlist; missing Origin remains valid for non-browser clients. OAuth middleware validates resource, scope and token state before tools resolve the current household/member through existing application authorization. This transport check remains separate from Host/forwarded-host validation and domain authorization ([ADR-0011](../adr/0011-expose-mcp-through-an-in-process-sdk-endpoint.md), [ADR-0012](../adr/0012-protect-mcp-with-in-process-openiddict.md)).
  <!-- pdac:cite id="QR-MCP-AUTHORIZATION-AND-PRIVACY" digest="sha256:e501a4b762adffa8e9f433e0985699fb4be337682aa503ba15ea2667ba8bfd54" -->
  <!-- pdac:cite id="QR-MCP-SAFE-AI-OPERATIONS" digest="sha256:e71232709179f2a5f8e064181ef34a551779a1386d1b4410e703b18ac01b67f3" -->
- **API to assistant provider**: Inbox text and explicitly invoked Chat requests are routed through the household's ordered provider targets. The API protects saved credentials with ASP.NET Core Data Protection, and the web surfaces disclose target hosting and fallback. <!-- pdac:cite id="FR-ASSISTANT-CONFIGURE-PROVIDERS" digest="sha256:6f46b897ec17ba34fa6027cdfa95a01a41d176d06edb4e69daced913c924bdc8" -->

## Level 2

### Whitebox: DomusMind API

The API container is split into six projects with a strict inward dependency direction. The domain project references nothing; every other project depends on it directly or transitively.

```mermaid
flowchart TB
    Api["DomusMind.Api<br/>controllers, host composition and Swagger wiring"]
    Mcp["DomusMind.Mcp<br/>SDK transport and Origin guard"]
    Infra["DomusMind.Infrastructure<br/>DbContext, migrations, dispatchers, event log, auth, Graph client, background worker"]
    App["DomusMind.Application<br/>slices: commands, queries, handlers; ports"]
    Contracts["DomusMind.Contracts<br/>request and response models"]
    Domain["DomusMind.Domain<br/>aggregates, value objects, domain events"]

    Api --> App
    Api --> Contracts
    Api --> Infra
    Api --> Mcp
    Mcp --> App
    Mcp --> Contracts
    Infra --> App
    Infra --> Domain
    Infra --> Contracts
    App --> Domain
    App --> Contracts
    Contracts -.-> Domain
```

| Building block | Responsibility | Interfaces |
| --- | --- | --- |
| `DomusMind.Api` | REST controller adapter and composition root for DI, JWT bearer authentication, Swagger, MCP route composition and the SPA fallback | Uses `ICommandDispatcher` and `IQueryDispatcher`; `ListChangeNotifier` fans out in-process invalidation notices |
| `DomusMind.Mcp` | SDK-owned Streamable HTTP adapter, Origin allowlist/rate-limit middleware and configuration-gated semantic tool catalog; it does not own domain behavior or persistence | Hosted by `DomusMind.Api`; tools dispatch through application-owned operations |
| `DomusMind.Application` | One vertical slice per capability; defines the ports it needs (messaging contracts, `IDomusMindDbContext`, `IEventLogWriter`, security and integration abstractions) | Mediator contracts of [ADR-0001](../adr/0001-use-an-internal-application-mediator.md); uses EF Core directly through `IDomusMindDbContext` ([ADR-0007](../adr/0007-use-ef-core-directly-without-generic-repositories.md)) |
| `DomusMind.Contracts` | Explicit API request and response models, grouped by module; handlers return them and controllers serialize them, so domain types never cross the HTTP boundary ([ADR-0006](../adr/0006-map-explicitly-without-automapper.md)) | Plain records |
| `DomusMind.Domain` | Framework-free business model: aggregates, entities, value objects, strongly typed identifiers (GUID-backed record structs, [ADR-0010](../adr/0010-use-guid-backed-strongly-typed-identifiers.md)) and domain events | `AggregateRoot` raises `IDomainEvent`s; no outbound dependencies |
| `DomusMind.Infrastructure` | Implements the ports: PostgreSQL `DbContext` and mappings, reflection-based dispatchers, event log writer, local authentication services, Microsoft Graph auth and calendar client, the external calendar refresh worker | Registered by `AddInfrastructure` and the auth extensions in `Program.cs` |

The dashed edge is a project reference from `DomusMind.Contracts` to `DomusMind.Domain` that no contract type uses; contracts carry identifiers as primitives.

Platform slices that are not bounded contexts also live in the application layer: `Auth` (sign-in, tokens, password change), `Setup` (first-run system initialization) and `Languages` (supported UI languages).

## Level 3

### Whitebox: Bounded-context modules

Each bounded context is a module that appears with the same name in `Domain`, `Application/Features`, `Contracts` and, through controllers, in `Api`. The module boundaries follow the product's separation of time, execution, ownership and capture.

<!-- pdac:cite id="CON-PRODUCT-SEPARATE-AXES" digest="sha256:740fa2cc41d90ec6afb099c5f97fa44e9092af8d83cd68291f807262387a44b0" -->

```mermaid
flowchart TB
    Family["Family<br/>Family aggregate"]
    Resp["Responsibilities<br/>ResponsibilityDomain"]
    Cal["Calendar<br/>CalendarEvent, ExternalCalendarConnection"]
    Tasks["Tasks<br/>HouseholdTask, Routine"]
    Lists["Lists<br/>SharedList"]
    Meals["MealPlanning<br/>MealPlan, Recipe, WeeklyTemplate"]
    Chats["Chats<br/>ChatThread, ChatMessage"]

    Resp --> Family
    Cal --> Family
    Tasks --> Family
    Lists --> Family
    Meals --> Family
    Chats --> Family
    Cal --> Resp
    Tasks --> Resp
    Lists --> Resp
```

Arrows are domain-level references and point at the module whose identifier type is used. In the domain project, modules reference each other only through strongly typed identifiers (`FamilyId`, `MemberId`, `ResponsibilityDomainId`); no aggregate holds or changes another module's aggregate. References to Calendar, Lists and Meal Planning entities from other modules (a list linked to a plan, a shopping list linked to a meal plan) are stored as untyped link fields, so these modules have no domain-level dependency on each other. Each command handler changes one aggregate and cross-module reactions go through domain events ([ADR-0008](../adr/0008-collaborate-across-modules-through-persisted-domain-events.md)). The shopping-list derivation is the first runtime reaction; [section 06](06-runtime-view.md) describes it.

| Module | Architectural responsibility | Aggregate roots | Source location |
| --- | --- | --- | --- |
| Family | Upstream identity provider: the household and its members (adults, children and pets are member roles; there are no separate dependent, pet or relationship entities); issues the identifiers every other module uses. A member optionally holds the id of a sign-in account, which stays a separate concept from the member | `Family` | [`Domain/Family`](../../src/backend/DomusMind.Domain/Family), [`Features/Family`](../../src/backend/DomusMind.Application/Features/Family) |
| Responsibilities | Areas of accountability and their owner and support assignments; referenced as optional context by Calendar, Tasks and Lists | `ResponsibilityDomain` | [`Domain/Responsibilities`](../../src/backend/DomusMind.Domain/Responsibilities), [`Features/Responsibilities`](../../src/backend/DomusMind.Application/Features/Responsibilities) |
| Calendar | Native plans with schedules, participants and reminders; member-scoped external calendar connections whose imported entries remain separate; private, revocable subscriptions for read-only ICS sharing | `CalendarEvent`, `ExternalCalendarConnection`, `CalendarSubscription` | [`Domain/Calendar`](../../src/backend/DomusMind.Domain/Calendar), [`Features/Calendar`](../../src/backend/DomusMind.Application/Features/Calendar) |
| Tasks | Structured execution: tasks with a lifecycle and assignee, and routines that recur | `HouseholdTask`, `Routine` | [`Domain/Tasks`](../../src/backend/DomusMind.Domain/Tasks), [`Features/Tasks`](../../src/backend/DomusMind.Application/Features/Tasks) |
| Lists | Reusable capture containers and their items, including optional temporal fields that make items eligible for Agenda projection | `SharedList` | [`Domain/Lists`](../../src/backend/DomusMind.Domain/Lists), [`Features/Lists`](../../src/backend/DomusMind.Application/Features/Lists) |
| MealPlanning | Weekly meal plans and slots, the recipe library and weekly templates; requests shopping lists that then belong to Lists | `MealPlan`, `Recipe`, `WeeklyTemplate` | [`Domain/MealPlanning`](../../src/backend/DomusMind.Domain/MealPlanning), [`Features/MealPlanning`](../../src/backend/DomusMind.Application/Features/MealPlanning) |
| Chats | Household and participant-scoped conversations, persistent messages, authorized assistant answers and review-first action proposals | `ChatThread`, `ChatMessage` | [`Domain/Chats`](../../src/backend/DomusMind.Domain/Chats), [`Features/Chats`](../../src/backend/DomusMind.Application/Features/Chats) |

Chats emits an assistant-proposal event for complete household-thread actions; the Inbox reaction owns creation of the review item, so approval still reaches Calendar or Lists through their normal commands ([ADR-0008](../adr/0008-collaborate-across-modules-through-persisted-domain-events.md)). <!-- pdac:cite id="FR-CHAT-ASK-ASSISTANT" digest="sha256:af9ab2889fe4bb5b9168f43d0725874432354e723000b96ae0d732fd8ffc597b" -->

The product responsibility of each module is owned by its bounded-context artifact; the table above only states how the code realizes it.

<!-- pdac:cite id="BC-FAMILY" digest="sha256:3bf7d1e482866302ac3725ac77eed6a5f37cebf2ba60a99323a37194c8f187ae" -->
<!-- pdac:cite id="BC-RESPONSIBILITIES" digest="sha256:288de55e6b2023b73e2a4c9992f9390250c4a7690500cd4d6a207c432f324cc5" -->
<!-- pdac:cite id="BC-CALENDAR" digest="sha256:001862e5b66de444fc8d524e4bd63d39418293fdb6ae558c1c7bcdfac68cb424" -->
<!-- pdac:cite id="BC-TASKS" digest="sha256:7a1a64e2267e7795b9766611ab9d65af92e80600a128617a728d4bff899a032d" -->
<!-- pdac:cite id="BC-LISTS" digest="sha256:ebe914e9acf2be4ff0b5cd2bea8fbc7dd9e63713e3f6dea5e2b600a05ea7be76" -->
<!-- pdac:cite id="BC-MEAL-PLANNING" digest="sha256:3e2d211a42325e9e719480512210f6ec9c5255f4fa647518cae3598e2bd6e835" -->
<!-- pdac:cite id="BC-CHATS" digest="sha256:11b1dbbc66eb13111c05c9123eaa642b4049468bd2d40b04fa86800e8d706da5" -->

Cross-module read models are not owned by any single module. The Agenda week grid and household timeline queries live under `Features/Family` and the member agenda under `Features/Calendar`, and each reads the aggregates of several modules directly through `IDomusMindDbContext` (see [section 06](06-runtime-view.md)).

### Whitebox: Vertical slice

A capability is one folder, `Features/<Module>/<Capability>`, named in the ubiquitous language (for example `Features/Calendar/ScheduleEvent`, `Features/MealPlanning/RequestShoppingList`). A slice contains only what it needs:

| Element | Responsibility |
| --- | --- |
| `<Capability>Command` or `<Capability>Query` | Immutable record implementing `ICommand<TResponse>` or `IQuery<TResponse>`, carrying the requesting user's id |
| `<Capability>CommandHandler` or `<Capability>QueryHandler` | Authorizes access to the household, loads or creates one aggregate, invokes domain behaviour, persists and writes the raised events to the event log, and maps the result to a `Contracts` response; queries project with `AsNoTracking()` |
| Response model | In `DomusMind.Contracts/<Module>`, not in the slice folder |
| HTTP endpoint | An action on a module controller in `DomusMind.Api/Controllers`, not a per-slice endpoint file |

Slices do not call other handlers, and there is no shared service layer between them. The `IValidator<T>` contract exists in the application layer but has no implementations; input validation currently happens inside handlers and value-object factories. The coding conventions that apply across slices are owned by [section 08](08-crosscutting-concepts.md).
