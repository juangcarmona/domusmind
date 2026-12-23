---
id: ADR-0025
title: Run commands and queries through a fixed decorator chain
status: Accepted
date: "2026-12-23"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0025: Run commands and queries through a fixed decorator chain

The owner decided this on 23 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445). It extends [ADR-0001](ADR-0001-use-an-internal-application-mediator.md): the mediator stays internal, with no external framework.

## Context

The dispatchers resolve a handler and call it directly. There is no pipeline, so every handler repeats its own validation and logging, and nothing guarantees that validation runs before a change or that a request's text stays out of the logs, as the product requires. With more modules and more code written by agents, that repetition drifts.

## Decision

1. **Every command and query runs through the same chain, in this order:** logging → validation → handler.
   - **Logging** records the request type, outcome, duration and correlation, with `LoggerMessage` methods. It never records the content of a request or a response.
   - **Validation** runs the request's validators before the handler and returns the validation error without calling it.
2. **The chain is built by the dispatchers in our own code.** Each decorator is an internal class that wraps `ICommandHandler<,>` or `IQueryHandler<,>`. No package is added.
3. **The order is fixed and tested.** A test proves that an invalid command never reaches its handler and that logging wraps everything.
4. **Authorization stays in the handler,** because household permissions depend on the records the handler loads.
5. **A new decorator needs an ADR.** For example, a caching decorator is added only when a measured need appears.

## Alternatives considered

- **Keep validation and logging in each handler.** It is what drifts today.
- **MediatR pipeline behaviours.** ADR-0001 rules out an external mediator.
- **Decorators registered by a scanning library.** Assembly scanning hides the order; the dispatchers build it explicitly.

## Consequences

- Handlers lose their own validation and logging code; moving them is planned rework, one module at a time.
- Logs carry no household content by construction, which the architecture tests check ([ADR-0024](ADR-0024-enforce-architecture-with-analyzers-and-tests.md)).
- Every request pays for two extra calls, which is negligible at a family's volume.

## References

- [ADR-0001](ADR-0001-use-an-internal-application-mediator.md), [ADR-0024](ADR-0024-enforce-architecture-with-analyzers-and-tests.md)
- [Lighthouse .NET profile: composition and cross-cutting behaviour](../../profiles/dotnet/architecture.md)

<!-- pdac:cite id="BR-HOUSEHOLD-CONTENT-PROCESSING" digest="sha256:e4b8dd259463b3e22d475fca4b3b6b6fb073cf02ae90750278a31a6082ceca65" -->
