# Proposal

<!-- pdac-scope: none reason="Engineering pipeline governed by accepted ADR-0025; no product behaviour changes." -->

## Why

The dispatchers resolve a handler and call it by reflection. There is no pipeline, so each handler repeats its own validation and logging, and nothing guarantees that validation runs first or that a request's text stays out of the logs (BR-HOUSEHOLD-CONTENT-PROCESSING). ADR-0025 decides on one fixed chain built by our own dispatchers.

## What Changes

- Add internal decorators around `ICommandHandler<,>` and `IQueryHandler<,>`: a logging decorator, then a validation decorator, then the handler.
- Build the chain explicitly inside `CommandDispatcher` and `QueryDispatcher`. No package, no assembly scanning.
- Logging uses `LoggerMessage` methods and records request type, outcome, duration and correlation, never request or response content.
- Validation runs every registered `IValidator<T>` for the request and returns the validation error without calling the handler.
- Authorization stays in handlers.
- Move validation and logging code out of handlers module by module (may ride with each module migration).
- Replace the skipped ADR-0024 marker test with a real one.
- Describe the chain as current in section 08 and update sections 05 and 11.

## Capabilities

### New Capabilities

None. No behaviour spec applies.

### Modified Capabilities

None.

## Impact

`DomusMind.Application/Abstractions` (validation result handling), `DomusMind.Infrastructure/Messaging`, DI registration, `DomusMind.ArchitectureTests`, application and infrastructure tests, section 05, 08 and 11 of the architecture. ADR-0025 wins where the issue text differs: the ADR chain also names a transaction decorator for commands.
