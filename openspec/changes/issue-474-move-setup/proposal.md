# Proposal

<!-- pdac-scope: cited -->

## Why

Move Setup from the shared layer projects under ADR-0023, ADR-0024, ADR-0025 and ADR-0026 while retaining first-run behavior.

<!-- pdac:cite id="FR-OIDC-SIGN-IN-AND-BOOTSTRAP" digest="sha256:9a2dd38816a792f40fc66f1d9e5d89cbe1b379dc00c725678ed2491cd52e842b" -->

## What changes

- Move the two Setup use cases and HTTP endpoints into `DomusMind.Modules.Setup`.
- Move the initialization sentinel into schema `setup`, with its own DbContext and reversible migration.
- Expose the initialization-state port and HTTP models through `DomusMind.Modules.Setup.Contracts` for Auth and the API.

## Open gaps at proposal time

- Verify the existing OpenAPI path, verbs, authentication, statuses and JSON models after the endpoint move.
- Generate and test both EF migrations, including Up and Down with a preserved PostgreSQL row.
- Verify Auth uses the Contracts port and no direct table read remains.
- Verify module analyzer and architecture tests, zero-warning solution build and complete test suite.
- Rehearse a backup and rollback on a copy of operational data before release.
- ADR-0025 transaction decorator is an existing cross-module gap; Setup commands currently save through Auth and Setup contexts separately.
