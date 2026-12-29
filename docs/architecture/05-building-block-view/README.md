---
title: Building Block View
arc42-section: "05"
description: Static decomposition of DomusMind into deployable parts, backend projects and bounded-context modules, with their responsibilities and dependency direction.
---

# Building Block View

## Whitebox Overall System

### Overview

DomusMind is one backend process, one relational database and two browser front ends. The household-facing web app calls the REST API; configured external clients can use the separate in-process MCP endpoint. The public site is a separate static marketing site with no runtime dependency on the backend. The AppHost composes the backend, database, configured text interpreter and web app for local development only. The overview diagram focuses on the household web path and omits the optional MCP client.

![DomusMind building blocks](./diagrams/domusmind-building-blocks.png)
<!-- diagram-source: ./diagrams/domusmind-building-blocks.mmd sha256:d2b8d2555593be5d2152101a5a4b7f158651835d7bbaff94326e014ed3c1521e png-sha256:950bf9a2463163b3fa5b68064457ea16480cae7b88dcfa75ce2e773a4ec5fd70 -->

### Decomposition Rationale

The backend is a single deployable modular monolith rather than a set of services, see [ADR-0004](../09-architecture-decisions/ADR-0004-build-a-domain-centric-modular-monolith.md). The web app is built separately but, in the published container image, is served as static files by the API process, so production has one application container plus the database (topology in [section 07](../07-deployment-view/README.md)). The public site is decoupled so it can be deployed and changed independently of the product.

### Contained Building Blocks

| Building block | Responsibility | Interfaces | Source location |
| --- | --- | --- | --- |
| Web app | Household-facing single-page application: Agenda, Chats, Agents, Lists, Areas, Meal Planning and Settings; holds the session tokens client-side | Consumes the REST API; browser routes | [`src/web/app`](../../../src/web/app) |
| DomusMind API | All product behaviour: authentication, authorization, commands, queries, domain model, persistence, agent requests and model routing, external calendar ingestion and its background worker | REST API documented with Swagger ([ADR-0005](../09-architecture-decisions/ADR-0005-expose-a-rest-api-through-aspnet-core-controllers.md)); serves the web app bundle in production | [`src/backend`](../../../src/backend) |
| DomusMind.Mcp | In-process Streamable HTTP protocol adapter; checks the named-agent agenda scope and delegates reads to Application | `/mcp` through the official .NET MCP SDK ([ADR-0011](../09-architecture-decisions/ADR-0011-expose-mcp-through-an-in-process-sdk-endpoint.md)) | [`src/backend/DomusMind.Mcp`](../../../src/backend/DomusMind.Mcp) |
| Configured language-model providers | Assistant replies and supported interpretation paths; each household can order one to three hosted or local targets, with a deployment default for existing households | Ollama local API or configured OpenAI-compatible endpoint; Infrastructure routes requests and protects saved credentials | Infrastructure adapters and `assistant_provider_routes` persistence |
| DomusMind database | Operational state of every aggregate, authentication records, user-to-household access grants and the append-only event log, in one schema | PostgreSQL connection string `domusmind` | EF Core migrations in [`DomusMind.Infrastructure/Persistence`](../../../src/backend/DomusMind.Infrastructure/Persistence) |
| Public site | Static product and marketing pages | Static hosting only; no API calls | [`src/web/public`](../../../src/web/public) |
| AppHost | Local orchestration: PostgreSQL with pgAdmin, the API and the Vite dev server, wired by references | .NET Aspire app model | [`src/backend/DomusMind.AppHost`](../../../src/backend/DomusMind.AppHost) |

### Important Interfaces

- **Web app to API**: JSON over HTTPS under `/api`, authenticated with a bearer access token issued by the API itself ([ADR-0002](../09-architecture-decisions/ADR-0002-keep-authentication-local-and-separate-from-member-identity.md)). The web app keeps hand-written typed wrappers under [`src/web/app/src/api`](../../../src/web/app/src/api); the OpenAPI document is the contract.
- **API to Microsoft Graph**: outbound only, delegated per connected member, read-only calendar scope ([ADR-0003](../09-architecture-decisions/ADR-0003-use-delegated-graph-auth-for-outlook-calendar-ingestion.md)). The external interface itself is owned by [section 03](../03-context-and-scope/README.md).
- **Remote MCP client to API host**: `/mcp` is a separate SDK-owned protocol endpoint. The named-agent token must carry the agenda scope, exact audience and a live adult grant for the requested child; it cannot invoke broader household reads or writes.
- **API to assistant provider**: Supported assistant requests can use the household's ordered provider targets. The API protects saved credentials with ASP.NET Core Data Protection, and the web surfaces disclose target hosting and fallback. <!-- pdac:cite id="FR-ASSISTANT-CONFIGURE-PROVIDERS" digest="sha256:cbc68a46b1c8cdec569c82e15ae1ae4de01a615795e09a8f543c24e2ad215d99" -->

## Level 2

### Whitebox: DomusMind API

The API container is split into five projects with a strict inward dependency direction. The domain project references nothing; every other project depends on it directly or transitively.

![DomusMind API building blocks](./diagrams/domusmind-api-building-blocks.png)
<!-- diagram-source: ./diagrams/domusmind-api-building-blocks.mmd sha256:5a69f62d8fbcf87c288990b0368a35f706c148278dad0be3fa916e2a44ad5f15 png-sha256:4370f7262546bc2c32c9b0344ab9c3a4f6b5230fa0d124ff917c7a27f0d2d7b9 -->

| Building block | Responsibility | Interfaces |
| --- | --- | --- |
| `DomusMind.Api` | Thin HTTP adapter: controllers map requests to commands or queries, read the current user, dispatch, map application exceptions to status codes, and expose an authenticated server-sent-events stream for shared-list invalidations; composition root for DI, JWT bearer authentication, Swagger and the SPA fallback | Uses `ICommandDispatcher` and `IQueryDispatcher`; `ListChangeNotifier` fans out in-process invalidation notices |
| `DomusMind.Mcp` | In-process SDK adapter, Origin guard and scoped tool registration; no domain state or persistence ownership | Hosted by `DomusMind.Api`; dispatches through application-owned operations |
| `DomusMind.Application` | One vertical slice per capability; defines the ports it needs (messaging contracts, `IDomusMindDbContext`, `IEventLogWriter`, security and integration abstractions) | Mediator contracts of [ADR-0001](../09-architecture-decisions/ADR-0001-use-an-internal-application-mediator.md); uses EF Core directly through `IDomusMindDbContext` ([ADR-0007](../09-architecture-decisions/ADR-0007-use-ef-core-directly-without-generic-repositories.md)) |
| `DomusMind.Contracts` | Explicit API request and response models, grouped by module; handlers return them and controllers serialize them, so domain types never cross the HTTP boundary ([ADR-0006](../09-architecture-decisions/ADR-0006-map-explicitly-without-automapper.md)) | Plain records |
| `DomusMind.Domain` | Framework-free business model: aggregates, entities, value objects, strongly typed identifiers (GUID-backed record structs, [ADR-0009](../09-architecture-decisions/ADR-0009-use-guid-backed-strongly-typed-identifiers.md)) and domain events | `AggregateRoot` raises `IDomainEvent`s; no outbound dependencies |
| `DomusMind.Infrastructure` | Implements the ports: PostgreSQL `DbContext` and mappings, dispatchers that run the logging and validation chain, event log writer, local authentication services, Microsoft Graph auth and calendar client, the external calendar refresh worker | Registered by `AddInfrastructure` and the auth extensions in `Program.cs` |

The dashed edge is a project reference from `DomusMind.Contracts` to `DomusMind.Domain` that no contract type uses; contracts carry identifiers as primitives.

`Auth` (sign-in, tokens, password change) remains in the application layer. `Setup` (first-run system initialization) is `DomusMind.Modules.Setup`, with a `SetupDbContext` in schema `setup` and a `.Contracts` initialization-state port used by Auth. The first module moved out of it is `Languages`, the supported UI languages, now the assembly `DomusMind.Modules.Languages` with its public port assembly `DomusMind.Modules.Languages.Contracts` (`ISupportedLanguageReader`, `SupportedLanguageItem`, `SupportedLanguagesResponse`), its own `LanguagesDbContext` and schema `languages`, and one-file Minimal API use cases ([ADR-0023](../09-architecture-decisions/ADR-0023-own-assembly-and-schema-per-new-module.md), [ADR-0026](../09-architecture-decisions/ADR-0026-write-each-use-case-as-one-file-with-its-endpoint.md)). Family reads the catalog through the Contracts port only, and `DomusMind.Api` references the module only to compose it.

`Inbox` is in `DomusMind.Modules.Inbox`, with HTTP models and proposal ports in `DomusMind.Modules.Inbox.Contracts`, `InboxDbContext` and schema `inbox`. The core migration releases EF ownership without dropping rows; the module migration moves the two existing tables into its schema. `DomusMind.Api` still runs the module migration after core migrations. The retirement closes the HTTP routes and disables the old shared-chat proposal reaction. Rows stay in the Inbox schema.

`Family` (the household, its members and its settings) is `DomusMind.Modules.Family`, with `FamilyDbContext` in schema `family`, the `Family` and `FamilyMember` aggregate (internal; `FamilyId` and `MemberId` stay in `DomusMind.Domain` as shared identifiers, ADR-0010) and twenty-one one-file Minimal API use cases for the unchanged `/api/families` routes. Its `DomusMind.Modules.Family.Contracts` assembly holds `FamilyException`, the read port `IHouseholdReader` (members, settings and membership checks that Responsibilities, Calendar, Chats, Telegram and Auth read), `IFamilyQueries` (authorized household reads used by MCP and the assistant) and `IMemberAccessInvitations` (used by the access controller). The module also implements the household ports of Operation, Documents and Auth (`IHomeMembers`, `IDocumentFamilyMembers`, `IDocumentFamilyTimeZoneReader`, `IHouseholdManagers`). The core migration `MoveFamilyToModule` releases EF ownership without touching rows; the module migration `MoveFamilyIntoModuleSchema` moves `families` and `family_members` into the schema and its Down returns them. `FamilyEventCommitParticipant` saves the module context in the event log transaction. Authentication stays in the core: `auth_users`, `user_family_access` and the credential tables remain in `public`, and a member holds only the identifier of its sign-in account (ADR-0002).

`Tasks` (household tasks and routines) is `DomusMind.Modules.Tasks`, with `TasksDbContext` in schema `tasks`, the `HouseholdTask` and `Routine` aggregates and thirteen one-file Minimal API use cases for the unchanged `/api/tasks` and `/api/routines` routes. It checks the people of a task or routine through the port `IHouseholdReader` of `Family`, and its Area through `IResponsibilityAreaReader` of `Responsibilities`. Its `DomusMind.Modules.Tasks.Contracts` assembly holds `TasksException`, the read ports `ITaskReader` (task and routine read models with filters, ordering and limits) and `IRoutineQueries`, and the write port `ITaskCreator`. The Family timelines, weekly grid and member activity, the Telegram projections, the MCP `routines_get` tool and Inbox approval reach Tasks only through them. The core migration `MoveTasksToModule` releases EF ownership without touching rows; the module migration moves `household_tasks`, `routines` and `routine_target_members` into its schema and its Down returns them. `TasksEventCommitParticipant` saves the module context on the event-log connection and transaction. Tasks reacts to `ResponsibilityDomainArchived` by clearing the Area reference on its tasks and routines ([ADR-0008](../09-architecture-decisions/ADR-0008-collaborate-across-modules-through-persisted-domain-events.md)).

`MealPlanning` is in `DomusMind.Modules.MealPlanning`, with its HTTP models, the `ShoppingListRequested` event and the ports other modules use in `DomusMind.Modules.MealPlanning.Contracts`, `MealPlanningDbContext` and schema `mealplanning`. Its 16 use cases are one-file Minimal API endpoints on the unchanged `/api/meal-plans`, `/api/recipes` and `/api/weekly-templates` routes. The core migration releases EF ownership without dropping rows; the module migration moves the six tables (`meal_plans`, `meal_slots`, `recipes`, `ingredients`, `weekly_templates`, `meal_slot_templates`) into its schema with `ALTER TABLE ... SET SCHEMA`; the reverse migration returns them to `public`. Lists (shopping-list reaction and linked-plan week), Telegram (shared Agenda) and MCP read meal plans through `IShoppingListSourceReader`, `IMealPlanWeekReader`, `IMealPlanAgendaReader` and `IMealPlanQueries`. Meal Planning reads the item count of a derived shopping list through the Lists port `IListItemCountReader`.
`Lists` is in `DomusMind.Modules.Lists`, with HTTP models, error types and ports for other modules in `DomusMind.Modules.Lists.Contracts`, `ListsDbContext` and schema `lists`. The core migration releases EF ownership without dropping rows; the module migration moves `shared_lists` and `shared_list_items` into its schema. `DomusMind.Api` composes its 22 Minimal API routes (the former `ListsController` paths, verbs, authorization and models are unchanged) and runs the module migration after the core migrations. Calendar, Chats, Telegram, MCP, Inbox and Meal Planning reach Lists through Contracts ports (`IListWriter`, `IListQueries`, `IShoppingLists`, `IHouseholdListReader` and the narrower readers); the shopping-list reaction to a Meal Planning request is an event handler inside the module.

`Calendar` is in `DomusMind.Modules.Calendar`, with HTTP models, `CalendarException` and the ports other modules use in `DomusMind.Modules.Calendar.Contracts` (`ICalendarPlanReader`, `ICalendarExternalEntryReader`, `ICalendarWriter`, `ICalendarQueries`, `ICalendarPlanTimes`), `CalendarDbContext` and schema `calendar`. The core migration `MoveCalendarToCalendarModule` releases EF ownership without dropping rows; the module migration `MoveCalendarToCalendarSchema` moves the seven tables (`calendar_events`, `calendar_subscriptions`, `calendar_timeline_notes`, `external_calendar_connections`, `external_calendar_feeds`, `external_calendar_entries`, `external_calendar_oauth_transactions`) into its schema, and its only foreign key (feeds to connections) moves with them. `DomusMind.Api` composes its 27 use cases as Minimal API endpoints (the former `EventsController`, `MemberAgendaController`, `CalendarSubscriptionsController`, `ExternalCalendarConnectionsController` and `ExternalCalendarEntriesController` paths, verbs, authorization and models are unchanged; a test pins them) and runs the module migration after the core migrations. The Microsoft Graph adapter, the external-calendar refresh worker and its lease service, `AgendaJobSource` and the subscription ICS formatter live in the module. Family, Chats, Telegram, MCP, Inbox and Lists reach Calendar only through the Contracts ports; Calendar reads household members through `IHouseholdReader` in `DomusMind.Modules.Family.Contracts`.

`HouseholdAssets` now owns `DomusMind.Modules.HouseholdAssets`, `HouseholdAssetsDbContext` and the `householdassets` schema. Documents and Telegram read assets through `DomusMind.Modules.HouseholdAssets.Contracts.IAssetReader`. Its use-case files map the existing asset and location routes as Minimal API endpoints. The core migration retains the old tables and the module migration moves them with `ALTER TABLE ... SET SCHEMA`; the reverse migration returns them to `public`. Family and Responsibilities reference checks use a reader port implemented by Infrastructure. The asset mutation lock shares a PostgreSQL transaction between the module context and the core event log.

`Responsibilities` now owns `DomusMind.Modules.Responsibilities` (Area aggregate, value object, events, fourteen one-file use cases with their Minimal API endpoints), `ResponsibilitiesDbContext` and the `responsibilities` schema. Other modules reach it through `DomusMind.Modules.Responsibilities.Contracts`: `IResponsibilityAreaReader` (Area existence, names, assignments and active Areas for Family, Chats, Household Assets, Tasks, Lists and Calendar), `IHouseholdResponsibilityReader` (the Areas and visibility queries for the MCP tools and the assistant tool router, through the dispatcher chain), `ResponsibilitiesException` and the `ResponsibilityDomainArchived` event, to which Tasks, Lists and Calendar react. The module reads household members through `IHouseholdReader` in `DomusMind.Modules.Family.Contracts`. `ResponsibilityDomainId` stays in `DomusMind.Domain` as a shared strongly typed identifier, like `FamilyId` and `MemberId` ([ADR-0009](../09-architecture-decisions/ADR-0009-use-guid-backed-strongly-typed-identifiers.md)), so Calendar, Lists, Tasks and Household Assets keep typed optional Area links. Archiving an Area publishes `ResponsibilityDomainArchived`; Tasks reacts and clears its Task and Routine Area links in the same transaction ([ADR-0008](../09-architecture-decisions/ADR-0008-collaborate-across-modules-through-persisted-domain-events.md)). The core migration leaves `responsibility_domains` in place; the module migration moves it with `ALTER TABLE ... SET SCHEMA`, and `Down` moves it back.

`Chats` is partly moved: threads, messages and the assistant provider route are in `DomusMind.Modules.Chats` (six one-file use cases with Minimal API endpoints on the unchanged `/api/chats` paths, the assistant router, the provider adapters and route store, `ChatsDbContext` and the `chats` schema for `chat_threads`, `chat_thread_participants`, `chat_messages` and `assistant_provider_routes`). `DomusMind.Modules.Chats.Contracts` holds the assistant provider types, `IHouseholdReader` from the Family Contracts (the household roster, including the Notices recipient lookup; the assistant reads Calendar plans through the Calendar Contracts ports), `IChatSourceReader` and `IAssistantProviderRouteReader` (used by Inbox) and the `AssistantProposalRequested` event, which Inbox still reacts to ([ADR-0008](../09-architecture-decisions/ADR-0008-collaborate-across-modules-through-persisted-domain-events.md)). The Telegram feature folder (`Features/Chats/Telegram`, its Infrastructure adapters, workers, controllers and eleven control tables) is not moved yet; it uses the Contracts assistant types. The core migration `MoveChatsToModule` leaves the tables in place and the module migration moves them with `ALTER TABLE ... SET SCHEMA`.

The second module is `Operation` (`DomusMind.Modules.Operation`, schema `operation`): the node registry, capability grants, node requests, change confirmations and observations of [ADR-0019](../09-architecture-decisions/ADR-0019-reach-machines-through-an-outbound-node-program.md). Two further projects belong to it and are not modules: `DomusMind.Node.Protocol` (wire records and the closed catalogue, shared by both sides, no dependency on any other DomusMind project) and `DomusMind.Node` (the Native AOT program that runs on a machine and references no core assembly, checked by an architecture test). `DomusMind.Api` calls `AddOperationModule` and `MapOperationEndpoints`; the module serves the operator group, the agent group and, when `Operation:NodeEndpoint:Port` is set, a mutual TLS listener for the node group. See the [node program components](platform-node-components.md).

## Level 3

### Whitebox: Bounded-context modules

Each bounded context is a module that appears with the same name in `Domain`, `Application/Features`, `Contracts` and, through controllers, in `Api`. The module boundaries follow the product's separation of time, execution, ownership and capture.

<!-- pdac:cite id="CON-PRODUCT-SEPARATE-AXES" digest="sha256:f0adb53673dfbfd7051791182578f9ee2f44e0a37b7699c16258854579342a13" -->

![Bounded context modules](./diagrams/bounded-context-modules.png)
<!-- diagram-source: ./diagrams/bounded-context-modules.mmd sha256:528cf1e3f8bea9e3b81465fa9e81ffda75cfeb65b95e60ac10bfc44793782927 png-sha256:7149f0676c09cf94125f13cbcb3174ac7b8d039d8d18d564e3976fe8f2d19070 -->

Arrows are domain-level references and point at the module whose identifier type is used. In the domain project, modules reference each other only through strongly typed identifiers (`FamilyId`, `MemberId`, `ResponsibilityDomainId`); no aggregate holds or changes another module's aggregate. References to Calendar, Lists and Meal Planning entities from other modules (a list linked to a plan, a shopping list linked to a meal plan) are stored as untyped link fields, so these modules have no domain-level dependency on each other. Each command handler changes one aggregate and cross-module reactions go through domain events ([ADR-0008](../09-architecture-decisions/ADR-0008-collaborate-across-modules-through-persisted-domain-events.md)). The shopping-list derivation is the first runtime reaction; [section 06](../06-runtime-view/README.md) describes it.

| Module | Architectural responsibility | Aggregate roots | Source location |
| --- | --- | --- | --- |
| Family | Upstream identity provider: the household and its members (adults, children and pets are member roles; there are no separate dependent, pet or relationship entities); issues the identifiers every other module uses. A member optionally holds the id of a sign-in account, which stays a separate concept from the member | `Family` | [`DomusMind.Modules.Family`](../../../src/backend/DomusMind.Modules.Family) |
| Responsibilities | Areas of accountability and their owner and support assignments; referenced as optional context by Calendar, Tasks and Lists | `ResponsibilityDomain` | [`DomusMind.Modules.Responsibilities`](../../../src/backend/DomusMind.Modules.Responsibilities), [`ResponsibilityDomainId`](../../../src/backend/DomusMind.Domain/Responsibilities/ResponsibilityDomainId.cs) |
| Calendar | Native plans with schedules, participants and reminders; member-scoped external calendar connections whose imported entries remain separate; private, revocable subscriptions for read-only ICS sharing | `CalendarEvent`, `ExternalCalendarConnection`, `CalendarSubscription` | [`Modules.Calendar`](../../../src/backend/DomusMind.Modules.Calendar) |
| Tasks | Structured execution: tasks with a lifecycle and assignee, and routines that recur | `HouseholdTask`, `Routine` | [`DomusMind.Modules.Tasks`](../../../src/backend/DomusMind.Modules.Tasks) |
| Lists | Reusable capture containers and their items, including optional temporal fields that make items eligible for Agenda projection | `SharedList` | [`Modules.Lists`](../../../src/backend/DomusMind.Modules.Lists) |
| MealPlanning | Weekly meal plans and slots, the recipe library and weekly templates; requests shopping lists that then belong to Lists | `MealPlan`, `Recipe`, `WeeklyTemplate` | [`Domain`](../../../src/backend/DomusMind.Modules.MealPlanning/Domain), [`DomusMind.Modules.MealPlanning`](../../../src/backend/DomusMind.Modules.MealPlanning) |
| Chats | Household and participant-scoped conversations, persistent messages, authorized assistant answers and review-first action proposals | `ChatThread`, `ChatMessage` | [`DomusMind.Modules.Chats`](../../../src/backend/DomusMind.Modules.Chats), Telegram still in [`Features/Chats/Telegram`](../../../src/backend/DomusMind.Application/Features/Chats/Telegram) |

DomusMind publishes private Notices into the Chats module. The legacy list and message routes return only the authenticated participant’s Notices. New agent requests run through Platform. <!-- pdac:cite id="BR-CHAT-MEMBER-ACCESS" digest="sha256:df8c2e1717f2b8bfff34d56dd17fd6457390a5a94149635661183c6d2103cfae" -->

The product responsibility of each module is owned by its bounded-context artifact; the table above only states how the code realizes it.

<!-- pdac:cite id="BC-FAMILY" digest="sha256:1b48c9a4b2eba0dfb34314f7afbe1b5801e4f8c41e0ab5a586a9e7da57f7ee4f" -->
<!-- pdac:cite id="BC-RESPONSIBILITIES" digest="sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7" -->
<!-- pdac:cite id="BC-CALENDAR" digest="sha256:a365941e30ed9ca7e5a897db9bfbf057484fb0f87caa0c7a2dc4fdb1275c771f" -->
<!-- pdac:cite id="BC-TASKS" digest="sha256:30abcef1a1eaa3f38dfcb0ada4d54bb3a4f83b4b9c50f1ae3d68b0faa4f835d3" -->
<!-- pdac:cite id="BC-LISTS" digest="sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec" -->
<!-- pdac:cite id="BC-MEAL-PLANNING" digest="sha256:bb3de4faf9d7ae3434d0db4180f005236ef81bc3ab84875aaa364e97ac3e66bd" -->
<!-- pdac:cite id="BC-CHATS" digest="sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19" -->

The applied Telegram definition extends Chats product intent with transient group invocations and scoped publications. The pairing and identity foundation is implemented: authenticated management, individual proofs, an audience policy, protected Bot API reads and PostgreSQL control records. Continuous ingress, read grants, answers and publications remain pending. The [accepted Telegram architecture](telegram-components.md) assigns application slices, transport, scheduling, audience-verification and persistence ownership without adding a deployable service or changing the framework-free domain.

Cross-module read models are not owned by any single module. The Agenda week grid and household timeline queries live in the Family module (`GetWeeklyGrid`, `GetHouseholdTimeline`, `GetEnrichedTimeline`) and each reads the aggregates of several modules directly through its own `FamilyDbContext` and the Contracts ports, for example `ITaskReader`, except Calendar data, which they read through the `ICalendarPlanReader` and `ICalendarExternalEntryReader` ports in `DomusMind.Modules.Calendar.Contracts`; the member agenda is Calendar's own use case and reads Family facts through `IHouseholdReader` (see [section 06](../06-runtime-view/README.md)).

### Whitebox: Vertical slice

A capability is one folder, `Features/<Module>/<Capability>`, named in the ubiquitous language (for example `Features/Tasks/CreateTask`, `DomusMind.Modules.Family/GetWeeklyGrid.cs`). A slice contains only what it needs:

| Element | Responsibility |
| --- | --- |
| `<Capability>Command` or `<Capability>Query` | Immutable record implementing `ICommand<TResponse>` or `IQuery<TResponse>`, carrying the requesting user's id |
| `<Capability>CommandHandler` or `<Capability>QueryHandler` | Authorizes access to the household, loads or creates one aggregate, invokes domain behaviour, persists and writes the raised events to the event log, and maps the result to a `Contracts` response; queries project with `AsNoTracking()` |
| Response model | In `DomusMind.Contracts/<Module>`, not in the slice folder |
| HTTP endpoint | An action on a module controller in `DomusMind.Api/Controllers`, not a per-slice endpoint file |

Slices do not call other handlers, and there is no shared service layer between them. The `IValidator<T>` contract exists in the application layer but has no implementations; input validation currently happens inside handlers and value-object factories. The coding conventions that apply across slices are owned by [section 08](../08-crosscutting-concepts/README.md).

## Accepted platform target — issue #445

On 23 December 2026 the owner accepted DomusMind as one .NET platform ([ADR-0016](../09-architecture-decisions/ADR-0016-one-dotnet-platform.md) to [ADR-0024](../09-architecture-decisions/ADR-0024-enforce-architecture-with-analyzers-and-tests.md)). It replaces archived [ADR-0024](../09-architecture-decisions/archive/ADR-0024-integrated-platform-and-runtime-boundaries.md). The views above describe the modular monolith that serves households today. The development slice of the target, built by [#447](https://github.com/juangcarmona/domusmind/issues/447), is described next; the rest of the target is not built.

- [Target containers](platform-target-containers.md) (C4 level 2)
- [Agents host components](platform-agents-host-components.md) (C4 level 3)
- [Knowledge module components](platform-knowledge-components.md) (C4 level 3)
- [Node program components](platform-node-components.md) (C4 level 3)

### Built in #447: queue, model gateway and agents host

The development start runs one request through the target topology. Nothing here serves a household yet.

| Building block | Assembly | What it owns |
| --- | --- | --- |
| Platform module | `DomusMind.Modules.Platform` (+ `.Platform.Contracts`) | Schema `platform` in the core database: `work_items` (the queue), claim, lease, heartbeat, expiry reaper, `LISTEN`/`NOTIFY` long poll, the `AgentHost` authentication scheme with its client and work tokens, and the household request use cases `CreateAgentRequest` and `GetAgentRequest`; since #452 also `work_triggers` and `trigger_occurrences` |
| Model gateway module | `DomusMind.Modules.ModelGateway` | Schema `models` in the core database: `POST /v1/chat/completions` for the agents host only, endpoint selection from `Models:Endpoints`, `models.model_calls` (lease generation, endpoint name, kind and stub flag, no content); `DomusMind.Modules.ModelGateway.Contracts` exposes `IModelAnswers` so the Platform module can read which endpoint answered an item without reading the `models` schema |
| Agents contracts | `DomusMind.Agents.Contracts` | The only assembly the agents host shares with the core: request and response types, claim, heartbeat, complete and fail bodies, the `X-DomusMind-*` header names |
| Agents host | `DomusMind.Agents.Host` | A worker that claims work from the core, runs it on a Microsoft Agent Framework `ChatClientAgent` whose `IChatClient` points at the core's model endpoint, heartbeats, and keeps run records (no content) and the skill store in its own `agents` database |
| Service defaults | `DomusMind.ServiceDefaults` | Health endpoints and OpenTelemetry for programs other than the core |
| Development model stub | `DomusMind.Dev.ModelStub` | An OpenAI-compatible endpoint that answers `STUB: ...` without a model; development only, ships nowhere |

The core exposes the new routes from `Program.cs` (`MapPlatformEndpoints`, `MapModelGatewayEndpoints`) and migrates in the order core, Languages, Platform, ModelGateway. The agents host knows one outbound address, the core, and one database; it never calls a model directly. Both modules pass `DMARCH001` to `DMARCH006` with no suppression, and `AgentsHostTests` fails the build if the host references anything but `DomusMind.Agents.Contracts` and `DomusMind.ServiceDefaults`. The gaps that remain are in [section 11](../11-risks-and-technical-debt/README.md#platform-development-slice-issue-447).

### Built in #450: agent coordination

Owl and Beaver work as one team on a request. Nothing here serves a household yet; the request endpoint is still the development vehicle.

| Building block | Where | What it owns |
| --- | --- | --- |
| Agent catalogue and principal | `DomusMind.Modules.Platform` (`Agents/AgentCatalogue.cs`, `Agents/AgentAuthority.cs`), `IAgentAuthority` and `IAgentGrants` in `.Platform.Contracts` | The code-defined agents (`owl` reads the household Agenda and asks and reads specialist results, `beaver` searches knowledge, `elephant` reads the household Agenda, and `squirrel` reads shared shopping), and the derivation of agent, member, grant, allowed tools and budget from the stored item on every agent call. The agent route group (`MapAgentRoutes`) applies it as an endpoint filter, so a handler never derives identity |
| Owl and Elephant household Agenda | Platform `Agents/ReadAgentAgenda.cs` and the Calendar, Tasks, Lists, Family and Meal Planning read ports | A linked adult can ask for one household day in private Chats. Both agents read scheduled plans, dated tasks, matching active routines, shared dated list entries, Agenda notes and meals. The projection preserves people and times, bounds the result and reports truncation. No personal calendar entries or private lists are released. For direct day questions such as “Qué toca hoy”, the agents host formats the tool result without model inference. |
| Squirrel shared shopping | Platform `Agents/ReadAgentShopping.cs` and Lists `IHouseholdListReader` | A linked adult selects Squirrel in private Chats. It reads pending products from active shared shopping lists with bounds of 12 lists and 40 items. The core derives the household from the live work claim and rechecks authority before returning. Meal planning and shopping changes remain outside this tool. |
| Gecko Home Assistant specialist | Platform agent catalogue and Operation `ListAgentHomeEntities.cs`, `ReadHome.cs` and `OfferHomeAction.cs` | Gecko is available in Chats and as an Owl delegate. Operation lists authorized state entities in an opened home, resolves exact entity IDs within that home, and prepares reviewed device actions for member confirmation. The agent host receives typed results and has no Home Assistant credentials. |
| Work tree | `work_items` columns `parent_id`, `root_id`, `depth`, `requester`, `routing`, `document_derived`, `cancelled_at`; tables `work_budgets` and `work_contributions` (migration `WorkTreeAndBudget`) | A delegated part is a child item of the request. The budget is one row per request. Contributions name root, child, agent and part label and hold no text |
| Delegation and cancel use cases | `Agents/DelegateWork.cs`, `Agents/ReadChildResult.cs`, `Requests/CancelWork.cs` | One file per use case with its endpoint; delegation is idempotent on (root, key) |
| Routing and charging | `Agents/ModelRouting.cs`, `Agents/WorkModelCalls.cs`, the model endpoint in `DomusMind.Modules.ModelGateway` | The routing decision at request creation, and the atomic charge of each model call against the shared budget |
| Agents host tools | `DomusMind.Agents.Host` (`Running/ToolSet.cs`), tool and contract records in `DomusMind.Agents.Contracts` | Typed `AIFunction` tools built only for the names in the claim |
| Skill store, verifier and policy | `DomusMind.Agents.Host` (`Skills/`, migrations `CreateSkillStore` and `CreateSkillEvaluations`, shipped `skills/<agent>/v<n>.md` and `skills/<agent>/cases/*.yaml`) | Tables `skills`, `skill_versions`, `skill_events`, `skill_evaluations` in the agents database; immutable versions, seeding from the repository, the verifier with its named cases, `ReachEstimator`, `ActivationPolicy`, rollback and the post-activation check |
| Skill governance use cases | `DomusMind.Modules.Platform` (`Agents/ProposeSkillVersion.cs`, `Agents/WriteOperatorNotice.cs`, `Skills/DecideSkillVersion.cs`, `Skills/RollbackSkillVersion.cs`, `Skills/SetAutoActivation.cs`, `Skills/ListOperatorNotices.cs`), table `platform.operator_notices`, setting `skills.auto_activation` in `platform.settings` | One file per use case with its endpoint; the operator and manager checks, the queued `skill_proposal` and `skill_decision` work, and the operator notices |
| Claim loops | `Agents/AgentsWorker.cs`, option `Agents:Concurrency` (default 4) | Several claim loops in one host, so the loop Owl holds while it waits is not the loop that must claim its parts |

The [agents host components view](platform-agents-host-components.md) shows the host side. The gaps that remain are in [section 11](../11-risks-and-technical-debt/README.md#agents-coordination-slice-issue-450) and [for skills](../11-risks-and-technical-debt/README.md#skills-slice-issue-449).

<!-- pdac:cite id="TERM-FAMILY-AGENT" digest="sha256:f327f12c71a901a201517d718eb44bff0c626100a19f0f253f29d5c91a9a2676" -->

### Built in #452: work triggers

Triggers live in the Platform module, beside the queue they use ([ADR-0018](../09-architecture-decisions/ADR-0018-durable-work-in-postgresql.md) lists scheduled triggers as durable work). One supported job exists: a summary of a watched household source that changed since the last scheduled summary.

| Building block | Where | What it owns |
| --- | --- | --- |
| Trigger and occurrence tables | `DomusMind.Modules.Platform` (`Persistence/WorkTrigger.cs`, `Persistence/TriggerOccurrence.cs`, migration `AddWorkTriggers`) | `work_triggers` (state, schedule, zone, owner, the three grants, date fence, last summarised version) and `trigger_occurrences` (origin, unique key per trigger, status, result, cause, owner and grants at run time, draft, delivery). A unique index on trigger and key is the once-only rule; a partial unique index allows one active occurrence per trigger |
| Use cases | `Triggers/*.cs`, one file each with its endpoint under `/api/platform/triggers` and the `PlatformOperator` policy | Preview, create, change, grants, enable, pause, resume, remove, run once, list, retry, transfer and roll back ownership, publish |
| Scheduler | `Triggers/TriggerScheduler.cs`, `TriggerEngine.cs`, `OccurrenceScanner.cs`, `OccurrenceRunner.cs`, `OccurrenceCompletion.cs`, `TriggerTiming.cs` | A hosted service that creates due occurrences under a row lock, runs pending ones, and finishes running ones from the queue |
| Source and sink ports | `IJobSource`, `IPublicationSink` in `.Platform.Contracts`; `AgendaJobSource` in `DomusMind.Modules.Calendar` | The household Agenda as the first source. The default sink sends a publication, with its audience, to every registered `IPublicationChannel`; the internal chat channel (`ChatsPublicationChannel`) is the only one, and a host without Chats reports that no channel is configured |
| Delivery to the Notices thread | `IChatPublications` in `DomusMind.Modules.Chats.Contracts`, implemented by `ChatPublications` in `DomusMind.Modules.Chats` | Writes an agent notice into the Notices thread of one member (`Kind` `Notices`, one participant), idempotent on the delivery key. Chats keeps its tables; Platform only calls the contract (ADR-0008, ADR-0023) |
| `trigger-run` principal | `Agents/AgentAuthority.cs` | A scheduled run acts for no member and holds no tool, so every typed tool route refuses it |

The existing family Telegram publication schedules, the calendar refresh worker and routines are not moved and not read; they keep their own authority, fences and occurrence keys. The gaps that remain are in [section 11](../11-risks-and-technical-debt/README.md#work-triggers-slice-issue-452).

<!-- pdac:cite id="BR-TRIGGER-IS-NOT-PUBLICATION" digest="sha256:f03f8cacecdc090221d79681b1438efc61cf2bea3ce3d63ef0bc736801b8f903" -->

### Built in #448: knowledge and the removal ledger

| Building block | Assembly | What it owns |
| --- | --- | --- |
| Knowledge module | `DomusMind.Modules.Knowledge` (+ `.Knowledge.Contracts`) | Schema `knowledge` in the core database with its own `KnowledgeDbContext`: sources, passages (pgvector exact search plus full text), memory entries by type, handoffs, and the reconciliation state. `PermittedScope` is created only by `ScopeResolver`. Endpoints for the web app (`/api/knowledge/...`) and for agents (`/api/agent/...`) are mapped by the module with `MapKnowledgeEndpoints`; it has no controller. Detail in the [knowledge components view](platform-knowledge-components.md) |
| Removals module | `DomusMind.Modules.Removals` (+ `.Removals.Contracts`) | The core-wide removal ledger ([ADR-0027](../09-architecture-decisions/ADR-0027-keep-removals-in-a-core-wide-ledger.md)) in its own database `removals` with its own role (`RemovalsDbContext`, table `records`); `IRemovalLedger` appends records that name a source and no content (and, for a restriction, a member), and reads them by sequence or by source |

`Program.cs` now migrates in the order core, Languages, Platform, ModelGateway, Removals, Knowledge, and `--rebuild-knowledge-index` rebuilds the index and reconciles it. Knowledge reads the ledger only through `IRemovalLedger`; an architecture test lists the reconciling modules (Knowledge and Documents). Both modules pass `DMARCH001` to `DMARCH006` with no suppression. Documents deleting a document writes the ledger first (`documents`, the document id, `deleted`, retired) and `DocumentRemovalGuard` applies it at start, after a restore and every 15 seconds (`DocumentRemovalReconciler`); a document the ledger names is closed to every read through `DocumentAccess`, and reads stay closed until the whole ledger has been applied (`IDocumentReadGate`). Restrictions and withdrawals other than deletion are not yet written to the ledger (section 11).

`Documents` is in `DomusMind.Modules.Documents`, with its HTTP models, storage and write-lock ports and the ports other capabilities use in `DomusMind.Modules.Documents.Contracts`, `DocumentsDbContext` and schema `documents`. The module owns the aggregate, the PDF volume and its private deletion marker and access snapshots, PDF text extraction, content indexing, synopsis generation and the two background sweeps. Its 19 routes are Minimal API use-case files with unchanged paths, verbs, authorization and models. The core migration releases EF ownership without dropping rows; the module migration moves the six tables with `ALTER TABLE ... SET SCHEMA`, and `DomusMind.Api` runs it after the core migrations. Telegram, Family and Household Assets reach Documents only through Contracts ports (`IDocumentTelegramImports`, `IDocumentGroupSearch`, `IDocumentFamilyIndexEnroller`, `IDocumentTelegramIndexReader` and others); Documents reads household members, the household time zone, assets and the Telegram import list through ports that Family, Chats and Household Assets implement. `DocumentWriteLock` in Infrastructure begins one transaction on the Documents context and enlists the core context in it, so a document write, its event log entry and a Telegram import row commit together; a `IEventLogCommitParticipant` saves the document aggregate in that transaction.

### Family files on the local filesystem (issue #515)

[ADR-0030](../09-architecture-decisions/ADR-0030-store-family-files-on-a-configured-filesystem.md) keeps managed file bytes on a configured filesystem. Documents reconciles personal directories from committed member identities exposed by Family Contracts. It keeps existing PDF revision keys and authorization. The directory move does not require updating document references.

## Operator-agent evolution

[Operator agents and remote execution](operator-agents-and-remote-execution.md) records the approved phased direction and the first read-only Suricata slice.
