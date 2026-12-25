# Evidence

<!-- pdac-scope: none reason="Implementation and verification record for a physical module move." -->

## Result

Lists now lives in `DomusMind.Modules.Lists` with its public ports and transport models in `DomusMind.Modules.Lists.Contracts`. The module owns `ListsDbContext` (schema `lists`), its migration history in that schema, 21 one-file use cases, the stream endpoint (22 mapped routes in all), the shopping-list event reaction and the realtime notifier. The `ListsController` and the Application `Features/Lists` folder are gone, and `Lists` is removed from `architecture/modules-not-yet-moved.txt`. Product behavior, HTTP paths, verbs, authorization and models are unchanged.

## Migrations

- Core `20261225161210_MoveListsToListsModule`: releases EF ownership of both tables; the body is a deliberate no-op and no row is dropped.
- Module `20261225161226_MoveListsToListsSchema`: creates schema `lists` and moves `shared_lists` and `shared_list_items` with `ALTER TABLE ... SET SCHEMA`; Down moves them back in reverse order.

## What changed outside the module

- Other modules use Contracts ports: `IListWriter`, `IListQueries`, `IShoppingLists` (with `ListsSession` for the Telegram core transaction), `IHouseholdListReader` and the narrower readers. Telegram, MCP, Inbox, Chats, Calendar and Meal Planning no longer reference Lists entities or its tables.
- `IListReferenceReader` (implemented in Infrastructure) lets Lists read Calendar events and Meal Planning weeks without a shared context.
- `ListsEventCommitParticipant` joins the core event-log transaction, like the Inbox participant.
- Test helpers: `MigratedTestDatabase` migrates the Lists schema in its template; Infrastructure tests use a companion `ListsDbContext`; the Telegram fixture registers the module context with the shared interceptors.

## Measured checks

- `dotnet build DomusMind.slnx -c Release -m:1 --disable-build-servers -nodeReuse:false`: 0 warnings, 0 errors.
- `DOMUSMIND_TEST_POSTGRES=<disposable PostgreSQL> dotnet test DomusMind.slnx -c Release --no-build`: 2599 passed, 12 skipped (pre-existing live-integration and optional-environment skips), 0 failed across 11 test projects.
- New tests: `ListsMigrationPostgreSqlTests` (Up and Down with rows, history and no leftover public tables; module and event-log commit and rollback together), `ListsDbContextModelTests`, `ListLimitsTests`, `ListsOpenApiContractTests` and `ListsModuleTests`.
- ProductShape validate, both citation checks, OpenSpec `validate --all`, `arcshape validate --links` and markdownlint on the changed Markdown passed; the standalone OpenSpec citation check reports PRODUCT069 because the OpenSpec CLI is not on the PATH.

## Open gaps

- The production backup and migration and rollback rehearsal remain operator work.
- Lists reads Calendar events and Meal Planning weeks through `IListReferenceReader`, implemented against the core context. Calendar and Meal Planning must replace it with Contracts ports when they move.
- The Telegram shopping flow passes the core connection and transaction through `ListsSession`; a short-lived `ListsDbContext` binds to it. The ADR-0025 shared-transaction decorator is still pending and would replace this.
- `ListsEventCommitParticipant` leaves the scoped `ListsDbContext` bound to the core connection after the event-log commit.
- The Lists name and item length limits in `ListLimits` repeat the domain constants; `ListLimitsTests` keeps them equal.
- Ports and `ListWriter` and `ListQueries` still dispatch through the in-process command and query dispatchers; direct module calls are possible later without changing the ports.
