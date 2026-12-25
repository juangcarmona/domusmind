# Evidence

<!-- pdac-scope: none reason="Execution evidence for an engineering move; product behavior is unchanged." -->

## Current state

The Chats core is moved; Telegram is not. `DomusMind.Modules.Chats` owns `ChatThread`, `ChatMessage`, their internal typed IDs and events, six one-file use cases with Minimal API endpoints on the unchanged `/api/chats` paths, the assistant router, intent classifier, tool router, provider adapters, the data-protected route store, `ChatsDbContext` (schema `chats`), the commit participant and the module migration. `ChatsController`, `Domain/Chats`, `Infrastructure/Chats` and the Application Chat use cases are gone.

`DomusMind.Modules.Chats.Contracts` holds the assistant provider types and exceptions, `AssistantProviderRouteFingerprint`, `IChatHouseholdMembers`, `IChatPlanTargets`, `IChatSourceReader`, `IAssistantProviderRouteReader`, and `AssistantProposalRequested` with its draft. Inbox still reacts to the event (ADR-0008) and reads the thread and route through Contracts. Telegram code in Application and Infrastructure consumes the assistant types from Contracts.

## Migrations

- Core: `20261225214511_MoveChatsToModule` (no-op body in both directions; does not drop the tables).
- Module: `20261225214418_MoveChatsIntoModuleSchema` (`CREATE SCHEMA IF NOT EXISTS chats`, then `ALTER TABLE ... SET SCHEMA chats` for `chat_threads`, `chat_thread_participants`, `chat_messages`, `assistant_provider_routes`; Down moves them back).

## Tests

`ChatsApiContractTests` (six verbs and paths, authorization, OpenAPI models), `ChatsModuleTests` (architecture), `ChatsMigrationPostgreSqlTests` (Up and Down keep rows, no foreign key crosses the boundary, core-then-module order), the rewritten `CreateChatThreadHandlerTests`, and the existing assistant and Telegram tests retargeted to the module and Contracts.

## Checks

- Release build: 0 warnings, 0 errors.
- Tests with PostgreSQL: Domain 257, Architecture 155, Analyzers 34, Node 136, Application 567, Platform 60, Agents Host 201 (1 skipped), Knowledge 132 (1 skipped), Infrastructure 441 (10 skipped), Api 633, AppHost 24; 0 failures. The first run showed one timing failure in `WorkTriggerScheduleTests` and AppHost file-mode failures on a shared machine; both passed on rerun after the documented chmod (not committed).
- `prodshape validate`: 0 errors (4 existing warnings). `citations verify --provider openspec`: 0 stale, 0 unresolved (PRODUCT069 only, OpenSpec CLI not installed). `citations verify docs/architecture`: 190 current. `openspec@1 validate --all`: 0 failed. `arcshape validate --links`: valid. markdownlint: 0 issues.

## Gaps

- Telegram is not moved (60 Application files, about 35 Infrastructure adapters, five workers, two controllers, eleven control tables, 50 test files). Its transactions span the core, Lists and Documents contexts and its tests use the core context for every row. `Chats` stays in `architecture/modules-not-yet-moved.txt`.
- Household members and plan lookups use Infrastructure-implemented ports until Family and Calendar have Contracts. Calendar is moving in parallel; its change must replace `ChatPlanTargets`.
- Production copy rehearsal of the schema move is operator work.
