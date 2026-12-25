# Tasks

<!-- pdac-scope: none reason="Implementation checklist; product citations are bound in the proposal and design." -->

- [x] Pin existing Documents OpenAPI routes, methods, authorization and JSON model properties in tests.
- [x] Inventory Documents tables, foreign keys and cross-module source references.
- [x] Introduce the Documents Contracts ports and move cross-module consumers.
  - [x] Storage, write-lock, time zone, Telegram import list, answer evidence, synopsis protocol and Family roster ports.
  - [x] Asset availability goes through the Household Assets `IAssetReader` port already on main.
  - [x] Telegram group search, Telegram document import and indexing enrollment go through `IDocumentGroupSearch`, `IDocumentTelegramImports` and `IDocumentTelegramIndexing`.
  - [x] Telegram and Infrastructure no longer reference Documents use cases or domain types.
- [x] Move domain, use cases, persistence and background work to the Documents assembly.
  - [x] Aggregate and entities are internal to the module; the Application-to-Documents internal visibility is removed.
  - [x] Content index, index work, synopsis, access, answer evidence and write helpers moved and use `DocumentsDbContext`.
  - [x] Background workers register in `DocumentsModule`.
- [x] Map one Minimal API endpoint per use case and remove the old controllers.
  - [x] All 19 routes are mapped from the module; both controllers are deleted; paths, verbs, authorization, size limits and models are pinned in tests.
  - [x] HTTP models moved into module Contracts.
- [x] Generate the core and Documents migrations; test synthetic rows through Up and Down on PostgreSQL.
  - [x] Documents migration `20261225115216_MoveDocumentsIntoTheModuleSchema` tested through Up and Down with rows in six tables.
  - [x] Core mappings removed; no-op core migration `20261225161155_MoveDocumentsToDocumentsModule`.
- [x] Register, migrate and map Documents in the host; remove the unmoved-module line.
- [x] Update architecture sections 05, 08 and 11.
- [x] Pass the Release solution build and all solution tests.
- [x] Pass ProductShape, citations, OpenSpec and Markdown checks.

Open items, recorded in architecture section 11 and not closed by this move:

- [ ] The write lock and the actor fence still use the core connection and the Auth and Family tables.
- [ ] `DocumentFamilyMembers`, `DocumentFamilyTimeZoneReader` and `DocumentTelegramImportActivity` still live in Application.
- [ ] Rehearse the schema move and its rollback on a backup of production data (operator step).
- [ ] ADR-0025 transaction decorator is not built; Documents commands keep their current transaction handling.
