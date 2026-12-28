# Tasks

<!-- pdac-scope: none reason="Implementation checklist; the proposal and spec own product citations." -->

- [x] Slice 1: Product Change CHG-NOTICES-THREAD-AND-OPERATOR-RESULTS recording the owner's decisions (Notices thread, creator as recipient, no Telegram for now).
- [x] Slice 2: Chats Notices thread and `IChatPublications` (derived identifiers, one thread per member, idempotent on the delivery key) and the migration `AddNoticeAgentName`. Reached through `AddChatsHandlers`, which `Program.cs` calls.
- [x] Slice 3: Audience on `IPublicationSink`, the channel fan-out sink and the internal chat channel; `PublishOccurrence` addresses the trigger's creator. Reached through the existing `POST /api/platform/triggers/occurrences/{id}/publish` endpoint.
- [x] Slice 4: Architecture sections 05, 06 and 11, evidence and validation.
- [ ] Telegram delivery of operator-only results: waits for private Telegram pairing (separate task, recorded in section 11).
