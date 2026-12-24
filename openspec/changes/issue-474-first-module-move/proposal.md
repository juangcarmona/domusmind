# Proposal

<!-- pdac-scope: cited -->

## Why

ADR-0023 gives each core module its own assembly, schema and DbContext, and ADR-0026 writes each use case as one file with its Minimal API endpoint. Issue #474 moves the 13 existing modules one per pull request. This change is the first move and proves the pattern on the smallest module before the large ones. That ordering comes from issue #474, not from ADR-0023 decision 5 (which names Knowledge first, then Documents, and moves other modules when next changed); ADR-0020 supports replacing one running part at a time with a way back.

## Module choice

Languages (supported UI languages) is the smallest: 2 application files, no domain aggregate, no domain events, one reference table `supported_languages`, one public query endpoint `GET /api/languages`, no foreign keys. Setup (5 files) and HouseholdAssets (11 files, domain, events, foreign keys) are larger. Languages still exercises every part of the pattern: assembly, `.Contracts` (Family reads `ISupportedLanguageReader` in CreateFamily and UpdateFamilySettings, so ADR-0023 decision 2 requires it), schema, DbContext, migration of live data, one-file endpoint, analyzers and the baseline list.

Product behaviour does not change; no Product Change is needed. The module serves the household primary-language setting:

<!-- pdac:cite id="FR-FAMILY-HOUSEHOLD-SETTINGS" digest="sha256:ae4b074c5e1ae97ed49ecc804058628b374420f9d4a476a0bbb04c29be37b497" -->

<!-- pdac:cite id="UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS" digest="sha256:8af9ac975b5c476fbccc4b91d87f5f5631749f6f10d237031c23b61c6bd23266" -->

## What Changes

- New assembly `DomusMind.Modules.Languages` and `DomusMind.Modules.Languages.Contracts` (reader port and item type, used by Family).
- `GetSupportedLanguages` rewritten as one file: Minimal API endpoint, query, handler. The controller is removed. Path `/api/languages`, anonymous access and the `SupportedLanguagesResponse` shape stay as they are.
- Own `LanguagesDbContext` with schema `languages` and its migrations history table inside it; `supported_languages` moves from `public` to `languages` by a migration with a working Down; the entity leaves `DomusMindDbContext` through a no-op core migration.
- Seed service moves into the module; `Program.cs` composes the module (register, migrate, seed, map endpoints).
- The module-scoped analyzer rules DMARCH001, 002, 003, 005, 006 now run on it; `Languages` leaves `architecture/modules-not-yet-moved.txt`; the module-schema architecture test stops being vacuous.
- Migration tested with synthetic data in PostgreSQL (up, data kept, down); the production copy is an operator step recorded in the evidence note.
- Sections 05, 08 and 11 and the architecture enforcement page describe the first moved module and list the others.

## Capabilities

### New Capabilities

- `supported-languages`: the list of active supported languages and the validity check used by household settings.

### Modified Capabilities

None.

## Open decisions of the issue, resolved from the docs

| Open decision | Answer | Source |
| --- | --- | --- |
| Which module first | The smallest: Languages | #474 ("the first move should be a small module"); module sizes counted in the source |
| `.Contracts` assembly needed | Yes, because Family uses the reader | ADR-0023 decision 2 |
| Cross-schema foreign keys | None exist for Languages; `families.primary_language` stays a plain code validated through the contract | ADR-0023 consequences (eleven relationships decided per move); ADR-0023 decision 3 (no module reads another's tables) |
| Controllers vs endpoints | Minimal API in the use-case file; controller removed | ADR-0026 decisions 1, 2, 5 |
| Migration mechanism and way back | `ALTER TABLE ... SET SCHEMA` keeps rows and constraints; Down sets the schema back; backup first | ADR-0023 decision 5 |
| Migrations history | Table `languages."__EFMigrationsHistory"` | ADR-0023 decision 3 |
| Mediator and chain | Handler resolved by the same dispatchers and chain (logging, validation, handler); no transaction step yet | ADR-0001, ADR-0025 |
| OpenAPI unchanged | Same path, verb, tag, anonymous access and schemas (names and properties). The documented 200 content types narrow from `text/plain, application/json, text/json` (controller default) to `application/json`, which is all the endpoint returns; the web app uses a hand-written client and is not affected | ADR-0026 consequences |
| Where `SupportedLanguagesResponse` lives | In `.Contracts` although only the module endpoint uses it: it is the public HTTP contract, kept next to the item type it contains (decision taken for #474; ADR-0026 decision 1 would otherwise keep it in the use-case file) | ADR-0026 decision 1 |
| Analyzer scope | Rules apply to `DomusMind.Modules.*` by assembly name; no change to the analyzer | architecture-enforcement section 08 |

## Docs silent: smallest reversible option, recorded as gaps

- Testcontainers: the migration tests start a Testcontainers PostgreSQL server (pgvector image) by default, with a throwaway database per test; `DOMUSMIND_TEST_POSTGRES` points them at an existing server instead.
- Project layout of a module (folders Domain, Application, Infrastructure inside one project) is taken from ADR-0023 decision 1; the Languages module has no domain code, so no Domain folder exists.
- Where module migrations run: `Program.cs` migrates the core context, then each module context, in that order. A host-level module registration convention is not defined by the docs.
- OpenAPI tag name for the endpoint: kept as the controller's, `Languages`.

## ADR obligations that depend on code not yet written (open gaps)

- ADR-0025 transaction decorator and `platform` schema: not built, Languages has no command; carried to the first command-bearing module.
- ADR-0027 removal ledger content: Languages holds no household content to remove; reconciliation test stays skipped.
- ADR-0023 "A change that also queues work shares one connection across two DbContexts": no queued work here.
- ADR-0026 decision 4 agent route group: no agent endpoint for Languages; none added.
- ADR-0024 DMARCH004 for module `.Contracts`: applies now to the new contracts assembly and must stay clean.
- Real-data copy: operator step (backup, restore into a copy, run the migration, check the row count of `languages.supported_languages`, run Down). Recorded in the evidence note; not executed here.

## Modules left for later pull requests

Auth, Calendar, Chats and Telegram, Documents, Family, HouseholdAssets, Inbox, Lists, MealPlanning, Responsibilities, Setup, Tasks (the 12 other lines of the baseline file). Each moves with its own change. Suggested order after Languages: Setup, HouseholdAssets, Inbox, Documents, then the large ones; the order is the owner's.

## Impact

`DomusMind.Application`, `DomusMind.Infrastructure` (Languages folder, DbContext, configuration, a core migration and snapshot), `DomusMind.Api` (Program.cs, controller removed), `DomusMind.slnx`, `architecture/modules-not-yet-moved.txt`, tests (`DomusMind.Api.Tests` Languages tests, `DomusMind.Infrastructure.Tests` decorator-chain naming test, ArchitectureTests; the only Application test change is a namespace update), sections 05, 08, 11.
