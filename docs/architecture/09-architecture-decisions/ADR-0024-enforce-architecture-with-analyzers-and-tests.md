---
id: ADR-0024
title: Enforce the architecture with Roslyn analyzers and architecture tests
status: Accepted
date: "2026-12-23"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0024: Enforce the architecture with Roslyn analyzers and architecture tests

The owner decided this on 23 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445), accepting rework where existing code breaks a rule.

## Context

The rules in `AGENTS.md` and the accepted ADRs are checked only by review: no entity leaks into the API, handlers stay internal, the domain has no framework, modules talk through events. As the core gains modules ([ADR-0023](ADR-0023-own-assembly-and-schema-per-new-module.md)) and agents write more of the code, review alone lets these rules erode. The Lighthouse .NET profile already describes Roslyn rules and architecture tests for modular monoliths, but its rules assume its own handler interfaces and Minimal APIs.

## Decision

1. **DomusMind gets its own Roslyn analyzers,** `DomusMind.ArchitectureAnalyzers`, attached to every module and layer project, failing the build:
   - command, query and handler types are not public, and handlers are `internal sealed` (for the interfaces of [ADR-0001](ADR-0001-use-an-internal-application-mediator.md));
   - a module references another module only through its `.Contracts` assembly;
   - domain entities and aggregates are not public outside their module;
   - API and contract types never expose a domain type;
   - modules define no controllers; their endpoints are use-case files ([ADR-0026](ADR-0026-write-each-use-case-as-one-file-with-its-endpoint.md));
   - a use-case file holds exactly one handler.
2. **An architecture test project,** `DomusMind.ArchitectureTests`, checks what an analyzer cannot see:
   - the domain references no framework or infrastructure package;
   - each module's DbContext maps only its own schema;
   - the domain folders of a module assembly reference no framework or infrastructure namespace;
   - a marker text sent through a request appears in no log or trace;
   - every module with removable content reconciles against the removal ledger ([ADR-0027](ADR-0027-keep-removals-in-a-core-wide-ledger.md));
   - `LoggerMessage` event IDs are unique across the solution;
   - every command and query has exactly one registered handler, so a missing registration fails the tests instead of a request;
   - every module project has the analyzers attached, and the list of modules not yet moved to their own assembly only shrinks.
3. **Each rule has a stable ID, positive and negative compiler fixtures and a build that is shown to fail** when the rule is broken.
4. **Exceptions are narrow:** a suppression on the smallest scope, with the rule, reason, owner and review date. No blanket suppression.
5. **Rollout:** rules that fit today's layer projects are switched on first, and existing code that breaks them is fixed in planned changes. Rules that need module assemblies apply to each module when it moves.

## Alternatives considered

- **Adopt the Lighthouse analyzers as they are.** They recognise other handler interfaces than those of ADR-0001.
- **Architecture tests only.** They catch problems after the build; analyzers stop them in the editor and in the build.
- **Keep relying on review.** It is what lets the rules erode today.

## Consequences

- Some existing code will fail the new rules; fixing it is planned rework.
- The analyzers are code of their own, with tests and versioned rule IDs.
- Agents and people get the same immediate feedback from the build.

## References

- [Lighthouse .NET guardrails](../../profiles/dotnet/guardrails.md)
- [ADR-0001](ADR-0001-use-an-internal-application-mediator.md), [ADR-0004](ADR-0004-build-a-domain-centric-modular-monolith.md), [ADR-0005](ADR-0005-expose-a-rest-api-through-aspnet-core-controllers.md), [ADR-0023](ADR-0023-own-assembly-and-schema-per-new-module.md)
