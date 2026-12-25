# Evidence

<!-- pdac-scope: none reason="Engineering investigation; no product behavior is changed." -->

## Inspected

- `AGENTS.md`, `docs/README.md`, ADR-0023 through ADR-0026, and the Languages move in commit `0d3fbfc3` and `openspec/changes/issue-474-first-module-move/`.
- `docs/product/model/requirements/constraints/con-product-current-scope.md`: Inbox is not part of the product; stored records are not shown or used.
- `docs/product/model/domain/bounded-contexts/bc-inbox.md`: deprecated and retired.
- `src/backend/DomusMind.Api/Controllers/InboxController.cs`: active authenticated routes for capture, list, interpretation and proposal decisions.
- `openspec/specs/inbox/spec.md`: describes active legacy behavior and carries a product-model drift marker.
- Inbox source and EF mapping: two owned tables and a proposal-to-item foreign key. The assistant staging handler directly queries Chats, Calendar and Lists through `IDomusMindDbContext`.

## Result

The module was not moved at this checkpoint. The owner's follow-up directed preservation of the legacy HTTP behavior during this engineering move. The checklist in `tasks.md` remains open; `.codex-done` must not be written until implementation and all checks pass.

## Documentation checks

- Markdownlint on these four Markdown files: 0 issues.
- ProductShape validate: exit 0, four existing model warnings.
- ProductShape architecture citations: exit 0, 190 current citations.
- OpenSpec validate all: 36 passed, 0 failed.
- ProductShape OpenSpec citations: exit 0, 1037 current citations when both CLIs are supplied on PATH through `npm exec`.

## First implementation slice

The four Inbox request and response types now live in `DomusMind.Modules.Inbox.Contracts`. Current callers reference the new namespace. The full Release solution build passed with 0 warnings and 0 errors using writable .NET cache paths under `/tmp`. The rest of the module, including handlers, aggregate, DbContext, migrations, endpoints and cross-module ports, remains unmoved.

The requested full `dotnet test DomusMind.slnx -c Release --no-build` run with `DOMUSMIND_TEST_POSTGRES` exited 1. Api.Tests reported 2 failures among 595 tests; Agents.Host.Tests reported 9 failures among 202; Knowledge.Tests reported 1 failure among 133. Other suites shown in the run passed. The output included a PostgreSQL authentication stack trace and an `agents_unavailable` timeout. The full gate is not green and no test is claimed as passing by omission.

## Persistence slice

Created `DomusMind.Modules.Inbox` with an `InboxDbContext` mapping only `inbox.inbox_items` and `inbox.inbox_proposals`. The EF CLI generated `20261225095242_MoveInboxToInboxSchema`; its Up moves the item table then proposal table into `inbox`, and Down moves the proposal table then item table back to `public`. The PostgreSQL test inserted synthetic rows into both tables, ran Up and Down, and passed (1 passed, 0 failed). The Inbox project and Api.Tests project build passed with 0 warnings and 0 errors. The core DbContext still maps the tables; startup does not yet run the module migration, so no deployed behavior is changed by this slice.

## Interpreter slice

The Ollama and OpenAI-compatible Inbox interpreter adapters and their protocol moved from Infrastructure into the Inbox project. `InboxModule.AddInboxInterpretation` now registers the same named clients, two-minute timeouts and provider implementations during API startup. The status classification helper was copied into the module to avoid referencing Infrastructure. The full Release solution build after this slice passed with 0 warnings and 0 errors.

A focused registration test passed (1 passed, 0 failed), confirming both existing provider protocols resolve from module composition.

After the interpreter slice, the architecture test project passed (132 passed, 0 failed). ProductShape validation passed with four existing warnings; architecture citations passed with 190 current citations. OpenSpec validation passed 36 changes/specs, and Markdownlint reported 0 issues in the changed Markdown files.

## Runtime cutover gap

`EventLogWriter` currently calls `SaveChangesAsync` only on `DomusMindDbContext`. After moving Inbox handlers to `InboxDbContext`, writing events would not save the Inbox aggregate. The migration and module context are therefore not wired into startup yet. The cutover requires a shared transaction across the module context and the core event log, plus a test proving both changes commit or roll back together. The aggregate, use cases and HTTP endpoints are still in the old assemblies.

The legacy `StageAssistantProposalHandler` reads Chats, Calendar and Lists aggregates through the shared context. `ExecuteApprovedInboxProposalHandler` reads Calendar and Lists aggregates and dispatches Calendar, Tasks and Lists commands. These reads and commands need ports owned by those modules before the Inbox handlers can satisfy ADR-0023's boundary. The current module assembly does not reference Infrastructure or any other module implementation assembly.

## Shared transaction slice

`IEventLogCommitParticipant` lets `EventLogWriter` enlist a module DbContext on its core connection and transaction before saving the event log. `InboxEventCommitParticipant` selects Inbox aggregates. A PostgreSQL test passed for both commit and forced rollback after the module save (1 passed, 0 failed). The pre-existing event-log atomicity PostgreSQL tests passed (3 passed, 0 failed). The handlers still use the shared context, so this path is prepared but not yet used by live Inbox writes.

After this slice the full Release solution build passed with 0 warnings and 0 errors. The two Inbox migration and transaction tests passed together (2 passed, 0 failed). ProductShape validation, both citation checks, OpenSpec validation and Markdownlint passed. The full Api.Tests project run had 597 passes and one failure from an ephemeral HTTPS port already in use; that individual test passed when rerun alone. The required full solution test gate is still open.

A model test passed (1 passed, 0 failed) confirming every entity mapped by `InboxDbContext` uses the `inbox` schema. The core context still maps the legacy public tables until the handler and startup cutover.

An OpenAPI baseline test passed (1 passed, 0 failed) against the current controller: seven path/verb pairs, the two request schemas and a 401 for anonymous access. The controller's `IActionResult` signatures do not expose the Inbox response models as OpenAPI component schemas; the migration must preserve the HTTP JSON shapes separately.

The requested full solution test command was rerun after the baseline test. It exited 1: Domain, Architecture, Analyzer, Node, Application, AppHost and Infrastructure suites passed; Platform, Api, Agents.Host and Knowledge reported failures. The first failures in the captured run were PostgreSQL `53300: sorry, too many clients already` while the solution test projects ran concurrently. A separate Api.Tests run had one ephemeral HTTPS port collision; that test passed alone. These environmental failures do not satisfy the required full-suite gate. No test was skipped or disabled to hide them.

## Handler assembly slice

The Inbox command/query handlers, event reaction handlers, interpreter router and mapping now compile from `DomusMind.Modules.Inbox`. `ApplicationServices` no longer registers them; `InboxModule.AddInboxHandlers` does. The command and query types remain in Application, and the handlers still use the shared DbContext until the schema cutover. The full Release solution build passed with 0 warnings and 0 errors. Architecture tests passed 132/132, including the updated handler-registration scan against Application plus the module composition.

## Restart verification

After the machine restart, `git status` confirmed the work above remains uncommitted. A fresh Release solution build with build servers disabled and node reuse off passed with 0 warnings and 0 errors. The cutover obligations in `tasks.md` are still open: the Inbox aggregate and command/query types remain in shared assemblies; handlers still use the shared DbContext; the controller still owns six routes; and startup does not apply the Inbox migration. The module is therefore not yet moved under ADR-0023 and ADR-0026.

The OpenAPI baseline initially failed after the new list endpoint was added because its test host mapped only controllers. The test host now maps the Inbox module endpoint, and the focused OpenAPI test passes (1 passed, 0 failed). The endpoint declares its 200 response model for OpenAPI generation. The required full solution test run exited 1 after PostgreSQL read timeouts under concurrent projects and MSBuild child-node exits; it is not a passing gate. ProductShape validation passed with four existing warnings, architecture citations passed (190 current), OpenSpec validation passed, and Markdownlint passed for these four change files. OpenSpec citation verification passed with both CLIs on the command PATH: 1037 current, 0 stale, 0 tampered and 0 unresolved.

A persistence cutover rehearsal showed that several Infrastructure tests still use `DomusMindDbContext.InboxItems` directly. The rehearsal changes were reverted while these test fixtures are adapted. The working tree again builds with 0 warnings and 0 errors; the schema cutover and its tests remain open.

## Persistence ownership cutover

`InboxItem`, `InboxProposal`, their IDs and events now compile from `DomusMind.Modules.Inbox`. The shared DbContext no longer maps Inbox. Inbox handlers use `InboxDbContext` for their own aggregate; the two event handlers retain shared-context access to other modules pending Contracts ports. The EF CLI generated core migration `20261225115301_MoveInboxToInboxModule`; its Up and Down are empty ownership steps so that existing rows are moved only by the Inbox module migration. Startup applies that module migration after core migrations. Telegram test fixtures apply it as well and query Inbox rows through the module schema. A fresh full Release build passed with 0 warnings and 0 errors; the focused Inbox migration, event-log and OpenAPI tests passed 3/3, and architecture tests passed 132/132.

The focused Telegram read-answer PostgreSQL suite passed 10/10 after its module-schema assertions were updated. The capture endpoint, command and handler now share one module use-case file; the controller no longer owns that route. The API build passed with 0 warnings and 0 errors, and the OpenAPI baseline passed 1/1 after this route move. The remaining controller routes, cross-module ports, full test gate and architecture documentation are still open.

## HTTP route cutover

The seven legacy Inbox path and verb pairs now map from `DomusMind.Modules.Inbox`; `InboxController` is removed. Capture, interpret, reject, refine and approve each have a module use-case file with an internal request and handler. The internal get-item and mark-applied requests also live in the module. The OpenAPI baseline passes after mapping only the module endpoints in its test host. `architecture/modules-not-yet-moved.txt` no longer lists Inbox, and architecture sections 05 and 11 describe the move and its remaining outbound boundary gap.

After the route cutover, the full Release solution build passed with 0 warnings and 0 errors; the architecture suite passed 132/132 and the Inbox OpenAPI baseline passed 1/1. ProductShape validation, both citation checks, OpenSpec validation (36 passed) and Markdownlint on all changed Markdown files passed. The required full solution test command exited 1: Domain, Architecture, Analyzer, Node, Application, Platform and AppHost suites passed; the other suites reported failures after PostgreSQL returned `Disk quota exceeded` while creating test databases. The first Api failure was a scheduler timing assertion. The run is not green and no test was disabled or skipped to hide it. The operator database and the remaining cross-module Contracts ports are open gaps.

The supplied PostgreSQL container exited with code 1 after the test run, and the Docker filesystem reported 100% use with 0 bytes available. No unrelated Docker data was deleted. The required PostgreSQL test gate needs that test environment restored before it can pass.

## Assistant proposal ports

`StageAssistantProposalHandler` now reads source Chats, Plans and List Items through `IInboxProposalSources`. `ExecuteApprovedInboxProposalHandler` still reacts to `InboxProposalApproved`, but passes a Contracts proposal model to `IInboxProposalExecutor`; the Infrastructure adapter preserves the previous command order and return IDs. Neither Inbox handler queries another capability's table. The adapters remain in Infrastructure while Chats, Calendar, Lists and Tasks are still in the shared layer projects. The API project build passed with 0 warnings and 0 errors after this refactor. The full solution gate must be rerun when PostgreSQL is available.

PostgreSQL was restarted. On the supplied test server, databases with the test fixtures' generated names were removed; template and non-test databases were retained. With `-m:1` to avoid concurrent test projects, the full solution suite passed: 2,568 passed, 0 failed, 12 existing conditional skips. The exact required command without `-m:1` had previously failed under resource contention and is being retried. After the port refactor, the full Release build passed with 0 warnings and 0 errors. ProductShape validation, OpenSpec validation (36 passed), both citation checks (1037 OpenSpec and 190 architecture citations current) and Markdownlint passed.

## Final verification

The exact required full solution test command passed after the dedicated test PostgreSQL server had enough connection capacity: 2,568 passed, 0 failed and 12 pre-existing conditional skips. No test was newly skipped or disabled. The Release solution build passed with 0 warnings and 0 errors. ProductShape validation passed with four existing warnings; OpenSpec validation passed 36/36; OpenSpec citations were 1037 current and architecture citations 190 current; Markdownlint reported 0 issues. Production backup and rollback rehearsal remain the documented operator step.
