# Tasks

<!-- pdac-scope: none reason="Procedural checklist for a behaviour-preserving module move." -->

- [x] Read `AGENTS.md`, ADR-0023 to ADR-0026 and ADR-0010, the Languages, Setup, HouseholdAssets and Inbox moves and the open Responsibilities, Documents and Lists move changes.
- [x] Map every consumer of task and routine data: Family readers, Telegram, MCP, Inbox, Responsibilities, `TemporalParser`.
- [x] Create `DomusMind.Modules.Tasks` and `DomusMind.Modules.Tasks.Contracts`; add both to the solution.
- [x] Move the domain, the EF mappings and the thirteen use cases into the module; map the existing routes as one-file Minimal API endpoints and remove the two controllers.
- [x] Add the Contracts ports and switch Family, Telegram, MCP and Inbox to them.
- [x] Move the archived-Area reaction into Tasks as an event handler.
- [x] Add `TasksDbContext`, the commit participant, the module migration with a tested Down and the empty core migration, both generated through EF.
- [x] Test routes, verbs, models and authorization, the migration Up and Down on PostgreSQL, atomic commit and rollback, the readers and the Area reaction.
- [x] Add architecture tests for the module boundary; remove Tasks from `architecture/modules-not-yet-moved.txt`.
- [x] Update architecture sections 05, 08 and 11.
- [x] Merge `main` again before the pull request is merged if other module moves landed; keep the core migration and snapshot of `main`, regenerate the Tasks core migration and restore its empty body.
- [ ] Release gate outside this worktree: rehearse the schema Up and Down on an operator-owned copy of production data before deployment.
