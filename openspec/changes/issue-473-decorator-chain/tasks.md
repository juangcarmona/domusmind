# Tasks

<!-- pdac-scope: none reason="Procedural implementation checklist for ADR-0025; no product behaviour." -->

## 1. Red stage

- [x] 1.1 Write failing tests first: an invalid command never reaches its handler; the chain order is logging, validation, handler; no request text in captured logs.
- [x] 1.2 Run every build and test with `-m:1 --disable-build-servers -nodeReuse:false` from the first run.

## 2. Validation decorator

- [ ] 2.1 Add the internal command and query validation decorators resolving `IEnumerable<IValidator<T>>`.
- [ ] 2.2 On failure return the validation error through a request-validation exception and never call the handler.
- [ ] 2.3 Map the validation exception in the global exception handler to HTTP 400 without echoing field values.
- [ ] 2.4 Test: no validators passes through; one failing validator blocks the handler; all errors are reported.

## 3. Logging decorator

- [ ] 3.1 Add the internal command and query logging decorators using `[LoggerMessage]` methods with unique event IDs.
- [ ] 3.2 Record request type, outcome, duration and correlation; never request or response content or exception messages.
- [ ] 3.3 Test: outcome and duration for success, validation failure and handler exception; correlation is present.
- [ ] 3.4 Test: the existing unique `LoggerMessage` event ID architecture test still passes with the new messages.

## 4. Dispatcher chain

- [ ] 4.1 Build the chain explicitly in `CommandDispatcher` and `QueryDispatcher`: logging wraps validation wraps handler. No package, no scanning.
- [ ] 4.2 Keep `HandlerResolutionException` for a missing registration.
- [ ] 4.3 Test: logging wraps everything, including validation failure and a missing handler.
- [ ] 4.4 Test: the order is fixed (an ordering probe records logging, validation, handler).
- [ ] 4.5 Test: authorization still happens in the handler (a denied command reaches the handler and is logged as failed).

## 5. Marker test (ADR-0024 obligation)

- [ ] 5.1 Replace the skipped marker test in `DeferredObligationTests.cs` with a real test: a marker text sent through a command and a query appears in no captured log or trace, on success, validation failure and exception whose message contains the marker.
- [ ] 5.2 Keep the removal-ledger reconciliation test skipped and listed as an open gap (needs ADR-0027 ledger content).

## 6. Handler migration

- [ ] 6.1 Migrate one pilot slice: move its shape checks into an `IValidator<T>` and remove handler-local logging.
- [ ] 6.2 Register validators explicitly beside the handler registration.
- [ ] 6.3 List every slice not yet migrated as debt in section 11; each moves with its module (ADR-0020).

## 7. Documentation

- [ ] 7.1 Section 08 describes the chain (logging, validation, handler) as current, with the transaction step marked as deferred until the `platform` schema.
- [ ] 7.2 Update the validation paragraph in section 08 and the dispatcher text in section 05.
- [ ] 7.3 Section 11: close the marker-test gap; add gaps for the transaction decorator, validation response shape and unmigrated handlers.
- [ ] 7.4 Add an evidence note recording commands and results.

## 8. Validation

- [ ] 8.1 `dotnet build DomusMind.slnx --configuration Release -m:1 --disable-build-servers -nodeReuse:false` passes.
- [ ] 8.2 `dotnet test DomusMind.slnx -m:1 --disable-build-servers -nodeReuse:false` passes.
- [ ] 8.3 ProductShape `validate`, `citations verify --provider openspec`, `citations verify docs/architecture` and `arcshape validate --links --citations` pass.
