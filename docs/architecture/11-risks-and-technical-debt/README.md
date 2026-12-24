---
title: Risks and Technical Debt
arc42-section: "11"
description: Prioritized architectural risks and technical debt, with evidence and the mitigation or decision each needs.
---

# Risks and Technical Debt

Entries are ordered by priority. **Debt** is an observed condition in the repository; **risk** is a credible consequence that has not yet materialised. Each entry was checked against the implementation on 2026-10-01. Remove an entry when its condition no longer holds.

## Architecture and security

The approved product requires production OIDC sign-in and authorization through a
bound provider identity. The current implementation is listed below as a delivery gap.

<!-- pdac:cite id="CON-PRODUCTION-OIDC-SIGN-IN" digest="sha256:eb9059ccb8ca63b54036bb940fc2b5c472e06357b2e2084a9ad7900c88b490a3" -->

| Risk or debt | Architectural impact | Evidence | Priority | Mitigation or decision |
| --- | --- | --- | --- | --- |
| Gap: production still uses local password sign-in and browser-held tokens, while the approved product requires OIDC with operator-restricted setup and invitation-based identity binding | The current auth and setup paths cannot meet the approved production access contract | [Auth runtime](../06-runtime-view/README.md), [auth infrastructure](../../../src/backend/DomusMind.Infrastructure/Auth/), [setup features](../../../src/backend/DomusMind.Application/Features/Setup/) | High | Deliver the OIDC BFF, first-administrator claim, invitation lifecycle and access revocation as a separately verified change |
| Gap: Telegram has pairing/identity, ingress and authorized interactive-answer source; proactive jobs and installed acceptance remain pending | Accepted ownership does not prove complete audience assurance, safe provider context or durable delivery in the running installation | [Accepted Telegram architecture](../05-building-block-view/telegram-components.md), [verification matrix](../06-runtime-view/telegram-verification.md), epic #391 | High | Implement the named slices and qualify polling handover, source visibility and runtime acceptance before activation |
| Telegram reuse hazard: the web Chat handler supplies previous ordinary messages to inference; the current tool router lacks a whole-audience filter | Reusing that entry path would disclose text and records without checking everyone in the group | [AnswerAssistantQuestionHandler](../../../src/backend/DomusMind.Application/Features/Chats/AnswerAssistant/AnswerAssistantQuestionHandler.cs), [AssistantToolRouter](../../../src/backend/DomusMind.Application/Features/Chats/Assistant/AssistantToolRouter.cs) | High | Use the separate Telegram boundary; do not claim the existing web handler is safe or change web semantics in this architecture slice |
| Telegram prerequisites: Lists now have a group-read visibility guard, while privacy-changing workflows remain unresolved and the saved provider route is not qualified | Only explicit Shared List/Agenda projections are group-safe; a private-list workflow and available inference remain separate obligations | [Source restrictions](../08-crosscutting-concepts/telegram-safety-and-delivery.md#what-an-answer-may-use), [deployment cutover](../07-deployment-view/README.md#proposed-telegram-placement-and-cutover) | High | Disable unprovable List-derived reads; retain the route and qualify authentication, connectivity, inference and disclosures before inferred answers |
| Debt: only the Shopping List and Chat-to-Inbox paths currently have registered domain-event reactions; most persisted events do not drive cross-module behavior | The mediator and event contracts support reactions, but most cross-module behaviors still need a focused handler before they can use the event rule | [`CreateShoppingListFromMealPlanEventHandler.cs`](../../../src/backend/DomusMind.Application/Features/Lists/CreateShoppingListFromMealPlan/CreateShoppingListFromMealPlanEventHandler.cs), [`StageAssistantProposalHandler.cs`](../../../src/backend/DomusMind.Application/Features/Inbox/FromAssistant/StageAssistantProposalHandler.cs), [`DomainEventDispatcher.cs`](../../../src/backend/DomusMind.Infrastructure/Messaging/DomainEventDispatcher.cs) | Medium | Add a handler when a product behavior requires a cross-module reaction |
| Debt: the event log is append-only by application convention only; the database does not prevent direct updates or deletes | Direct SQL or another writer can alter or remove historical facts | [`EventLogEntryConfiguration.cs`](../../../src/backend/DomusMind.Infrastructure/Persistence/Configurations/EventLog/EventLogEntryConfiguration.cs), [`EventLogWriter.cs`](../../../src/backend/DomusMind.Infrastructure/Events/EventLogWriter.cs) | Medium | Add database-level append-only enforcement if the threat model requires protection from privileged writers |
| Debt: shared lists now reject overlapping writes through an aggregate version and HTTP 409, but other aggregate types still use last-writer-wins | Concurrent edits to plans and tasks can still overwrite one another | [`ListConfiguration.cs`](../../../src/backend/DomusMind.Infrastructure/Persistence/Configurations/Lists/ListConfiguration.cs), [`Program.cs`](../../../src/backend/DomusMind.Api/Program.cs) | Medium | Add concurrency tokens to other aggregates if their product behavior requires conflict detection |
| Debt: the web client refreshes its access token only once at load and never on a 401 | Long-lived sessions fail mid-use instead of renewing | [`src/web/app/src/api`](../../../src/web/app/src/api/), [`src/web/app/src/auth`](../../../src/web/app/src/auth/) | Medium | Retry once through the refresh-token endpoint on a 401 |
| Debt: Outlook ingestion does not recover when Graph rejects a delta token; delta state resets only when the sync horizon changes | A rejected cursor stops a feed from syncing until the member changes configuration | [`BackgroundJobs/Calendar`](../../../src/backend/DomusMind.Infrastructure/BackgroundJobs/Calendar/), [`Integrations/Calendar`](../../../src/backend/DomusMind.Infrastructure/Integrations/Calendar/) | Medium | Reset the cursor and run a full window sync on a rejected delta token |
| Debt: the MSAL token cache is stored in a field named `EncryptedRefreshToken` | Misleading name for a secret-bearing column invites wrong handling | [`ExternalCalendarProviderAccount.cs`](../../../src/backend/DomusMind.Application/Abstractions/Integrations/Calendar/ExternalCalendarProviderAccount.cs) | Low | Rename through a migration |
| Debt: handlers call `DateTime.UtcNow` directly (54 files); there is no clock abstraction | Time-dependent rules (Agenda windows, routines, sync horizons) are hard to test deterministically | `grep -rl DateTime.UtcNow src/backend` | Low | Introduce a clock service in Infrastructure and inject it |
| Debt: the domain and client lack behaviours the product model requires (see [Gaps against the product model](#gaps-against-the-product-model)) | The domain is the stable centre; missing invariants and operations surface as wrong behaviour, not as API gaps | Domain sources linked below | Medium | Implement each through a slice in the owning module, governed by the cited artifact |
| Debt: errors are mapped per controller to ad-hoc `{ error }` bodies, unhandled domain `InvalidOperationException`s become 500, and the global handler emits a custom JSON shape rather than problem details | API error contract is inconsistent across modules; clients cannot rely on codes or status | [`Program.cs`](../../../src/backend/DomusMind.Api/Program.cs), [`ListsController.cs`](../../../src/backend/DomusMind.Api/Controllers/ListsController.cs), [`MealPlansController.cs`](../../../src/backend/DomusMind.Api/Controllers/MealPlansController.cs) | Medium | Define one error model in Contracts and map context exceptions centrally |
| Risk: all modules, including authentication, share one PostgreSQL database and one `DbContext`; read models and command handlers in one context read other contexts' aggregates directly (for example Calendar and Lists handlers reading Family members) | Module boundaries are held by convention only; extracting a module or isolating auth data needs schema work | [`DomusMindDbContext.cs`](../../../src/backend/DomusMind.Infrastructure/Persistence/DomusMindDbContext.cs), [`GetWeeklyGridQueryHandler.cs`](../../../src/backend/DomusMind.Application/Features/Family/GetWeeklyGrid/GetWeeklyGridQueryHandler.cs) | Low | Accept for the monolith; revisit if a module must be extracted |
| Debt: `DomusMind.Contracts` references `DomusMind.Domain` although no contract uses a domain type, and contracts live in `DomusMind.Contracts.*` namespaces where historical guidance used `Model.*` | Contracts can start depending on domain types unnoticed; guidance and code disagree | [`DomusMind.Contracts.csproj`](../../../src/backend/DomusMind.Contracts/DomusMind.Contracts.csproj), [historical guidance](https://github.com/juangcarmona/domusmind/blob/617876cbc123e07f0bf4a1b300df1c9816b7afc7/AGENTS.md) | Low | Remove the project reference; align the guidance with the namespaces in use |
| Debt: `DomusMind.Application` does not meet the module rules of [ADR-0024](../09-architecture-decisions/ADR-0024-enforce-architecture-with-analyzers-and-tests.md): about 173 handlers and 187 commands and queries are `public`, and some files hold several handlers. The DMARCH001 and DMARCH006 analyzers are scoped to `DomusMind.Modules.*` assemblies, so they do not report this | The enforcement rules prove nothing about existing code until each module moves into its own assembly; the zero-suppression register is not evidence of conformance | [`DomusMind.Application/Features`](../../../src/backend/DomusMind.Application/Features/), [`architecture/modules-not-yet-moved.txt`](../../../architecture/modules-not-yet-moved.txt), [architecture enforcement](../08-crosscutting-concepts/architecture-enforcement.md) | Medium | Each module issue fixes its handlers and messages when it moves the module, as ADR-0024 decision 5 sets; counts from a regex scan of the sources, not a compiler run |
| Gap: the ADR-0024 test for removal-ledger reconciliation is skipped (the logging marker test is now enforced through the ADR-0025 chain) | The ledger rule (ADR-0027) is not enforced | [`DeferredObligationTests.cs`](../../../tests/backend/DomusMind.ArchitectureTests/DeferredObligationTests.cs) | Medium | Write the test in the change that adds the ledger content |
| Gap: the transaction step of the ADR-0025 chain is not built | Handlers still save changes and write the event log themselves | [`RequestChain.cs`](../../../src/backend/DomusMind.Infrastructure/Messaging/RequestChain.cs) | Medium | Add the decorator with the `platform` schema |
| Gap: the validation response shape is minimal (`code`, `errors`, `traceId`); other contexts still return their own error bodies | Clients see two validation formats until all slices migrate | [`RequestValidationResponse.cs`](../../../src/backend/DomusMind.Api/RequestValidationResponse.cs) | Low | Settle one error model when the endpoint move of ADR-0026 lands |
| Debt: only the `RenameList` slice uses a validator; every other handler still checks input shape inline and throws its context's `InvalidInput` code | Two validation styles coexist | `grep -rn "IValidator<" src/backend/DomusMind.Application/Features` | Medium | Each slice migrates with its module (ADR-0020) |
| Debt: the Tasks domain still models a routine kind (`Cue`/`Scheduled`) that the product model removed | Dead concept in the domain and persistence | [`RoutineKind.cs`](../../../src/backend/DomusMind.Domain/Tasks/Enums/RoutineKind.cs), [`CreateRoutineCommandHandler.cs`](../../../src/backend/DomusMind.Application/Features/Tasks/CreateRoutine/CreateRoutineCommandHandler.cs) | Low | Remove through a Tasks slice change |

## Deployment and operations

| Risk or debt | Architectural impact | Evidence | Priority | Mitigation or decision |
| --- | --- | --- | --- | --- |
| Debt: Outlook ingestion needs `MicrosoftGraph` settings (client id, client secret, tenant id, token encryption key) that neither `deploy/docker-compose.yml` nor `deploy/.env.example` passes through | Self-hosted instances cannot connect Outlook and get HTTP 503 "not configured" | [`deploy/docker-compose.yml`](../../../deploy/docker-compose.yml), [`MicrosoftGraphCalendarAuthService.cs`](../../../src/backend/DomusMind.Infrastructure/Integrations/Calendar/Microsoft/MicrosoftGraphCalendarAuthService.cs) | Medium | Add the settings to the Compose environment and `.env.example` |
| Debt: release documentation disagrees with the release pipeline: `deploy/README.md` lists `latest` and `1.0` tags that `release.yml` never produces, and `.env.example` defaults `VERSION=edge`, mentions an alpha prerelease the release tag pattern rejects and omits `JWT_AUDIENCE` | Self-hosters follow instructions that do not match the published images or configuration | [`deploy/README.md`](../../../deploy/README.md), [`release.yml`](../../../.github/workflows/release.yml) | Low | Align the README and `.env.example` with the release workflow |
| Debt: the `Microsoft.Graph` SDK package is referenced but unused; Graph is called through raw REST | Unneeded dependency surface and update noise | [`DomusMind.Infrastructure.csproj`](../../../src/backend/DomusMind.Infrastructure/DomusMind.Infrastructure.csproj) | Low | Remove the package reference |
| Debt: `src/web/app/nginx.conf.template` is orphaned; the API serves the built web app from `wwwroot` | Dead deployment artefact suggests a topology that is not used | [`nginx.conf.template`](../../../src/web/app/nginx.conf.template), [`Program.cs`](../../../src/backend/DomusMind.Api/Program.cs) | Low | Delete it |

## Product alignment and delivery

| Risk or debt | Architectural impact | Evidence | Priority | Mitigation or decision |
| --- | --- | --- | --- | --- |
| Debt: OpenSpec specs lag the accepted product model; 46 `pdac-drift` markers across 9 specs under `openspec/specs/` | Implementers reading OpenSpec build against superseded behaviour | `npx -y @prodshape/cli@0.22.0 drift openspec` | High | Refresh the drifted specs through OpenSpec changes |
| Debt: the `recipe-management` OpenSpec change is still active although all 49 of its tasks are done and recipe management is delivered | OpenSpec's current specs do not include delivered behaviour | [`openspec/changes/recipe-management/tasks.md`](../../../openspec/changes/recipe-management/tasks.md), [`RecipesController.cs`](../../../src/backend/DomusMind.Api/Controllers/RecipesController.cs) | Medium | Archive the change into `openspec/specs/` |
| Debt: required status checks on `main` are only `backend build`, `webapp build`, `Validate Astro site` and the two CodeQL analyses; `product model` (product-ci) and `architecture docs` (docs-ci) are not required | Product-model validity, OpenSpec citations and architecture citations can regress on `main` | `gh api repos/juangcarmona/domusmind/branches/main/protection/required_status_checks`, [`product-ci.yml`](../../../.github/workflows/product-ci.yml), [`docs-ci.yml`](../../../.github/workflows/docs-ci.yml) | Medium | Add both checks to branch protection |
| Debt: list changes are not pushed to other open clients | A product quality requirement is unmet (see [10 Quality requirements](../10-quality-requirements/README.md#list-changes-reach-the-whole-household)) | [`package.json`](../../../src/web/app/package.json), [`Program.cs`](../../../src/backend/DomusMind.Api/Program.cs) | Medium | Decide on a push or polling mechanism; record it as an ADR |
| Risk: backend application tests run on the EF Core in-memory provider and nothing tests the composed container image end to end | PostgreSQL-specific and transactional behaviour, including the two-`SaveChanges` event-log writes, is untested; deployment regressions surface only in production | [`tests/backend/DomusMind.Application.Tests`](../../../tests/backend/DomusMind.Application.Tests/), [`backend-ci.yml`](../../../.github/workflows/backend-ci.yml) | Medium | Run integration tests against PostgreSQL (for example in a container) and smoke-test the built image in CI |
| Risk: web behaviour, including mobile parity, has a small test baseline (two web unit test files and one browser journey covering onboarding, Agenda-to-Lists navigation, Inbox proposal approval and rejection, explicit Chat assistant use, meal planning, and shared list reuse; only selected flows run at phone width) | Regressions in the single client reach every device; most surface interactions and phone layouts remain uncovered | [`src/web/app/src`](../../../src/web/app/src/), [`household-onboarding.e2e.ts`](../../../src/web/app/e2e/household-onboarding.e2e.ts), [`docs/engineering-e2e.md`](../../engineering-e2e.md) | Medium | Expand model-linked browser journeys to the remaining primary surfaces and phone interactions |
| Risk: local development orchestration exists only as the Aspire AppHost (Postgres, API, Vite app); the Compose stack under `deploy/` runs published images only | Contributors without the Aspire workload and a container runtime cannot run the system locally | [`AppHost.cs`](../../../src/backend/DomusMind.AppHost/AppHost.cs), [`deploy/docker-compose.yml`](../../../deploy/docker-compose.yml) | Low | Document the AppHost prerequisites, or add a source-build Compose profile |

## Accepted behaviour that is not built

The product changes approved on 23 December 2026 put the definition ahead of the code. Until each slice is delivered, the running product keeps its earlier behaviour. The `pdac-drift` markers in `openspec/specs/` show each difference where it occurs.

| Accepted | Running today | Delivered by |
| --- | --- | --- |
| Adults plan for anyone; a child only for themselves | The bot plans only for the member who asks and refuses overlaps; the web app checks household access only, so a child can change any Plan | #459, #460 |
| Small shopping changes apply at once, with Undo | Every shopping change from the bot waits for a confirmation, and there is no Undo | #461 |
| The bot gives the complete day for any date or person, with personal calendars as their owner's entries or busy time | Few dates understood, no people, no personal calendars, and it fails when configured agents are stopped | #458 |
| An agent tells the day in its own words and looks ahead | One fixed list | #466 |
| Reminders reach the family group; one quiet-hours setting for the household | Reminders are stored and never sent; quiet hours belong to each publication | #462 |
| The family's files live in Nextcloud, and DomusMind understands the chosen folders, finds papers by what they are about and answers with the page | DomusMind stores its own PDF files, with its own upload, permissions and question box. Nextcloud is not installed | To be refined after #445 |
| Other private Telegram conversations; kept history; the last 100 messages available to an agent; notices | One family group, no stored conversation, no notices | To be refined |
| The family group resumes by itself after an outage | Only when the operator turns that option on; it is off by default | To be refined |
| Managers can read a child's private lists and imported calendar entries | Imported entries are shown only to their owner, and nobody can make a list private | To be refined |
| Chats is each member's private conversation with the agents, open to managers when the member is a child; Inbox is retired | On screen, Chats and Inbox are read-only archives. The API still accepts shared threads, `@dm` questions and Inbox proposals | #439 |

<!-- pdac:cite id="BC-HOUSEHOLD-DOCUMENTS" digest="sha256:8ec0e67e13db0a321701c8415e5a6b5fa41366fd7c8aef317c38f7a0b80d7ea3" -->
<!-- pdac:cite id="BR-DOCUMENT-WHO-MAY-ASK" digest="sha256:5a4a20175fb3c0429096db5e5f1571449c78ee3a235ee9bc48cebde8aa807d7a" -->
<!-- pdac:cite id="BR-CALENDAR-WHO-PLANS-FOR-WHOM" digest="sha256:709bc5270f888ab20ef2f4a603f36c98a0b2d9cc19ba5439ad8479deaf6ede55" -->
<!-- pdac:cite id="BR-FAMILY-ACTION-CONFIRMATION" digest="sha256:e6bcf273fe53807fd6ab97358768b94204e2045b77a54464127459a7b64d1f1b" -->
<!-- pdac:cite id="BR-REMINDER-DELIVERY" digest="sha256:1f04b76fb843860ae0446e570e75dfc5466dcd0ba10375364df63d9047dd36f0" -->
<!-- pdac:cite id="BR-QUIET-HOURS" digest="sha256:d0aa17e3f518b521db1cbb6dd399f564b46c0aef59f6cebf9cccb9a083ca473a" -->
<!-- pdac:cite id="BR-TELEGRAM-CONVERSATIONS" digest="sha256:964b4ff1137025924ec1df635264149428db2031b36ed06cd8fdf148ef19caff" -->
<!-- pdac:cite id="BR-RECENT-MESSAGES" digest="sha256:f39f0ea656865a66efd543d6918947fb7c9cd7de22940ab781cdc20184688ef7" -->
<!-- pdac:cite id="BR-CHAT-MEMBER-ACCESS" digest="sha256:df8c2e1717f2b8bfff34d56dd17fd6457390a5a94149635661183c6d2103cfae" -->

[ADR-0015](../09-architecture-decisions/ADR-0015-keep-one-telegram-receiver-and-store-conversations.md) lets DomusMind store conversations. No code stores them yet, and other conversations need a migration.

## Gaps against the product model

Each gap below is a missing operation, invariant or client call. The product artifact owns the expected behaviour.

The code stores whether a list is private ([`ListVisibility.cs`](../../../src/backend/DomusMind.Domain/Lists/ListVisibility.cs)), but members have no way to make one private.

<!-- pdac:cite id="FR-LISTS-PRIVATE-LIST" digest="sha256:03d03de22918babcba38f48e98c1b8ca196ef22173de5499802dae21cb6b9790" -->

The routine kind still required by the create and update routine handlers has no counterpart in the product's routine definition.

<!-- pdac:cite id="FR-TASKS-CREATE-ROUTINE" digest="sha256:a3a40147d3e2cc80d9bc822f878d5ef81d91f9f3a3e77255921ec0cd42ce5ae6" -->

Shopping-list derivation is delivered, but by a command that writes into the Lists module directly rather than through a Lists reaction.

<!-- pdac:cite id="FR-MEALS-SHOPPING-LIST-DERIVATION" digest="sha256:b80be8ac1ed40f2e58ff5d426c5fcdff0c93c3826ffc5907d595f6349287635b" -->

Recipe management is delivered while its OpenSpec change remains active.

<!-- pdac:cite id="FR-RECIPES-LIBRARY" digest="sha256:1340dae095e80b3c9ea2f47bb1780af2e6ae2acbd28baeb5750cd532bd02d34d" -->

External calendars refresh only through the background worker and manual sync; the web app never triggers the catch-up sync endpoint on sign-in or when the Agenda opens ([`ExternalCalendarRefreshWorker.cs`](../../../src/backend/DomusMind.Infrastructure/BackgroundJobs/Calendar/ExternalCalendarRefreshWorker.cs), [`externalCalendarApi.ts`](../../../src/web/app/src/api/externalCalendarApi.ts)).

<!-- pdac:cite id="FR-CALENDAR-BACKGROUND-REFRESH" digest="sha256:ba16ad06b77cfb02dcfcbee49418c1a7bf18251f91c4bf5858a6209cf87e59b4" -->

## Integrated platform proposal — issue #442

The owner selected one DomusMind product/monorepo. Archived [ADR-0024](../09-architecture-decisions/archive/ADR-0024-integrated-platform-and-runtime-boundaries.md) records the proposed boundary transition; [#445](https://github.com/juangcarmona/domusmind/issues/445) owns this section's detailed target view. The [refinement agreement](../../engineering/platform-442-refinement.md) separates selected direction, current evidence and unresolved design. Existing deployed views remain evidence of the preceding runtime, not a completed migration.
