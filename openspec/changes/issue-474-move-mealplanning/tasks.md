# Tasks

<!-- pdac-scope: none reason="Procedural checklist for a behavior-preserving module move." -->

- [x] Capture the 17 routes, verbs, authorization and OpenAPI models of the three controllers in tests after conversion.
- [x] Add architecture tests for the module assembly, Contracts-only access, module schema and handler registration.
- [x] Add PostgreSQL tests for data-preserving Up and Down of the six tables and atomic event-log commit and rollback.
- [x] Add the Contracts assembly with the HTTP models, the `ShoppingListRequested` event and the four ports; switch Lists, Telegram and MCP to them.
- [x] Move the domain, EF mappings and the 16 use cases into the module assembly as one-file Minimal API use cases.
- [x] Join the module to the core event-log transaction and test commit and rollback, including a failing Lists reaction.
- [x] Generate the core and module migrations through EF, then implement the table move and its tested Down.
- [x] Remove `MealPlanning` from the baseline file; update sections 05, 08 and 11.
- [ ] Run Release build, full PostgreSQL tests, ProductShape, citations, OpenSpec, arcshape and Markdown checks.

Release gate outside this worktree: rehearse the schema Up and Down on an operator-owned copy of production data before deployment.
