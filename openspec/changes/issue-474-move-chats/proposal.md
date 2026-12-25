# Proposal

<!-- pdac-scope: none reason="Engineering move under accepted architecture decisions; Chats behavior and the web contract are unchanged." -->

## Why

Move the Chats bounded context out of Domain, Application and Infrastructure into its own assembly under ADR-0023, ADR-0024, ADR-0025 and ADR-0026. This is an engineering move under issue #474.

## Scope

- Move threads, messages and the assistant provider route to `DomusMind.Modules.Chats`: the two aggregates, their typed IDs and events, six one-file use cases with Minimal API endpoints (same paths, verbs, authorization, errors and models), the assistant router, intent classifier, tool router, provider adapters and route store.
- Introduce `DomusMind.Modules.Chats.Contracts` for the assistant provider types, household and plan ports, the Inbox source and route readers and the `AssistantProposalRequested` event (still the event-based hand-off to Inbox, ADR-0008).
- Move `chat_threads`, `chat_thread_participants`, `chat_messages` and `assistant_provider_routes` to schema `chats` with `ALTER TABLE SET SCHEMA`, preserving rows and a tested Down.

## Open gaps

- Telegram (`Features/Chats/Telegram`, its Infrastructure adapters and workers, two controllers and eleven control tables) is not moved in this change. `Chats` stays in `architecture/modules-not-yet-moved.txt`.
- Family and Calendar have no Contracts, so household members and plan lookups use ports implemented by Infrastructure.
- The production copy rehearsal is operator work.

## Impact

API host, Application, Infrastructure, Inbox, core migrations, tests and architecture sections 05 and 11. No product rule changes, so no spec delta.
