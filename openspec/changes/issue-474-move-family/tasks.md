# Tasks

<!-- pdac-scope: none reason="Procedural checklist for a behaviour-preserving module move." -->

- [x] Read `AGENTS.md`, ADR-0002, ADR-0010 and ADR-0023 to ADR-0026, and the Tasks, Calendar and Responsibilities moves.
- [x] Map every consumer of household data: Responsibilities, Calendar, Chats, Telegram, Auth, Operation, Documents, MCP, the OAuth and access controllers.
- [x] Create `DomusMind.Modules.Family` and `DomusMind.Modules.Family.Contracts`; add both to the solution.
- [x] Move the domain, the EF mappings and the twenty-one use cases into the module; map the existing routes as one-file Minimal API endpoints and remove `FamiliesController`.
- [x] Add the Contracts ports and switch every consumer to them; remove the three household ports owned by other modules.
- [x] Add `FamilyDbContext`, the commit participant, the module migration with a tested Down and the empty core migration, both generated through EF.
- [x] Test routes and verbs, the migration Up and Down on PostgreSQL, atomic commit and rollback, and the use cases against the module context.
- [x] Add architecture tests for the module boundary; remove Family from `architecture/modules-not-yet-moved.txt`.
- [x] Update architecture sections 05, 08, 10 and 11.
- [x] Merge `main` before the pull request is merged if other module moves landed; keep the core migration and snapshot of `main`, regenerate the Family core migration and restore its empty body.
- [ ] Release gate outside this worktree: rehearse the schema Up and Down on an operator-owned copy of production data before deployment.
