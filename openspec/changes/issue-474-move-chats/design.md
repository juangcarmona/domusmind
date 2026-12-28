# Design

<!-- pdac-scope: none reason="Engineering move under accepted architecture decisions; product behavior is unchanged." -->

## Governing documents

ADR-0023 (assembly, Contracts, schema, data move), ADR-0024 (analyzers and tests), ADR-0026 (one file per use case), ADR-0008 (events between modules), ADR-0009 (typed identifiers). The Responsibilities and Lists moves are the templates.

## Boundaries

The module owns `ChatThread`, `ChatMessage` and the provider route record. `ChatThreadId` and `ChatMessageId` are used only inside Chats, so they move into the module as internal typed IDs. Assistant provider types are used by Inbox and Telegram and live in Contracts, together with the event and its draft payload (namespace `DomusMind.Domain.Chats`, domain vocabulary for the API-surface analyzer). Household members and plans are read through `IChatHouseholdMembers` and `IChatPlanTargets`; Inbox reads thread kind and message text through `IChatSourceReader` and the route through `IAssistantProviderRouteReader`, so no consumer touches Chats tables or its DbContext. Assistant provider HTTP adapters and the data-protected route store move with the module; data protection itself stays in Infrastructure.

## Migration

The core migration `MoveChatsToModule` has an empty body. The module migration creates schema `chats` and moves the four tables; Down moves them back. No foreign key crosses the module boundary.

## Telegram

Telegram's transactions span the core, Lists and Documents contexts and its tests use the core context for every row. Moving it needs its own change; until then it consumes the assistant types from Contracts.
