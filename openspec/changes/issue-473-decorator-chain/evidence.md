# Evidence: issue #473 decorator chain (ADR-0025)

Branch `claude/epic-442-decorator-chain`. Commits: `342b0bed` (chain), `c7d7f8b9` and `424227ac` (docs), then stage fix round 1 on top.
Runs use `-m:1 --disable-build-servers -nodeReuse:false`.

## Validation commands

| Command | Result |
| --- | --- |
| `dotnet build DomusMind.slnx --configuration Release -m:1 --disable-build-servers -nodeReuse:false` | Exit 0, 0 errors, 18 warnings (NuGet advisories, ASPIRE004). |
| `dotnet test DomusMind.slnx -m:1 --disable-build-servers -nodeReuse:false` | Exit 0, 0 failed. Api 193 passed / 5 skipped; Application 563 passed; ArchitectureAnalyzers.Tests 34 passed; ArchitectureTests 23 passed / 1 skipped (removal ledger); Domain 257 passed; Infrastructure 189 passed / 219 skipped (PostgreSQL-gated, `DOMUSMIND_TEST_POSTGRES` not set). |
| `npx -y @prodshape/cli@0.22.0 validate` | Exit 0, 0 errors, 4 warnings (PRODUCT111 draft-confidence, pre-existing). |
| `npx -y @prodshape/cli@0.22.0 citations verify --provider openspec` | Exit 0, 60 documents current, 938 citations current, 0 stale, 0 unresolved. |
| `npx -y @prodshape/cli@0.22.0 citations verify docs/architecture` | Exit 0, 182 citations current, 0 stale, 0 unresolved. |
| `npx --no-install arcshape validate --links --citations` | Exit 0; warnings only (PRODUCT105, PRODUCT111, pre-existing). |

## Acceptance checklist (issue #473)

| Item | Status | Evidence |
| --- | --- | --- |
| Logging records request type, outcome, duration and correlation through `LoggerMessage`; never content | Covered | `src/backend/DomusMind.Infrastructure/Messaging/RequestLog.cs:15-18` (EventId 2501, message has no content fields); `RequestChain.cs:58-93` (`RequestLogging.Run`, outcome and `Stopwatch` duration, failure logs type name only); `RequestChain.cs:181-184` (logger category). Tests: `tests/backend/DomusMind.Infrastructure.Tests/Messaging/DecoratorChainTests.cs:67-106`. |
| Validation decorator runs validators and returns the error without calling the handler | Covered | `RequestChain.cs:14-30` (`RequestValidation.Ensure` runs all validators, throws `RequestValidationException`); `RequestChain.cs:33-52` (command and query decorators call `Ensure` before `inner`). Tests: `DecoratorChainTests.cs:15-62`. HTTP mapping: `src/backend/DomusMind.Api/Program.cs:122` (400, no field values); `src/backend/DomusMind.Api/RequestValidationResponse.cs`; `tests/backend/DomusMind.Api.Tests/RequestValidationResponseTests.cs`. |
| Tests prove order: invalid command never reaches handler; logging wraps everything; no request text in logs | Covered | Order: `RequestChain.cs:151-154` and `173-176` (logging wraps validation wraps handler); ordering and missing-handler tests `DecoratorChainTests.cs:124-146`. Invalid command: `DecoratorChainTests.cs:15-35`. No-content: `DecoratorChainTests.cs:94-105`; marker test `tests/backend/DomusMind.ArchitectureTests/DeferredObligationTests.cs:67-92` (no longer skipped). |
| Authorization stays in handlers | Covered | `src/backend/DomusMind.Application/Features/Lists/RenameList/RenameListCommandHandler.cs:16`, `:44` (`IFamilyAuthorizationService`, `AccessDenied`); decorators contain no authorization. Test: `DecoratorChainTests.cs:146-160` (denied command reaches handler and is logged as failed). |
| Validation and logging moved out of handlers module by module | Partial (open) | Pilot only: `RenameList` (`RenameListCommandValidator.cs:5-12`, registered at `src/backend/DomusMind.Application/DependencyInjection/ApplicationServices.cs:303`; handler-local shape check removed in `342b0bed`; the base handler had no logger). Six other Application feature files still inject `ILogger`; other slices still check shape inline (`grep -rln "IValidator<" src/backend/DomusMind.Application/Features` returns 1 file). Recorded as debt in section 11 (`docs/architecture/11-risks-and-technical-debt/README.md:39`). The issue allows this to ride with module migration. |
| `dotnet build` and `dotnet test` pass | Covered | Section "Validation commands" above. |
| Section 08 describes the chain as current | Covered | `docs/architecture/08-crosscutting-concepts/README.md:42` ("Current chain ... logging wraps validation wraps the handler ... transaction step is deferred"); `:198` validation paragraph; dispatcher text in section 05 at `docs/architecture/05-building-block-view/README.md:57`. |

## ADR-0025 obligations

| Obligation | Status | Evidence |
| --- | --- | --- |
| 1. Order logging, validation, transaction (commands only), handler | Partial | Logging, validation and handler covered (`RequestChain.cs:151-176`). Transaction step not built: gap in section 11 (`docs/architecture/11-risks-and-technical-debt/README.md:37`), deferred until the `platform` schema. |
| 2. Chain built by our dispatchers; internal decorators; no package | Covered | `src/backend/DomusMind.Infrastructure/Messaging/CommandDispatcher.cs` and `QueryDispatcher.cs` delegate to `CommandChain`/`QueryChain` in `RequestChain.cs:137-180`; no new package in the diff `342b0bed --stat`. |
| 3. Order fixed and tested | Covered | `DecoratorChainTests.cs:124-146`; marker test `DeferredObligationTests.cs:67`. |
| 4. Authorization stays in handler | Covered | See acceptance table. |
| 5. Telemetry carries no household content | Partial | Chain logs no content (`RequestLog.cs`, `RequestChain.cs:58-93`). `EnableSensitiveDataLogging` is not set anywhere in `src`. Query-string redaction and Agent Framework telemetry settings were not reviewed in this change: gap. |
| 6. New decorator needs an ADR | Covered | No new decorator beyond the ADR-0025 set (logging, validation). |
| ADR-0024 logging-marker test | Covered at the chain and over HTTP | Chain: `DeferredObligationTests.cs` (log half; the trace half sees no activities because request tracing does not exist yet, gap in section 11). HTTP and exception path: `tests/backend/DomusMind.Api.Tests/GlobalExceptionHandlingTests.cs` (handler exception carrying the marker, validation failure; ASP.NET exception diagnostics suppressed in `GlobalExceptionHandling.cs`). |
| ADR-0024 removal-ledger reconciliation test | Open gap | `DeferredObligationTests.cs:94` is `Skip` until ADR-0027 ledger content exists (section 11, `11-risks-and-technical-debt/README.md:36`). |
| ADR-0024 unique `LoggerMessage` event IDs | Covered | `tests/backend/DomusMind.ArchitectureTests/LoggerMessageEventIdTests.cs`, passing in the ArchitectureTests run. |

## Stage fix round 1

- Exception path: the handler moved to `GlobalExceptionHandling.cs`; ASP.NET diagnostics suppressed; unhandled exceptions logged by type only; validation failure logs no Error entry. Tests: `GlobalExceptionHandlingTests.cs`.
- `RenameList` 400: contract `RequestValidationFailedResponse` in `DomusMind.Contracts/Errors`, declared in `[ProducesResponseType]`; web client `request.ts` shows the joined codes. Client impact recorded in section 11.
- `traceId` in the 400 body now equals the log correlation id.
- Section 08 error paragraph and design.md updated; BOM removed from `ApplicationServices.cs` line 1; Program.cs using churn removed.
- Not changed: the order test still proves logging-wraps-everything through the validation-failed and missing-handler tests (no start marker).

## Gaps (open, not blocking the chain itself)

1. Transaction decorator (ADR-0025 decision 1) waits for the `platform` schema.
2. ADR-0027 removal-ledger test is skipped (`DeferredObligationTests.cs:94`).
3. Validation and logging still live in handlers for every slice except `RenameList`; they move with each module (ADR-0020).
4. Validation response shape is minimal (`code`, `errors`, `traceId`); other contexts keep their own error bodies (section 11).
5. Telemetry review for query-string redaction and Agent Framework settings (ADR-0025 decision 5) is not part of this change.
6. PostgreSQL-gated Infrastructure tests (219) skipped in this run; the chain tests do not need PostgreSQL and run.

Done is not claimed for the module migration item, the transaction step, or the removal-ledger test.
