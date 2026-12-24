# Design

<!-- pdac-scope: none reason="Engineering design for ADR-0025; no product behaviour." -->

## Context

ADR-0025 (accepted) fixes the order logging, validation, transaction (commands only), handler. ADR-0001 keeps the mediator internal. ADR-0024 requires a marker-text test and unique `LoggerMessage` event IDs. `IValidator<T>` and `ValidationResult` exist in `Application/Abstractions/Validation` but nothing calls them. Each context throws its own exception with an error code, mapped by controllers to HTTP.

## Decisions

- Decorators are internal sealed classes in `Infrastructure/Messaging`: `LoggingCommandHandler<,>`, `ValidationCommandHandler<,>` and the query equivalents. Each implements the handler interface and wraps an inner one.
- The dispatchers compose the chain by hand: resolve the registered handler, wrap it in validation, wrap that in logging, then invoke. The order is a single code path, visible and tested.
- Validation resolves `IEnumerable<IValidator<TRequest>>`. With no validators it passes through. On failure it does not call the handler. The failure is surfaced by a request-validation exception carrying the `ValidationResult` errors (field codes only, no values); the global exception handler maps it to HTTP 400. Whether it keeps the existing `{ "error" }` shape or a field list is the smallest option chosen in implementation and recorded as an open gap.
- Logging uses `[LoggerMessage]` source-generated methods with unique event IDs: started is not logged; one completion message carries request type name, outcome (`success`, `validation_failed`, `failed`), elapsed milliseconds and correlation id (from `Activity.Current` trace id, else the HTTP trace identifier). Exceptions are logged by type name only, never message or request/response members, because messages can contain household text.
- Authorization is not in any decorator. Handlers keep it.
- Transaction decorator: ADR-0025 includes it for commands, but it needs the module DbContext sharing a connection with the `platform` schema (ADR-0018, ADR-0023), which does not exist yet. The smallest option is to build the chain without it now and add it in the change that creates the `platform` schema. This is recorded as an open gap, not silently dropped.
- Handler migration: new validators are introduced module by module, replacing handler-local shape checks; this change migrates one pilot slice to prove the path and leaves the rest as listed debt in section 11.
- The marker test sends a marker string through a command and a query whose handlers fail and succeed, captures all `ILogger` output and `ActivitySource` activities, and asserts the marker appears in none. A separate case covers a validator failure and a handler exception whose message includes the marker, to show what is and is not logged.

- Validation surfaces as `RequestValidationException`, not a returned result, because handlers return `TResponse` and no result type exists (ADR-0025 says the decorator "returns the validation error"; this is the equivalent).
- The global exception handler lives in `GlobalExceptionHandling.cs` so a test can host it. It suppresses ASP.NET's own exception diagnostics (they log the full message and stack), logs type names only, and uses the activity trace id as the 400 `traceId` so it matches the completion log entry. The 400 contract is `RequestValidationFailedResponse` in `DomusMind.Contracts`.
- `RenameList` 400 changed from `{ error }` to the validation body; the web client joins the error codes for `validation_failed`. Recorded in section 11.

## Risks / Trade-offs

- Reflection per dispatch stays (as today); a few extra calls are negligible at household volume.
- Exceptions thrown by handlers or libraries are the usual leak path; logging records the exception type only.
- Existing handlers still contain shape checks until migrated; double validation is harmless but listed as debt.
- Open gaps: transaction decorator deferred; validation-failure response shape; handler migration beyond the pilot; the removal-ledger test stays skipped until ADR-0027 content exists.

## Migration Plan

Land the decorators and dispatcher chain first with tests, then the marker test, then the pilot slice migration, then docs. Remaining modules move validation and logging with their module migration (ADR-0020). No data migration.
