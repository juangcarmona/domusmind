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
| DMARCH001 | Commands and queries are not visible outside the assembly and handlers are `internal sealed` or nested non-public and sealed, judged by effective accessibility so types nested in a use-case class are checked ([ADR-0026](../09-architecture-decisions/ADR-0026-write-each-use-case-as-one-file-with-its-endpoint.md); [ADR-0001](../09-architecture-decisions/ADR-0001-use-an-internal-application-mediator.md) interfaces). | Module assemblies; active on `DomusMind.Modules.Languages` and `DomusMind.Modules.Setup` |
| DMARCH002 | A module references another module only through its `.Contracts` assembly. | Module assemblies; active on `DomusMind.Modules.Languages` and `DomusMind.Modules.Setup` |
| DMARCH003 | Domain entities and aggregates are not visible outside their module assembly (effective accessibility, nested types included). | Module assemblies; active on `DomusMind.Modules.Languages` and `DomusMind.Modules.Setup` |
| DMARCH004 | API and contract types never expose a domain type, including through members, base types, interfaces, generic arguments and constraints, and delegate signatures. | `DomusMind.Api`, `DomusMind.Mcp`, `DomusMind.Contracts` and module `.Contracts` assemblies |
| DMARCH005 | No controllers in a module assembly. | Module assemblies; active on `DomusMind.Modules.Languages` and `DomusMind.Modules.Setup` |
| DMARCH006 | A use-case file holds exactly one handler. | Module assemblies; active on `DomusMind.Modules.Languages` and `DomusMind.Modules.Setup` |

A module assembly is `DomusMind.Modules.<Name>` (its `.Contracts` assembly is not a module implementation). Four module assemblies exist today: `DomusMind.Modules.Languages` (with `DomusMind.Modules.Languages.Contracts`), the first module moved out of `DomusMind.Application`, `DomusMind.Modules.Operation`, a new module with no predecessor in the application layer, and `DomusMind.Modules.Knowledge` and `DomusMind.Modules.Removals`, also new ([ADR-0023](../09-architecture-decisions/ADR-0023-own-assembly-and-schema-per-new-module.md)). Rules 001 to 003, 005 and 006 run on all of them and the build is clean, with no suppression. They do not run on the modules still in `DomusMind.Application`, and start to apply to each of them in the change that moves it. The scope is deliberate: `DomusMind.Api` controllers need public commands, and [ADR-0024](../09-architecture-decisions/ADR-0024-enforce-architecture-with-analyzers-and-tests.md) makes the change per module. This is not a claim that the existing code conforms. `DomusMind.Application` holds public handlers and commands, and some files with several handlers; this is recorded as known debt in [section 11](../11-risks-and-technical-debt/README.md). DMARCH004 applies now and found no violation in the API, MCP and contract projects.

Each rule has a positive and a negative compiler fixture in `tests/backend/DomusMind.ArchitectureAnalyzers.Tests`. Deliberately broken projects under `tests/architecture-fixtures` are outside `DomusMind.slnx` and reference the real Application and Domain assemblies: `BrokenFixture` (DMARCH001 including a nested type, 003, 005, 006), `BrokenContractsFixture` (DMARCH004) and `BrokenReferenceFixture` (DMARCH002, a module referencing another module's implementation). The backend CI step runs `scripts/check-broken-architecture-fixture.sh`, which passes only if each build fails with its expected rule IDs. The fixture harness also fails a fixture that does not compile, so a typo cannot pass as a clean case.

## Architecture tests

`DomusMind.ArchitectureTests` checks what a compiler rule cannot:

- the domain references no framework or infrastructure package;
- every command and query has exactly one registered handler;
- `LoggerMessage` event IDs are unique across the solution;
- the analyzers are attached: the root `Directory.Build.props` is the only Directory.Build file, and no project or build file removes the analyzer or opts out;
- the checked-in list [`architecture/modules-not-yet-moved.txt`](../../../architecture/modules-not-yet-moved.txt) equals the feature folders still in `DomusMind.Application`; that it only shrinks is checked in CI by `scripts/check-module-baseline-only-shrinks.sh`, which rejects added lines against the base branch;
- `DomusMind.Modules.Languages` and its Contracts assembly exist, are in the solution, hold no controller and respect the reference rules (`LanguagesModuleTests`); `LanguagesDbContext` maps only schema `languages` and the core `DomusMindDbContext` no longer maps `supported_languages`;
- the module domain-folder rule (no framework namespace in a module `Domain` folder) has no subject yet, because the Languages module has no `Domain` folder; it becomes effective with the first module that has one;
- the documentation claims below match the code (`ModuleDocumentationTests`).

## Suppression policy

A violation is fixed. If a fix is a broad refactor owned by a later issue, the smallest scope is suppressed with `[SuppressMessage]` whose justification holds reason, owner and review date, and the suppression is listed in [`architecture/suppressions.md`](../../../architecture/suppressions.md). Tests fail on a `#pragma warning` for `DMARCH*` or a bare `#pragma warning disable` with no ID list, on an assembly-level or module-level `[SuppressMessage]`, on a `[SuppressMessage]` whose file and rule are not in a register row or whose justification does not repeat the row's owner and review date, on a `NoWarn`, a `dotnet_diagnostic.DMARCH*` downgrade or a category-wide `dotnet_analyzer_diagnostic` downgrade, and on a review date in the past. DMARCH002 reports at the first source file of the assembly, because a reference has no better location. The register is empty because nothing is suppressed, not because the rules ran on all code.

DMARCH002 is reported at the start of the first source file of the assembly, so no type-level `[SuppressMessage]` can cover it: it is effectively unsuppressible and is fixed by removing the reference. It is also dropped if that first file is generated code.

## Rollout

The `Platform` and `ModelGateway` modules (and the `Languages` module above) were born as module assemblies, so they are not in the baseline file: `PlatformModuleTests` and `ModelGatewayModuleTests` assert that each scan finds files and that the module maps only its own schema, and `AgentsHostTests` asserts that the agents host references only `DomusMind.Agents.Contracts` and `DomusMind.ServiceDefaults`.

Moved: `Languages`, `Setup`, `HouseholdAssets`, `Inbox`, `Responsibilities`. New modules, never in the baseline: `Operation`, `Platform`, `ModelGateway`, `Knowledge`, `Removals`. Not yet moved, per the baseline file: `Auth`, `Calendar`, `Chats`, `Documents`, `Family`, `Lists`, `MealPlanning`, `Tasks`.

Each module issue enables the module-scoped rules by moving the module into its own assembly and removing its line from the baseline file. There is no rule deadline.

## Open gaps

- The baseline file and suppression register live in `architecture/` at the repository root with the row format `| DMARCH### | location | reason | owner | yyyy-MM-dd |`; the ADR does not fix a location or format.
- The Languages move migration is tested against a throwaway database on a Testcontainers PostgreSQL server (pgvector image), or on the server named by `DOMUSMIND_TEST_POSTGRES` when that variable is set; see [section 11](../11-risks-and-technical-debt/README.md).
- `LanguagesModuleTests` also fails when module sources use core persistence, features, domain or shared contracts; the project reference to `DomusMind.Application` itself is a recorded gap (section 11).
- Rule numbering and the scoping by assembly-name pattern are set here; the ADR lists the rules without IDs.
- The test for the logging marker (marker text in no log or trace) is skipped as a recorded gap until the [ADR-0025](../09-architecture-decisions/ADR-0025-run-commands-and-queries-through-a-fixed-decorator-chain.md) decorator chain exists; the removal-ledger reconciliation test waits for the [ADR-0027](../09-architecture-decisions/ADR-0027-keep-removals-in-a-core-wide-ledger.md) ledger content. Both are listed in [section 11](../11-risks-and-technical-debt/README.md).
