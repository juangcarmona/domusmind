# Evidence

<!-- pdac-scope: cited -->

## Baseline

The Languages move is commit `0d3fbfc3` and `openspec/changes/issue-474-first-module-move/`. Governing decisions are ADR-0023 through ADR-0027, the building-block view and crosscutting concepts. The Documents implementation currently spans `DomusMind.Application/Features/Documents`, `DomusMind.Domain/Documents`, `DomusMind.Infrastructure/Documents` and four API controllers. The existing PostgreSQL migrations create Documents tables in the core schema.

The current EF mappings name six Documents tables: `household_documents`, `household_document_grants`, `household_document_revisions`, `household_document_content_index`, `household_document_index_work` and `household_document_synopses`. `telegram_document_imports` is mapped under the Telegram integration and needs an ownership decision before moving it. Its current application consumer is in Chats and uses the shared DbContext and `IDocumentStorage` directly. This is a concrete Contracts-port and transaction-boundary migration gap.

The current core model snapshot has five foreign keys from those Documents child tables to `household_documents`, all within the six-table group. The Telegram import mapping stores a `document_id` value but declares no EF foreign key to Documents. Documents use cases still read Family records for member access and Telegram import records in the save workflow. These reads need Contracts ports before the Documents DbContext can own only its schema. The household time zone and Telegram import-list reads were later moved behind ports.

## Verification

Markdownlint passed on the four new Markdown files. `openspec validate issue-474-move-documents` passed with `skip_specs: true`. ProductShape validation passed with zero errors and four existing warnings. OpenSpec-provider citation verification passed with 1,042 current citations, none stale or unresolved. No implementation result is claimed yet. The open obligations are listed in `proposal.md` and `tasks.md`.

The unchanged code baseline built in Release with zero warnings and zero errors using `NUGET_HTTP_CACHE_PATH` under `/tmp`; the default NuGet cache was read-only. This is not a build of a moved Documents module. The full tests, migration tests and remaining documentation checks have not run.

`DocumentsOpenApiBaselineTests` fixes the 19 current path and method pairs in Swagger, controller authorization attributes, and JSON property names for representative document request and response models before endpoint migration. All three tests pass.

## First boundary slice

`DomusMind.Modules.Documents.Contracts` now owns the document storage port, staged PDF port, write-lock ports, recovery records, limits and document error code type. The legacy Application, Infrastructure and API consumers reference that assembly while the remaining module code is still in the layer projects. This is an intermediate compile-safe slice, not a completed module move.

## Continuation check

The partial Contracts slice built in Release with zero warnings and zero errors, including the new JSON-shape test. An initial full solution test run started test projects concurrently and failed in unrelated PostgreSQL tests with `53300: sorry, too many clients already`. A serial project run with `-m:1` passed ten test projects and failed three tests in Agents.Host.Tests because the host's inotify instance limit was reached. An isolated retry with `DOTNET_USE_POLLING_FILE_WATCHER=1` passed Agents.Host.Tests (201 passed, one existing live-model skip). The serial run passed Api 598, AppHost 24, Application 563, ArchitectureAnalyzers 34, Architecture 132, Domain 257, Infrastructure 429, Knowledge 132, Node 136 and Platform 60 tests. ProductShape validation found zero errors and four existing warnings. Architecture citations verified 190 current. OpenSpec validation found 36 passed and none failed. Markdownlint found no issues in the four change files. OpenSpec citations verified 1,042 current when both CLI packages were placed on the command path with `npm exec`.

A complete serial solution rerun with `DOTNET_USE_POLLING_FILE_WATCHER=1` passed: 2,566 passed, 12 existing external-service skips, zero failures across eleven test projects. This verifies the partial Contracts slice and baseline test, not a moved Documents module.

## Documents persistence staging

`DomusMind.Modules.Documents` now builds with a `DocumentsDbContext` that maps six tables under schema `documents`. Its EF-scaffolded migration `20261225115216_MoveDocumentsIntoTheModuleSchema` uses `ALTER TABLE ... SET SCHEMA` in Up and reverses the order in Down. A PostgreSQL test moves all six tables, checks one synthetic row in each after Up and Down, and checks the module's history table. The model-only schema test also passes. These are preparation: the original persistence configurations remain in Infrastructure, the core DbContext still maps the tables, and startup does not run this migration. Running the module migration in production before switching the handlers to the module context would break them.

After this staging slice, the complete Release solution build passed with zero warnings and zero errors. The full solution test command with serial project execution and file polling passed: 2,568 passed, 12 existing skips, zero failures. ProductShape validation had zero errors and four existing warnings; OpenSpec citations had 1,042 current, architecture citations 190 current, OpenSpec validation 36 passed and zero failed, and Markdownlint zero issues.

## Runtime service and consumer slice

The module now registers `IDocumentStorage`, `IDocumentTextExtractor` and `IDocumentSynopsisInput` through `DocumentsModule`. Their implementations, including the private volume's deletion ledger, have moved from Infrastructure. `DomusMind.Api` composes that registration. The Telegram document import delivery uses Contracts ports for the import receipt and current index consent/state reads; the current Application implementation supplies those ports. Its indexing command and Telegram import record remain in the legacy assemblies and need a later cutover. The Release build after this slice passed with zero warnings and zero errors; full solution tests are running.

The Telegram delivery now also uses `IDocumentFamilyIndexEnroller` rather than the concrete `DocumentKnowledgeWork`. The next complete build passed with zero warnings and zero errors. One test run failed when the supplied PostgreSQL container hit its disk quota and stopped during database creation. A fresh temporary PostgreSQL container on the same local test port is being used for the rerun. This environmental failure is not counted as a passing verification.

After the fixture registered the new enrollment port, all 429 Infrastructure tests passed, with ten existing external-service skips. A later full run passed every test case but returned a failure for Knowledge collection cleanup: PostgreSQL canceled a slow `DROP DATABASE` at the default command timeout. The cleanup command now has a 180-second timeout. The final complete serial run on a fresh PostgreSQL test container passed 2,570 tests, with 12 existing skips and zero failures. The Release build had zero warnings and zero errors. ProductShape validation had zero errors and four existing warnings; OpenSpec citations had 1,042 current, architecture citations 190 current, OpenSpec validation 36 passed and zero failed, and Markdownlint zero issues.

Architecture sections 05 and 11 now identify the Documents assembly as staging rather than a completed module move. The unmoved-module baseline still lists Documents, and startup still leaves the schema migration inactive. The outstanding work is the aggregate and use-case cutover, Family and Telegram table access through ports, a core model-removal migration, the endpoint conversion, and the startup order and recovery test.

## Household time zone boundary

`DocumentQuestionDates` now obtains the household time zone through `IDocumentFamilyTimeZoneReader` in Documents Contracts. `DocumentFamilyTimeZoneReader` in the legacy Family feature owns the Family-table query. The existing direct test constructors use this same reader through their DbContext fallback; production DI registers the port. The Release build after this change passed with zero warnings and zero errors.

The affected PostgreSQL tests passed (33 passed, two existing external-service skips). The complete serial solution rerun then passed 2,570 tests, with 12 existing skips and zero failures. ProductShape validation, both citation verifications, OpenSpec validation and Markdownlint passed after the change.

## Telegram import-list boundary

`GetTelegramDocumentImports` now asks `IDocumentTelegramImportActivity` for the verified bot username and the latest 20 imports. The adapter in Chats owns the two Telegram table queries and returns plain Contracts data; Documents maps that data to the existing HTTP response model. The Release build passed with zero warnings and zero errors. The complete serial solution rerun passed 2,570 tests, with 12 existing skips and zero failures. ProductShape validation had zero errors and four existing warnings; OpenSpec citations had 1,042 current, architecture citations 190 current, OpenSpec validation 36 passed and zero failed, and Markdownlint zero issues.

## Telegram answer evidence value

`GroupDocumentEvidence`, which Telegram keeps with its produced answer to check source revisions, now lives in Documents Contracts. The Release solution build passed with zero warnings and zero errors after the type move. The aggregate, use cases, context and endpoints remain in the legacy assemblies; this verification does not close those tasks.

## Asset availability boundary

`WriteDocument` now checks a requested asset through `IDocumentAssetAvailability`. The adapter belongs to Household Assets and preserves the same active, same-household predicate. A PostgreSQL test verifies active, archived, other-household and absent asset identities. The Release solution build passed with zero warnings and zero errors after this change; the focused PostgreSQL test passed.

## Family roster and background workers

The Documents access and group-search queries now get a plain roster through `IDocumentFamilyMembers`; the Family adapter owns the member table read. The query predicates preserve owner, adult-manager, explicit reader and recovery-snapshot checks. A PostgreSQL test fixes the port's household and manager scope, and 46 focused Documents and Telegram tests passed with two existing external-service skips. The synopsis and index observation sweep workers now register in `DocumentsModule`. The Release solution build passed with zero warnings and zero errors after both changes. The remaining cross-context write fence still reads Family rows under the shared transaction and needs its own move before module cutover.

## Synopsis protocol boundary

The synopsis input and generator interfaces and their plain result types now live in Documents Contracts. The Herd adapter implements that port without a direct dependency on Documents application types. The Release build passed with zero warnings and zero errors; three focused synopsis tests passed. The synopsis entity remains in Application; the processing class moved in the next slice.

## Processing classes

The module now registers and owns the index observer, knowledge index work, synopsis work and their two hosted sweeps. These processing classes still depend on Documents entities and support methods in the legacy Application assembly. Temporary internal visibility from Application to Documents keeps this staging slice compiling; it must be removed with the remaining type move. The Release solution build passed with zero warnings and zero errors. The affected PostgreSQL tests passed: 79 passed, four existing external-service skips. A full solution rerun is still needed after this slice.

## First use-case endpoint

The Telegram import-list query, handler, JSON response models and GET endpoint now live in the Documents module and its Contracts assembly. Its controller was removed and the host maps the module route. The OpenAPI baseline test was red until the route existed; it now verifies all 19 original paths and methods and the new route's authorization metadata. All three baseline tests pass. At this slice, the other 18 actions still needed conversion, and the core Documents context still owned the live tables.

## Synopsis endpoints

The synopsis GET and PUT handlers are now separate one-handler use-case files in the module, and their controller is removed. The shared Documents response model and request model retain their JSON properties. A red endpoint test required both routes to carry authorization metadata. The updated OpenAPI baseline has all 19 original paths and methods, and all four baseline tests pass. Forty-six Documents PostgreSQL tests passed with two existing external-service skips. The Release solution build passed with zero warnings and zero errors before the final test-file adjustment.

Sixteen controller actions remain. The synopsis request and response types remain in the shared `DomusMind.Contracts` assembly because the synopsis response is embedded in the current `DocumentModel`; they still need a clean module Contracts placement when the rest of the Documents HTTP models move.

## Document question endpoint

The personal document-question query and handler now live with their POST endpoint in the Documents module. The content search retains the current scope and evidence checks through an internal plain request record, so the module query is not exposed to the legacy Application assembly. A red endpoint test required authorization and the existing 16 KiB request limit. The Release build passed with zero warnings and zero errors, all five OpenAPI baseline tests passed, and 46 focused Documents PostgreSQL tests passed with two existing external-service skips. Fifteen controller actions remain.

## Deletion endpoint

The document deletion command, handler and DELETE endpoint now live in one module file. The handler retains the durable deletion intent and recovery-ledger sequence. A red route test now verifies authorization; all 19 OpenAPI path and method pairs remain, all six baseline tests pass, and 46 focused Documents PostgreSQL tests pass with two existing external-service skips. The Release solution build passed with zero warnings and zero errors. Fourteen controller actions remain.

## Status endpoint

The Documents pilot status query, handler and GET endpoint now live in one module file. It retains the existing pilot, storage, search and personal-answer flags. The red route test now verifies authorization. All seven OpenAPI baseline tests pass, as do 46 focused Documents PostgreSQL tests with two existing external-service skips. The Release solution build passed with zero warnings and zero errors. Thirteen controller actions remain.

## Module move complete

The sections above record the staging history; where they describe the module as staging, this section supersedes them. The aggregate, use cases, persistence and workers now live in `DomusMind.Modules.Documents`, and HTTP models and cross-module ports live in `DomusMind.Modules.Documents.Contracts`. `DomusMind.Application/Features/Documents`, `DomusMind.Domain/Documents`, the two Documents controllers and the Infrastructure persistence configurations are gone. Documents is no longer in `architecture/modules-not-yet-moved.txt`.

Migrations: module `20261225115216_MoveDocumentsIntoTheModuleSchema` (six `ALTER TABLE ... SET SCHEMA` statements, reversed in Down) and core `20261225194934_MoveDocumentsToDocumentsModule` (no-op body that releases EF ownership; the snapshot no longer maps the tables). The host runs the core migrations, then `MigrateDocumentsAsync`.

Changes made to the earlier asset port: Codex's `IDocumentAssetAvailability` is replaced by main's `IAssetReader`. The write lock begins its transaction on `DocumentsDbContext` and enlists the core context; commit resets the core transaction so later core use does not see a completed transaction. The migration-history test for the Shopping Telegram scenario rolls the module back before rolling core back.

Verification on this branch: Release build with zero warnings and zero errors. Serial test runs with `DOTNET_USE_POLLING_FILE_WATCHER=1`: Architecture 136, Domain 257, ArchitectureAnalyzers 34, Node 136, Application 563, AppHost 24, Knowledge 132 (one skip), Api 622, Infrastructure 432 (ten existing skips), Platform 60, Agents.Host 201 (one skip); zero failures. A concurrent run produced PostgreSQL `53300` and host timeouts only, which the serial reruns cleared.

Open gaps (also section 11): the write lock and actor fence use the core connection and Auth and Family tables; three adapters remain in Application; the production rehearsal is an operator step; the ADR-0025 decorator is not built.

<!-- pdac:cite id="BC-HOUSEHOLD-DOCUMENTS" digest="sha256:8ec0e67e13db0a321701c8415e5a6b5fa41366fd7c8aef317c38f7a0b80d7ea3" -->
