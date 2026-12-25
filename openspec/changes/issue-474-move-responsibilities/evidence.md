# Evidence

<!-- pdac-scope: none reason="Execution evidence for an engineering move; product behavior is unchanged." -->

## Current state

The initial dependency inventory is recorded. The foreign-key and migration inventory is still pending. Implementation and validation are pending; the module has not moved. The architecture baseline must retain Responsibilities until the assembly, DbContext, endpoints and tests work together.

A Contracts assembly now defines `IResponsibilityAreaReader`. A temporary core-backed adapter implements it, and Household Assets validates responsible Area references through that port. The adapter must move into the Responsibilities assembly and use its own DbContext when the table moves. This is only one of several direct-read consumers.

Family's member activity and weekly grid handlers now use the same port for assignment and name projections. A PostgreSQL reader test checks household scoping and a primary owner assignment. The new adapter remains core-backed pending the schema move.

Chats and Telegram read scope, resource options, and audience projection now use the port for Area rows and ID checks. No Application code outside `Features/Responsibilities` directly queries `ResponsibilityDomain` through `Set<...>` at this point. The adapter still queries the core table and must be replaced with module persistence before the schema moves.

The first focused Telegram PostgreSQL test failed because its custom service fixture lacked the new port registration. After registering it, the focused Telegram and port tests passed (2 passed, 0 skipped). The full Release build after the Chats changes passed with zero warnings and zero errors.

After the final fixture change, the full Release solution build passed again with zero warnings and zero errors. OpenSpec citations verify reports 1041 current citations, and markdownlint reports zero issues in the four change Markdown files.

The Infrastructure test project passed alone against PostgreSQL: 430 passed, 0 failed, 10 existing conditional integration skips for unavailable external prerequisites. No additional missing port registration appeared in that project.

A Tasks-side `ResponsibilityDomainArchived` reaction has been added and registered. It clears Task and Routine Area references for the event's household and writes their domain events. The archive command now writes only the Area and its event; the synchronous event dispatcher performs the Tasks reaction before the command returns. This removes its direct cross-context write while preserving the immediate result in the current core context.

The focused reaction test passed (1 passed, 0 skipped). It checks that an archive event clears the matching household's Task and Routine, preserves another household's Task, records each clearing event once, and remains idempotent when delivered twice.

After the direct cleanup was removed, the three focused Application archive/reaction tests passed. Two new PostgreSQL archive tests cover the immediate result and rollback when the reaction fails. The dedicated test PostgreSQL container initially reported `Disk quota exceeded`; its stale throwaway databases were removed, and test-only storage was moved to a temporary directory on the same connection port. Both archive tests then passed with no skips. The full Release build passed with zero warnings and zero errors.

An attempted Contracts ID split was reverted. It compiled and its targeted tests passed, but the serial solution run caught `DomainPurityTests.Domain_project_references_no_package`: the core Domain project must have no project references. No architecture test or analyzer was weakened. The Area ID still lives in core Domain, and a compatible cross-context identity design remains an open gap for the module move.

The serial solution run on the attempted ID split completed with one architecture failure and no other test failures; several existing tests conditionally skipped unavailable live services. After the revert, both `DomainPurityTests` pass. The current source is being rebuilt before another full solution test run.

After the reaction was added, the full Release solution build passed with zero warnings and zero errors. The complete Application test project passed (564 passed, 0 failed, 0 skipped).

After this Family slice, the targeted Application test project built with zero warnings and zero errors. The 33 member-activity and weekly-grid tests passed. The five targeted Infrastructure PostgreSQL tests, including the new reader test, passed with no skips. The subsequent full Release build passed with zero warnings and zero errors.

The partial slice builds with `dotnet build DomusMind.slnx -c Release -m:1 --disable-build-servers -nodeReuse:false`: zero warnings and zero errors. The four `AssetPersistenceTests` pass against the supplied PostgreSQL connection. These results do not validate the requested module move, which remains open.

## Inventory

- The existing controller has thirteen HTTP actions.
- Responsibilities has one core table, `public.responsibility_domains`.
- Other context aggregates store `ResponsibilityDomainId` in Calendar, Household Assets, Lists and Tasks.
- `ResponsibilityDomainId` implements `IAggregateIdentifier` from the core Domain assembly. Moving the ID into Responsibilities.Contracts as-is creates a Domain-to-Contracts-to-Domain project cycle; making Domain reference Contracts also breaks `DomainPurityTests`. The ID and aggregate boundary needs a compatible type design before the module can move.
- The Area domain events still implement `IDomainEvent` in the core Domain assembly. Moving them directly into Responsibilities.Contracts would create the same project cycle; the event contract and domain adapter still need a separate design in the module move.
- Application handlers in Chats, Family and Household Assets directly query `ResponsibilityDomain` through the core DbContext. Calendar, Lists and Tasks use the shared Area ID type without querying the Area table.
- The current Responsibilities handlers query Family and membership through the core DbContext.
- The archive handler updates Tasks and Routines directly in the core context after archiving the Area. The product rule `BR-TASKS-ARCHIVED-AREA-CLEARED` requires both references to clear; the move still needs an event reaction and atomic save across module contexts.

## Open gaps

Every unchecked item in tasks.md remains open. No database migration or module endpoint validation result is claimed here.

## Checks run on the proposal

- `openspec validate issue-474-move-responsibilities --type change`: passed after adding `skip_specs: true` for the behavior-preserving move.
- `markdownlint-cli2 --no-globs 'openspec/changes/issue-474-move-responsibilities/*.md'`: passed with zero issues.
- ProductShape citations verification initially failed because the OpenSpec CLI was unavailable on `PATH`. With the pinned OpenSpec CLI installed under `/tmp` and its bin directory on `PATH`, OpenSpec citations passed (1040 current) and architecture citations passed (190 current).
- The first `openspec validate --all` run failed only for this new change because it had no spec delta or `skip_specs` metadata. With the metadata in place, the full run passed 37 items and failed none.
- `prodshape validate` passed with zero errors and four existing model warnings.
- The full solution test run failed. It encountered PostgreSQL `53300: sorry, too many clients already` while projects ran together, plus inotify limits and timeouts. Five Household Assets API tests exposed a missing `IResponsibilityAreaReader` registration in their custom test host; after adding it, all five passed in isolation against PostgreSQL. Existing integration tests also reported skips when their external prerequisites were absent. This does not meet the requested test gate.
- A final full Release build after the test-host fix passed with zero warnings and zero errors. The affected 33 Family, five Infrastructure PostgreSQL and five Household Assets API PostgreSQL tests passed in isolation with no skips.
