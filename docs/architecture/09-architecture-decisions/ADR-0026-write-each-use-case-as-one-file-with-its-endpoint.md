---
id: ADR-0026
title: Write each use case as one file with its endpoint, inside its module
status: Accepted
date: "2026-12-24"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0026: Write each use case as one file with its endpoint, inside its module

The owner decided this on 24 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445). It supersedes [ADR-0005](ADR-0005-expose-a-rest-api-through-aspnet-core-controllers.md) for every module that has moved to its own assembly ([ADR-0023](ADR-0023-own-assembly-and-schema-per-new-module.md)).

## Context

Three accepted decisions do not fit together. [ADR-0005](ADR-0005-expose-a-rest-api-through-aspnet-core-controllers.md) puts controllers in `DomusMind.Api`, [ADR-0023](ADR-0023-own-assembly-and-schema-per-new-module.md) moves each module into its own assembly, and [ADR-0024](ADR-0024-enforce-architecture-with-analyzers-and-tests.md) keeps commands, queries and handlers internal. A controller outside the module cannot build a command that is internal to it.

Every handler must also change for the decorator chain ([ADR-0025](ADR-0025-run-commands-and-queries-through-a-fixed-decorator-chain.md)): today validation lives inside the handlers, and seven files hold more than one handler. The core has 169 handler files and 211 controller actions in 32 controllers.

## Decision

1. **One use case, one file, one handler.** The file holds the endpoint, the command or query, its validator and its handler. Request and response types used outside the module live in the module's `.Contracts` assembly; the others stay in the file.
2. **Endpoints are ASP.NET Core Minimal API endpoints declared in the use-case file.** Each module maps its own endpoints; `DomusMind.Api` only composes the modules and holds HTTP policy: authentication, ProblemDetails, OpenAPI and the web app fallback.
3. **What ADR-0005 required still holds:** a stateless REST API with JSON bodies, explicit request and response models, an OpenAPI document, and endpoints that only bind the request, dispatch one command or query and translate the result. Endpoints contain no domain or persistence logic.
4. **Handlers stay independent of HTTP.** A use-case file may also map an agent endpoint under the agent route group, sharing the same handler ([ADR-0022](ADR-0022-agents-pull-work-and-use-typed-core-tools.md)).
5. **The change happens module by module,** in the same change that moves the module to its own assembly. Until then, the module's controllers keep working under ADR-0005.

## Alternatives considered

- **Keep controllers in `DomusMind.Api`.** Commands and handlers would have to be public, which breaks the module boundary that ADR-0023 and ADR-0024 enforce.
- **Controllers inside each module.** It keeps the controller ceremony and spreads one use case over two files in two folders.
- **Separate files for command, validator and handler.** It is the current layout; one file keeps a use case readable in one place.

## Consequences

- All 211 actions are rewritten as module endpoints over time, one module per change.
- The OpenAPI document is generated from the endpoints; its paths and models must not change for the web app and the agents host.
- `AGENTS.md` no longer forbids Minimal APIs: they are the form of every moved module's endpoints.
- The analyzers forbid controllers in modules ([ADR-0024](ADR-0024-enforce-architecture-with-analyzers-and-tests.md)).

## References

- [ADR-0005](ADR-0005-expose-a-rest-api-through-aspnet-core-controllers.md), [ADR-0023](ADR-0023-own-assembly-and-schema-per-new-module.md), [ADR-0024](ADR-0024-enforce-architecture-with-analyzers-and-tests.md), [ADR-0025](ADR-0025-run-commands-and-queries-through-a-fixed-decorator-chain.md)
- [Lighthouse .NET profile: one-file use cases](../../profiles/dotnet/use-cases.md)
