# Tasks

<!-- pdac-scope: none reason="Procedural checklist for a behavior-preserving module move." -->

- [x] Capture existing routes, OpenAPI schemas, CSRF, Location headers and authorization in tests.
- [x] Add architecture tests for the module assembly, Contracts-only access and module schema.
- [x] Add PostgreSQL tests for data-preserving Up and Down, foreign keys, and atomic event writes.
- [x] Add a Contracts read port and switch Documents and Telegram to it.
- [x] Add the module assembly and move the read-port implementation into it.
- [x] Replace the temporary core-backed reader after moving module persistence; domain types and use-case files have moved.
- [x] Move the asset categories, list and detail handlers and GET endpoints into module use-case files.
- [x] Move the remaining handlers and HTTP actions into one-file module use cases.
- [x] Move EF mappings, mutation lock and event persistence to the module's shared transaction.
- [x] Generate the module and core migrations through EF, then implement the table move and tested Down.
- [x] Update composition, architecture baseline and sections 05 and 11.
- [x] Run Release build, full PostgreSQL tests, ProductShape, citations, OpenSpec and Markdown checks.

Release gate outside this worktree: rehearse the schema Up and Down on an operator-owned copy of production data before deployment.
