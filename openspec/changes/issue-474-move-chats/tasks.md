# Tasks

<!-- pdac-scope: none reason="Implementation checklist for an architecture move with unchanged behavior." -->

## 1. Boundary and contract

- [x] Pin the six HTTP operations and the OpenAPI models (`ChatsApiContractTests`).
- [x] Architecture tests for the module, Contracts boundary, schema and registrations (`ChatsModuleTests`).
- [x] Contracts ports for household members, plans, Inbox sources and the route reader; assistant types and the proposal event in Contracts.

## 2. Module and endpoints

- [x] Create the module projects, move aggregates, IDs, events, assistant services and adapters.
- [x] One file per use case with its endpoint; remove `ChatsController`.

## 3. Persistence

- [x] `ChatsDbContext`, design-time factory, module migration scaffolded with `dotnet ef`.
- [x] No-op core migration `MoveChatsToModule`.
- [x] Up and Down tested with synthetic PostgreSQL rows, the foreign-key boundary and the core-then-module order.

## 4. Telegram

- [ ] Move `Features/Chats/Telegram`, its Infrastructure adapters, workers, controllers and eleven control tables into the module (open; see evidence.md).
- [ ] Remove `Chats` from `architecture/modules-not-yet-moved.txt` once Telegram has moved.

## 5. Documentation and verification

- [x] Update architecture sections 05 and 11.
- [x] Release build, PostgreSQL tests, ProductShape, citations, OpenSpec, arcshape and markdownlint (see evidence.md).
