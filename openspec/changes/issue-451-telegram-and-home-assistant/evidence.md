# Evidence

## Scope and acceptance

Slices 1 to 5 are implemented (see the Slice 4 and 5 verification below); the sentence that follows describes slices 1 and 2. Operation now persists an independent record per Home Assistant connection and a reviewed operation record per connection in its own schema. Configured, enabled, authorized and verified remain separate facts. An unreviewed, changed or revoked operation is refused. Telegram and the Chats tools now use these records through `IHomeConversations` and `IHomeActions`. Everything runs against the simulated adapter only; no live Home Assistant was tested.

| Acceptance item | Evidence | Status |
| --- | --- | --- |
| API, MCP and event comparison | `design.md:11-24` | Documented; no installation tested |
| Unique reading with unit, source and observation time | `src/backend/DomusMind.Modules.Operation/HomeConnections.cs:62`; `tests/backend/DomusMind.Api.Tests/Operation/HomeIntegrationContractTests.cs:8` | Contract prototype only |
| Ambiguity and source substitution | `tests/backend/DomusMind.Api.Tests/Operation/HomeIntegrationContractTests.cs:31`; `tests/backend/DomusMind.Api.Tests/Operation/HomeIntegrationContractTests.cs:55` | Synthetic tests passed |
| Revocation and contract drift | `src/backend/DomusMind.Modules.Operation/Domain/HomeAssistantConnection.cs:37`; `src/backend/DomusMind.Modules.Operation/Domain/HomeAssistantConnection.cs:64`; `tests/backend/DomusMind.Api.Tests/Operation/HomeConnectionPersistenceTests.cs:40`; `tests/backend/DomusMind.Api.Tests/Operation/OperationMigrationPostgreSqlTests.cs:79` | Slice 1 passed, including PostgreSQL reload |
| Telegram receiver, actor/audience checks and confirmed actions | `design.md:7-9` | Decision preserved; integration absent |
| Per-home coverage and gaps | `src/backend/DomusMind.Modules.Operation/Domain/HomeAssistantConnection.cs:17-18,45-74,117-146`; `tests/backend/DomusMind.Api.Tests/Operation/HomeDiscoveryTests.cs:10-72` | Slice 2 passed with simulated discovery and PostgreSQL reload |

## Decisions and gaps

ADR-0017 keeps Telegram reception in the core. ADR-0022 requires work-bound typed tools with the core rechecking each grant; #450 / PR #487 remains separate. ADR-0023 keeps connection authority in Operation, and ADR-0028 keeps model calls in the core. BR-HOME-ACCESS and FR-HOME-READINGS require family authorization, classification, source age and explicit ambiguity. Slice 1 has a database migration for connection and operation authority. The remaining slices need family/member grant lookup, credential custody, coverage persistence, HTTP adapter, endpoint, Telegram/Chats connection and action receipt. It cannot be used in a running application. These are implementation gaps, not operator steps.

## Validation

- Focused Red: missing contract types; missing discovery method; and wrong-source test failed with `Expected: Unavailable; Actual: Available`.
- Slice 1 Red: `HomeConnectionPersistenceTests` failed compilation because `HomeAssistantConnection` and `OperationDbContext.HomeAssistantConnections` were absent.
- Slice 1 Green: 8 focused tests passed, including PostgreSQL migration, model parity, separate connection revocation and operation drift. `HomeAssistantConnection.cs:4-76`, `HomeAssistantConfigurations.cs:7-32`, `OperationDbContext.cs:11-12` and `20261225011017_AddHomeAssistantConnections.cs` are the production implementation.
- Slice 1 checklist: independent identity and permission `HomeAssistantConnection.cs:4-18,42`; per-operation review and verification `HomeAssistantConnection.cs:54-76`; durable schema `HomeAssistantConfigurations.cs:7-32`; PostgreSQL reload `OperationMigrationPostgreSqlTests.cs:79-110`; tasks tick `tasks.md:5`.
- Release solution build after Slice 1: 0 warnings, 0 errors.
- ProductShape validation: 0 errors, 4 existing product warnings across 868 artifacts.
- Prior full solution tests before Slice 1: 2,093 passed, 12 skipped, 0 failed across 11 test projects. Slice 1 affected tests used local PostgreSQL on port 55451.
- OpenSpec citations: 981 current, 0 stale or unresolved. Architecture citations: 187 current, 0 stale or unresolved.
- Markdown lint on all five change documents: 0 issues.

## Operator steps

None. Development verification used simulated adapters only. No live Home Assistant, Telegram bot, production host, credential or receiver was touched. No commit, push or PR was made because this worktree's git metadata is read only.

## Self-review

Slice 1 persists authority, but it has no runtime entry point yet. Its tests can fail for the intended reasons; the new Red test failed on missing model and DbSet. The remaining risks are per-member checks, the transport adapter and action idempotency. Slices 3 through 5 remain unchecked.

## Slice 2 verification

- Red: `HomeDiscoveryTests` failed compilation because `IHomeDiscoveryAdapter` was absent.
- Green: `HomeDiscoveryService.cs:6-21` applies simulated discovery to one connection; `HomeAssistantConnection.cs:45-74,119-146` preserves classification and restriction while marking vanished entities unavailable; `HomeAssistantConfigurations.cs:36-46` and the `AddHomeAssistantEntities` migration persist the per-connection catalogue.
- Eleven focused Operation tests passed with local PostgreSQL on port 55451, including migration parity and reload. The full Release solution suite passed: 2,099 passed, 12 skipped, 0 failed across 11 projects. Release build: 0 warnings, 0 errors. Discovery uses only synthetic entity identifiers. No operator steps are needed.
- Coverage is internal to Operation; Settings exposure and live adapter remain later slices. The prototype reading service still uses a separate in-memory model, so Slice 3 must resolve reads against the persisted aggregate.
- ProductShape: 0 errors, 4 existing warnings. OpenSpec citations: 981 current, 0 stale or unresolved; architecture citations: 187 current, 0 stale or unresolved. Markdown lint: 0 issues.

## Slice 3 verification

- Red: `PersistedHomeReadingTests.cs` failed compilation because `IHomeMemberReadGrant` did not exist. Green: six synthetic tests passed; the affected `DomusMind.Api.Tests` project passed 408 tests, 0 skipped, 0 failed, with local PostgreSQL on port 55451. Release solution build succeeded with 0 warnings and 0 errors.
- `PersistedHomeReadingService.cs:10-15` defines the current member grant port and reads within the Operation module, as required by ADR-0023 and the platform building blocks. `PersistedHomeReadingService.cs:23-45` resolves classified, present, unrestricted entities across independently reviewed connections and checks grants before reporting ambiguity. `PersistedHomeReadingService.cs:47-63` reloads the durable aggregate and rechecks both connection and member grants after the synthetic adapter returns. `PersistedHomeReadingService.cs:63-65` returns exact source, observation time and calculated age; no fixed staleness threshold is imposed. No additional persistence or migration was needed beyond the Slice 1 and 2 tables.
- `PersistedHomeReadingTests.cs:10-130` covers persisted source and age, in-flight revocation, denied member, ambiguity, changed grant, source substitution, unreachable source and future observation. The old in-memory contract prototype remains only for its existing tests; the persisted service is the production path for Slice 4 to wire into Chats and Telegram. The actual family grant lookup is a required Slice 4 integration gap. No live adapter or operator step was used.

## Slice 4 continuation assessment

Slice 4 remains open. The persisted reader requires `IHomeMemberReadGrant` and `IHomeReadingAdapter` (`PersistedHomeReadingService.cs:8-17`), but `OperationModule.cs:38-65` registers neither it nor its dependencies. The only grant implementations are synthetic test doubles (`PersistedHomeReadingTests.cs:130-148`). The Telegram grant parser permits Agenda, Tasks, Lists and Areas (`TelegramReadScope.cs:8-25`), while the Chats tool router has no home intent (`ChatAssistantContracts.cs:3-22`). Consequently no authorized Telegram or Chats request reaches the persisted reader; marking the slice complete would be inaccurate.

The governing decisions remain ADR-0017 (sole core Telegram receiver), ADR-0023 (Operation owns connection state), ADR-0026 (module use cases and endpoints), BR-HOME-ACCESS (manager opening, linked-member reads and conversation audience), and FR-HOME-READINGS (source and age in both conversations). The implementation still needs a durable manager-opened home grant, a bounded credential-backed adapter, a cross-module contract, and both conversation entry paths with audience rechecks. None of these can be inferred from `Configured` or `Enabled` alone. No operator step was performed.

Baseline validation for this continuation: Release solution build succeeded with 0 warnings and 0 errors. The affected Operation filter in `DomusMind.Api.Tests` passed 134 tests against local PostgreSQL on port 55451. These checks cover the existing implementation; no Slice 4 Red or Green test was added, so Slice 4 is not verified.

## Slice 5 continuation assessment

Slice 5 cannot be marked complete while Slice 4 is open. An isolated Red test for a single-use action receipt failed on a missing type, and a small in-memory implementation made two synthetic tests pass. Self-review rejected that implementation: caller-supplied confirmation and adult flags are not a trusted member decision, and an in-memory claim cannot prevent a second send across processes or restarts. The prototype and its tests were removed. The action path still needs a persisted, uniquely claimed confirmation tied to the requesting member, fresh home and entity authorization, a bounded adapter, and an explicit uncertain outcome that cannot be retried. ADR-0023 places this state and handler in Operation; ADR-0026 requires a use-case file and endpoint when an HTTP path is added. BR-HOME-ACCESS and FR-HOME-ACTIONS require one confirmation, adult web Chats only for security devices, and at-most-once dispatch. The current conversation paths and grant lookup are the prior Slice 4 dependency.

The Release solution build completed with 0 warnings and 0 errors. After removing the prototype, the affected Operation tests passed 134 tests, 0 skipped, 0 failed against local PostgreSQL on port 55451. These baseline checks do not establish Slice 5 behavior. No operator steps were taken, and neither Slice 4 nor Slice 5 is ticked.

## Module placement review

The architecture documents say the core holds access to Home Assistant (`platform-target-containers.md:56`) but assign no module. ADR-0017, ADR-0019, ADR-0022, ADR-0023 and ADR-0026 do not name Home Assistant either. The work stays in `DomusMind.Modules.Operation` (outbound connections, grants, confirmations); the gap is recorded in `docs/architecture/11-risks-and-technical-debt/README.md`. Review found no private data in code or tests (synthetic identifiers only), English only, every file under 300 lines.

## Slice 4 core-side part and what is left

- Red: `PersistedHomeReadingTests` (commit "test: Red, homes must be opened to the family before reading") failed compilation because `OpenToFamily` and `CloseToFamily` did not exist. Green: `HomeAssistantConnection.OpenedToFamily` with migration `AddHomeOpenedToFamily`; `PersistedHomeReadingService` filters on it and rechecks it after the adapter returns, so closing a home mid-read withholds the result. The Operation filter passed 137 tests against local PostgreSQL on port 55451. This implements the first bullet of BR-HOME-ACCESS (a manager opens the home).
- Not done, and why: (1) the production `IHomeMemberReadGrant` needs the family module's member link and the conversation audience (group versus private), and no public port exists between Family and Operation; (2) `TelegramReadScope.SupportedCapabilities` allows only Agenda, Tasks, Lists and Areas, and adding `Home` changes the grant schema and its consent text, which the documents do not specify; (3) the Chats router has no home intent, and routing questions to home tools is the typed-tool work of #450 (PR #487, not in main); (4) the manager's disclosure screen in Settings (what can be read, by whom, that answers sent to Telegram are kept) is not built. No behaviour was invented for these.
- Slice 5 is not started. It needs a persisted, uniquely claimed confirmation tied to the requesting member (an in-memory prototype was rejected earlier because it cannot give at-most-once across processes), the adult-only web-Chats rule for security devices, and Slice 4's grant lookup. Not ticked.

## Final validation (this revision)

Release build: 0 warnings, 0 errors. Full solution tests against local PostgreSQL on port 55451: 2,172 passed, 12 skipped, 0 failed across 11 projects (Api.Tests 411). ProductShape: 0 errors, 4 existing warnings. OpenSpec citations: 981 current. Architecture citations: 187 current. `openspec validate --all`: 31 passed, 0 failed. Markdown lint: 0 issues.

## Slice 4 and 5 verification

Both slices follow Red then Green (commits "test: Red, home reads reach members..." then "feat: read homes from Telegram and Chats through a public Operation port", and "test: Red, confirmed home actions..." then "feat: confirmed home actions, sent at most once..."). #450 / PR #487 was merged into this branch first (merge commit "merge: bring in typed agent tools from #450"), so this branch must be merged after #487.

### Slice 4: members read homes from Telegram and Chats

- Public port: `DomusMind.Modules.Operation.Contracts/HomeConversationContracts.cs` (`IHomeConversations`) and `IHomeMembers.cs`. The core implements `IHomeMembers` in `HomeMemberDirectory.cs` (Family feature); Operation never reads family tables.
- Production member grant: `FamilyMemberReadGrant.cs` (linked member of the asking household and a home opened to that household) used by `PersistedHomeReadingService.cs`; reading is filtered on the household that opened the home and rechecked after the adapter returns.
- Manager opening with disclosure: `ListHomes.cs`, `OpenHome.cs`, `CloseHome.cs`, `HomeDisclosure.cs` (seven statements from BR-HOME-ACCESS; a stale revision is refused), migration `AddHomeOpeningHousehold`. Tests: `HomeOpeningTests.cs`.
- Chats: typed tool `read_home` in `ReadHome.cs` (work token policy, tool allowlist, live lease, household derived by the core), catalogue entry in `AgentCatalogue.cs`, host tool in `ToolSet.cs`, owl skill `v3.md`. Tests: `HomeAgentToolTests.cs`, `ToolSetTests.cs`.
- Telegram: `TelegramHomeRequest.cs`, `TelegramHomeAnswers.cs`, admission in `TelegramInvocationAdmission.cs`, answer in `TelegramAnswerProducer.cs`; verified pairing, bound member and one current read grant are required and checked by `TelegramReadAuthority.cs`. Opening the home is the consent, so no new read capability was added to `TelegramReadScope`. Tests: `TelegramHomeReadPostgreSqlTests.cs` (real PostgreSQL), `HomeConversationReadTests.cs`.

### Slice 5: confirmed actions

- Persisted, single-use record: `Domain/HomeActionRecord.cs`, `Persistence/HomeActionConfiguration.cs`, migration `AddHomeActionOffers`. The revision is a concurrency token, so only one confirmation can claim an offer, in any process; the claim is saved before anything is sent.
- Behaviour: `HomeActions.cs`. An offer is shown first (nothing sent); only the requesting member confirms, in the same channel and conversation; authority (linked member, home opened, operations reviewed, entity present, classified, unrestricted, security rule) is checked again at confirmation and again after the claim; the home must answer a read before the offer is spent; a lost reply or a missing report is `Unknown` and never sent again; after a send the device-reported state is read and shown, never the requested state.
- Security devices: `HomeAssistantEntity.IsSecurity` (manager flag, security kinds, and the Home Assistant domain) refuses Telegram with a pointer to Chats in the web app and refuses non-adults; the agent route group has no confirm route (`OfferHomeAction.cs`); web confirm and cancel are in `HomeActionOffers.cs` and need the member's own session.
- Telegram: `confirm home action <code>` and `cancel home action <code>` by the same bound member in the same group, in `TelegramHomeRequest.cs` and `TelegramHomeAnswers.cs`.
- Tests: `HomeActionTests.cs`, `HomeActionPostgreSqlTests.cs` (six concurrent confirmations, exactly one send), `HomeAgentToolTests.cs`, `TelegramHomeActionPostgreSqlTests.cs`, `ToolSetTests.cs`, `OperationDbContextModelTests.cs`.

### Gaps recorded, not invented

- The operator assigns a configured connection to one household through the operator-only Operation route before its manager can open it. Unassigned and other-household connections are refused for opening, closing, reading and actions. Connection creation, credential custody, discovery trigger and the real Home Assistant HTTP adapter do not exist; the default adapter is unreachable and the simulated adapter is opt in (`Operation:HomeAssistant:Adapter=simulated`).
- No screen or endpoint to classify or restrict entities, and no Chats screen listing offers with Confirm and Cancel (the endpoints exist under `/api/home/action-offers`).
- Camera images are not implemented. Only English phrases are matched in Telegram ("what is the temperature in the kitchen", "turn off the living room lights"); other languages fall through to the existing paths.
- The documents do not give the offer lifetime, the report wait or the verbs: 10 minutes, five reads one second apart and turn on/off, open, close, lock, unlock are the smallest choices (`HomeActionOptions.cs`). No set-value verb and no one-confirmation group of devices.
- Telegram home questions still need an existing read grant on the pairing for admission; a grant for homes alone is not specified.
- Expired offers are kept (history); retention is not defined. A crash after the claim leaves the record claimed, which is treated as unknown.
- Model routing of home data is not specified; Owl is local only.

### Adversarial self-review

At-most-once: the claim is a compare-and-swap on the revision, saved before the send; a second claimer fails and answers already used; there is no retry path after a send. Adult-only: checked at offer and at confirmation, and a device that becomes a security device in between is refused; Telegram is refused at both points. Audience: an offer is bound to household, account, channel and conversation, so another member, another group or the web cannot confirm it. A finding fixed during review: a mislabelled lock or alarm (Home Assistant domain `lock.`, `alarm_control_panel.`, `camera.`, ...) now counts as a security device whatever its label.

## Household assignment follow-up

BR-HOME-ACCESS and ADR-0026 govern this follow-up. Red tests showed that an unassigned connection and one assigned to another household could reach opening. The operator-only `PUT /api/operation/homes/{connectionId}/assignment` assigns a configured connection once; reassignment to another household is refused. Assignment is persisted by `AssignHomeConnections`. Manager listing and opening, closing, reading, action offers and confirmation now check the assignment.
