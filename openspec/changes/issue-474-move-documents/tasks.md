# Tasks

<!-- pdac-scope: none reason="Implementation checklist; product citations are bound in the proposal and design." -->

- [x] Pin existing Documents OpenAPI routes, methods, authorization and JSON model properties in tests.
- [ ] Inventory Documents tables, foreign keys and cross-module source references.
- [ ] Introduce the Documents Contracts ports and move cross-module consumers.
  - [x] Move the storage and write-lock ports; route Telegram import receipt, index reads and family index enrollment through Contracts ports.
  - [x] Route the household time zone used by document questions through a Contracts port implemented by Family.
  - [x] Route the Telegram import list through a Contracts port implemented by Chats.
  - [x] Move the Telegram answer evidence value into Documents Contracts.
  - [x] Move the synopsis generator and input protocol into Documents Contracts.
  - [x] Route the asset availability check through a Contracts port implemented by Household Assets.
  - [x] Route Family member reads for Documents access and group search through a Contracts port.
  - [ ] Move remaining direct document use-case and domain references from Telegram and Infrastructure.
- [ ] Move domain, use cases, persistence and background work to the Documents assembly.
  - [x] Move PDF text extraction, synopsis input and private storage with its deletion ledger into the module.
  - [x] Move the Documents background sweep workers into the module registration.
  - [x] Move the synopsis and index observation processing classes into the module.
  - [ ] Eliminate the temporary Application-to-Documents internal visibility when the remaining Documents types move.
  - [ ] Move the aggregate, handlers, DbContext consumers and background workers.
- [ ] Map one Minimal API endpoint per use case and remove the old controllers.
  - [x] Move the Telegram import-list query, response models and GET endpoint; pin its path and authorization metadata.
  - [x] Split synopsis GET and PUT into separate module use-case files and endpoints; pin their routes, models and authorization.
  - [x] Move document questions to a module use-case endpoint with its existing size limit.
  - [x] Move document deletion to a module use-case endpoint with its recovery-ledger behavior.
  - [x] Move the Documents pilot status query and GET endpoint into the module.
  - [ ] Move shared Documents HTTP models into module Contracts when their remaining consumers are moved.
- [ ] Generate the core and Documents migrations; test synthetic rows through Up and Down on PostgreSQL.
  - [x] Generate the Documents migration and test six tables with synthetic rows through Up and Down.
  - [ ] Remove the core mappings and scaffold its no-op model-removal migration once handlers use the module context.
- [ ] Register, migrate and map Documents in the host; remove the unmoved-module line.
- [ ] Update architecture sections 05, 08 and 11.
- [ ] Pass the Release solution build and all solution tests.
- [ ] Pass ProductShape, citations, OpenSpec and Markdown checks.

The proposal records the code-dependent gaps; evidence must close each item before completion.
