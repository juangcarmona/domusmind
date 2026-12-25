# Tasks

<!-- pdac-scope: none reason="Implementation checklist; the proposal and spec own product citations." -->

Each slice is a Red commit (tests that fail on behaviour through the real Platform host) and a Green commit. A task is ticked only when a production path (the Api host registration, the hosted scheduler or a mapped endpoint) reaches it.

- [x] Slice 1: Persist triggers and manage them: preview that runs nothing, create disabled, change, enable, pause, resume, remove, and three independent grants. Reached through `MapPlatformEndpoints` and `AddPlatformModule`, which `Program.cs` already calls.
- [x] Slice 2: Scheduled occurrences: one durable identity per local slot, no late run, repeated and nonexistent local times, overlap, restart, manual run that does not use a slot, source outcomes (nothing new, unavailable, not allowed), agent work and completion. Reached by the hosted `TriggerScheduler`, `RunTriggerOnce` and the household Agenda source, all registered by `Program.cs` (`WorkTriggerProductionHostTests`).
- [x] Slice 3: Did-not-run notice and retry, ownership transfer and rollback with one occurrence owner, publication with an at-most-once claim and an uncertain state. Reached through the same `MapPlatformEndpoints` and the hosted scheduler (stale publication claims). The default sink reports that no channel is configured (gap in evidence.md).
- [ ] Slice 4: Architecture documents, evidence, adversarial review and validation.
