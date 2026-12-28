# Tasks

<!-- pdac-scope: none reason="Implementation checklist without new product behavior." -->

## Module and endpoints

- [x] Move use cases and preserve HTTP and OpenAPI contracts with tests.
- [x] Route Auth through the Setup Contracts port.

## Persistence

- [x] Generate core and module migrations and test Up and Down on PostgreSQL with synthetic rows.
- [x] Verify both EF models have no pending changes.

## Verification

- [x] Build with zero warnings and run the complete PostgreSQL test suite.
- [x] Validate ProductShape, citations, OpenSpec and Markdown.
- [x] Record the operator backup and rollback rehearsal gap.
