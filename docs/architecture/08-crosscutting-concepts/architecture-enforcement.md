---
title: Architecture enforcement
description: The Roslyn analyzers, architecture tests, suppression policy and rollout that keep the code inside the accepted architecture.
---

# Architecture enforcement

[ADR-0024](../09-architecture-decisions/ADR-0024-enforce-architecture-with-analyzers-and-tests.md) requires the architecture to be checked by the build, not by review alone. Two mechanisms do this: own Roslyn analyzers and an architecture test project.

## Analyzers

`DomusMind.ArchitectureAnalyzers` (netstandard2.0) is attached to every project by one shared [`Directory.Build.props`](../../../Directory.Build.props), so a new project inherits it without an edit. Only the analyzer project opts out. All rules are errors. Rule IDs are stable; a rule is never renumbered.

| ID | Rule | Scope today |
| --- | --- | --- |
| DMARCH001 | Commands and queries are not public; handlers are `internal sealed` ([ADR-0001](../09-architecture-decisions/ADR-0001-use-an-internal-application-mediator.md) interfaces). | Module assemblies |
| DMARCH002 | A module references another module only through its `.Contracts` assembly. | Module assemblies |
| DMARCH003 | Domain entities and aggregates are not public outside their module. | Module assemblies |
| DMARCH004 | API and contract types never expose a domain type, including through members, base types, interfaces and generic arguments. | `DomusMind.Api`, `DomusMind.Contracts` and module `.Contracts` assemblies |
| DMARCH005 | No controllers in a module assembly. | Module assemblies |
| DMARCH006 | A use-case file holds exactly one handler. | Module assemblies |

A module assembly is `DomusMind.Modules.<Name>` (its `.Contracts` assembly is not a module implementation). Today only layer projects exist, so rules 001 to 003, 005 and 006 are vacuous for existing code and start to apply to a module in the change that moves it into its own assembly ([ADR-0023](../09-architecture-decisions/ADR-0023-own-assembly-and-schema-per-new-module.md)). DMARCH004 applies now and found no violation.

Each rule has a positive and a negative compiler fixture in `tests/backend/DomusMind.ArchitectureAnalyzers.Tests`. A deliberately broken project, `tests/architecture-fixtures/BrokenFixture`, is outside `DomusMind.slnx`. The backend CI step runs `scripts/check-broken-architecture-fixture.sh`, which passes only if building it fails with DMARCH001 and DMARCH006.

## Architecture tests

`DomusMind.ArchitectureTests` checks what a compiler rule cannot:

- the domain references no framework or infrastructure package;
- every command and query has exactly one registered handler;
- `LoggerMessage` event IDs are unique across the solution;
- the analyzers are attached and no backend project opts out;
- the checked-in list [`architecture/modules-not-yet-moved.txt`](../../../architecture/modules-not-yet-moved.txt) only shrinks;
- a module DbContext maps only its own schema, and module domain folders reference no framework namespace (vacuous until a module exists).

## Suppression policy

A violation is fixed. If a fix is a broad refactor owned by a later issue, the smallest scope is suppressed with `[SuppressMessage]` whose justification holds reason, owner and review date, and the suppression is listed in [`architecture/suppressions.md`](../../../architecture/suppressions.md). Tests fail on a blanket `NoWarn` or severity downgrade for `DMARCH*`, on an in-source suppression missing from the register, and on a review date in the past. The register is empty.

## Rollout

Each module issue enables the module-scoped rules by moving the module into its own assembly and removing its line from the baseline file. There is no rule deadline.

## Open gaps

- The baseline file and suppression register live in `architecture/` at the repository root with the row format `| DMARCH### | location | reason | owner | yyyy-MM-dd |`; the ADR does not fix a location or format.
- Rule numbering and the scoping by assembly-name pattern are set here; the ADR lists the rules without IDs.
- The tests for the logging marker (marker text in no log or trace) and for removal-ledger reconciliation are skipped as recorded gaps until the [ADR-0027](../09-architecture-decisions/ADR-0027-keep-removals-in-a-core-wide-ledger.md) request pipeline and ledger code exist.
