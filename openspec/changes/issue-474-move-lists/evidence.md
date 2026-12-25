# Evidence

<!-- pdac-scope: none reason="Implementation and verification record for a physical module move." -->

## Status

Proposal and dependency inventory started. Chats, Meal Planning, Inbox, Agenda, family timeline, weekly grid and the MCP confirmed-write coordinator now use narrow `DomusMind.Modules.Lists.Contracts` read ports. The Lists shopping-list subscriber reads recipe ingredients through `DomusMind.Modules.MealPlanning.Contracts`. The module assembly and schema move have not been completed. Do not deploy this change.

## Current dependency findings

- Lists has `shared_lists` and `shared_list_items` in the core context.
- Agenda, Family, Chats and Telegram, Inbox, Meal Planning and MCP reference Lists domain or application types. Several query Lists tables directly through the shared context.
- The current API is `ListsController` under `/api/shared-lists`; its operation metadata and notification behavior need a captured baseline before conversion.
- The Languages example has one read endpoint and one table; its code cannot be copied directly for this larger module.

## Open gaps

All unchecked items in `tasks.md` remain open. No missing product decision has been established; the remaining work is implementation and verification.

## Checks run on this draft

- `npx -y @fission-ai/openspec@1 validate issue-474-move-lists`: passed after adding valid change metadata and `skip_specs: true`.
- `npx -y markdownlint-cli2@0.23.3 'openspec/changes/issue-474-move-lists/*.md'`: passed with zero issues.
- ProductShape citations verification passed when both CLI packages were placed on the command PATH with `npm exec --package=@fission-ai/openspec@1 --package=@prodshape/cli@0.22.0`: 1041 current citations, none stale, tampered or unresolved. The initial standalone command reported PRODUCT069 because it could not find the OpenSpec CLI.
- `dotnet build src/backend/DomusMind.Application/DomusMind.Application.csproj -c Release -m:1 --disable-build-servers -nodeReuse:false --no-restore`: passed with zero warnings and errors.
- `dotnet test tests/backend/DomusMind.Application.Tests/DomusMind.Application.Tests.csproj -c Release --filter FullyQualifiedName~AssistantListReaderTests -m:1 --disable-build-servers -nodeReuse:false`: 1 passed, 0 failed, 0 skipped.
- `dotnet build DomusMind.slnx -c Release -m:1 --disable-build-servers -nodeReuse:false --no-restore`: passed with 0 warnings and 0 errors.
- `DOMUSMIND_TEST_POSTGRES='<worktree connection>' dotnet test DomusMind.slnx -c Release --no-build`: exited 0; 2570 passed, 12 pre-existing live-integration skips, 0 failed. No test was newly skipped or disabled.
- Focused `RequestShoppingListCommandHandlerTests` after the Meal Planning source port: 4 passed, 0 failed, 0 skipped.
- Focused PostgreSQL and in-memory `ConfirmedWriteCoordinator` tests after the Lists presence port: 8 passed, 0 failed, 0 skipped. The first run exposed an EF translation error from comparing `ListId.Value` in the query; comparing the mapped `ListId` fixed it.
- `ListsOpenApiContractTests` pins the current 23 Lists controller operations by path and verb: 1 passed, 0 failed, 0 skipped.
- The assistant projection test also asserts the serialized property names; its focused rerun passed.
- The latest Release solution build passed with 0 warnings and 0 errors. A concurrent full test run exhausted PostgreSQL clients (`53300`); a serial run passed every test body but exited 1 after the Knowledge test collection reported a cleanup `NpgsqlException`. This is a test-environment failure under investigation, not a passed full-suite gate.
- The Knowledge collection failure was an Npgsql read timeout during `DROP DATABASE ... WITH (FORCE)`. Inspection of the supplied test server found 573 idle UUID-named throwaway databases and three migration templates. The 573 throwaway databases were removed; the templates were retained. A temporary cleanup-timeout increase made the standalone Knowledge suite pass, then was reverted to keep this Lists change bounded.
- After cleanup, `dotnet build DomusMind.slnx -c Release -m:1 --disable-build-servers -nodeReuse:false` passed with 0 warnings and 0 errors. `DOMUSMIND_TEST_POSTGRES='<worktree connection>' dotnet test DomusMind.slnx -c Release --no-build -m:1 -nodeReuse:false` exited 0: 2572 passed, 12 pre-existing live-integration skips, 0 failed.
- Focused Agenda, family timeline and weekly-grid handler tests after the temporal port: 54 passed, 0 failed, 0 skipped. A PostgreSQL reader test passed with synthetic list and item rows after moving the temporal filter ahead of record projection to keep EF translation valid.
- The first full run after the temporal port found a custom MCP OAuth test host that registers Calendar handlers without calling normal Application registration. That host now registers `ITemporalListReader`; its focused test and the complete suite need a rerun.
- ProductShape validate: 0 errors and 4 existing model warnings; architecture citations: 190 current, none stale, tampered or unresolved. OpenSpec `validate --all`: 37 passed, 0 failed, with existing style warnings.
- These checks cover the Contracts port slice. No build or test run is claimed for a moved Lists module, because that code has not been written.
