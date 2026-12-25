# Evidence

<!-- pdac-scope: none reason="Implementation and validation evidence for a behavior-preserving module move." -->

## Current state

The module owns its domain types, use-case files, HTTP endpoints, EF configurations, `HouseholdAssetsDbContext`, migration history and `householdassets` schema. Documents and Telegram use `IAssetReader` from `DomusMind.Modules.HouseholdAssets.Contracts`; the implementation reads the module context. Family and Responsibilities reference checks use `IAssetReferenceReader`, implemented in Infrastructure, instead of reading core tables in module handlers. The asset mutation lock shares a PostgreSQL connection and transaction with the core event log. The core migration retains the existing tables; the module migration moves them, with a tested reverse move.

## Gaps

The production database rehearsal remains operator-owned. The module still references the Application assembly for messaging and security abstractions because those ports have not been extracted into a narrower assembly; section 11 records that compiler boundary gap. Product behavior and the HTTP routes remain unchanged.

## Checks completed on the proposal

- `markdownlint-cli2@0.23.3` on the four Markdown files: zero issues.
- `openspec@1 validate issue-474-move-householdassets --type change`: passed with `skip_specs: true`, because this is a behavior-preserving refactor.
- `openspec@1 validate --all`: the repository contains one other failing change; this proposal itself validates. The failing change was not modified here.

## Contracts slice checks

- Release solution build with `NUGET_HTTP_CACHE_PATH=/tmp/domusmind-nuget-http`: passed, zero warnings and zero errors.
- Infrastructure PostgreSQL suite with `DOMUSMIND_TEST_POSTGRES` at the worktree test server: 429 passed, zero failed, 10 existing conditional skips. These skipped tests have unrelated external integration requirements; none were disabled in this change.
- The first full solution test run found 108 failures from a missing reader registration in a test fixture. The fixture was corrected and its full infrastructure suite then passed. A final full solution test run is still required.

## Module assembly slice checks

- Release solution build with the module assembly added: zero warnings and zero errors.
- Architecture tests: 132 passed, zero failed, zero skipped. These tests do not establish that the module is fully moved; the baseline entry remains.

## First endpoint slice checks

- Release solution build after the categories endpoint move: zero warnings and zero errors.
- Architecture tests: 132 passed.
- Household Assets API tests, including the category request: 5 passed, zero failed. The test host now composes the new module.
- An earlier full solution run reported two agent-host round-trip failures under concurrent projects; isolated rerun passed 201 tests with one existing conditional skip. This is not a clean final full-solution run.

## Asset list and detail endpoint slice checks

- Release solution build: zero warnings and zero errors.
- Architecture tests: 132 passed, zero failed.
- Household Assets API tests: 5 passed, zero failed, including created asset Location and detail retrieval.
- PostgreSQL asset persistence tests: 4 passed, zero failed.
- At this slice, `GetAsset` still used the shared DbContext. The later persistence slice replaced that dependency.

## Continuation verification

- Removed a duplicate using directive introduced in the interrupted test edits. Release solution build now passes with zero warnings and zero errors.
- Full solution tests passed with `DOTNET_USE_POLLING_FILE_WATCHER=1` and `-m:1`: 2,563 passed, 12 existing conditional skips, zero failed across 11 test projects. The first parallel attempt exhausted the host's inotify instance limit; the sequential run completed.
- ProductShape validation passed with four existing product warnings. OpenSpec validation passed all 36 items. OpenSpec citations passed with 1,037 current citations when both CLIs were available in the npm environment; architecture citations passed with 190 current citations. Markdown lint passed on the four change files.
- These checks covered the transitional implementation before the schema and transaction move.

## Persistence and contract checks

- Generated `20261225115045_MoveHouseholdAssetsToModule` for the core context and `20261225114944_MoveHouseholdAssetsIntoModuleSchema` for the module context. The core Up and Down are empty to preserve rows; the module Up moves locations and assets into `householdassets`, and Down returns both to `public`.
- PostgreSQL asset tests: six passed, zero failed, including Up/Down preservation of rows and the location foreign key, and rollback of both asset and event-log writes when event dispatch fails.
- HouseholdAssets API tests: seven passed, zero failed. They assert the ten routes and verbs, authorization metadata, asset request and response OpenAPI schemas, Location headers, lifecycle behavior and cross-household rejection. The shared BFF request-boundary tests also cover the assets mutation path.
- Architecture tests include core mapping removal, module schema ownership, reference-reader port usage and Contracts-only reads by other modules. The focused documentation and module obligation run passed 12 tests.

## Final verification

- Release solution build: zero warnings and zero errors. `git diff --check`: passed.
- PostgreSQL tests for the Infrastructure project: 431 passed, 10 existing conditional skips, zero failed. The HouseholdAssets focused suite passed all six tests.
- The API contract and BFF request-boundary focused run passed 31 tests, zero failed. The full solution run with the supplied PostgreSQL connection and polling file watchers passed 2,572 tests across 11 projects, with 12 existing conditional skips and zero failures. No test was disabled.
- An earlier full run encountered `disk quota exceeded` while AppHost's Testcontainers PostgreSQL started. Removing only unreferenced `domusmind.apphost-*` test volumes allowed the AppHost project and then the full solution command to pass. No persistent or running Docker volume was removed.
- ProductShape validate: zero errors and four existing warnings. OpenSpec citations: 1,037 current, none stale. Architecture citations: 190 current, none stale. OpenSpec validate: 36 passed, zero failed. Markdown lint: zero issues in the eight changed change-record and architecture Markdown files.
