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
| DMARCH001 | Commands and queries are not visible outside the assembly and handlers are `internal sealed` or nested non-public and sealed, judged by effective accessibility so types nested in a use-case class are checked ([ADR-0026](../09-architecture-decisions/ADR-0026-write-each-use-case-as-one-file-with-its-endpoint.md); [ADR-0001](../09-architecture-decisions/ADR-0001-use-an-internal-application-mediator.md) interfaces). | Module assemblies |
| DMARCH002 | A module references another module only through its `.Contracts` assembly. | Module assemblies |
| DMARCH003 | Domain entities and aggregates are not visible outside their module assembly (effective accessibility, nested types included). | Module assemblies |
| DMARCH004 | API and contract types never expose a domain type, including through members, base types, interfaces, generic arguments and constraints, and delegate signatures. | `DomusMind.Api`, `DomusMind.Mcp`, `DomusMind.Contracts` and module `.Contracts` assemblies |
| DMARCH005 | No controllers in a module assembly. | Module assemblies |
| DMARCH006 | A use-case file holds exactly one handler. | Module assemblies |

A module assembly is `DomusMind.Modules.<Name>` (its `.Contracts` assembly is not a module implementation). Rules 001 to 003, 005 and 006 run on every module assembly and the build is clean, with no suppression. They do not run on the modules still in `DomusMind.Application`, and start to apply to each of them in the change that moves it. The scope is deliberate: `DomusMind.Api` controllers need public commands, and [ADR-0024](../09-architecture-decisions/ADR-0024-enforce-architecture-with-analyzers-and-tests.md) makes the change per module. This is not a claim that the existing code conforms. `DomusMind.Application` holds public handlers and commands, and some files with several handlers; this is recorded as known debt in [section 11](../11-risks-and-technical-debt/README.md). DMARCH004 applies now and found no violation in the API, MCP and contract projects.

Each rule has a positive and a negative compiler fixture in `tests/backend/DomusMind.ArchitectureAnalyzers.Tests`. Deliberately broken projects under `tests/architecture-fixtures` are outside `DomusMind.slnx` and reference the real Application and Domain assemblies: `BrokenFixture` (DMARCH001 including a nested type, 003, 005, 006), `BrokenContractsFixture` (DMARCH004) and `BrokenReferenceFixture` (DMARCH002, a module referencing another module's implementation). The backend CI step runs `scripts/check-broken-architecture-fixture.sh`, which passes only if each build fails with its expected rule IDs. The fixture harness also fails a fixture that does not compile, so a typo cannot pass as a clean case.

## Architecture tests

`DomusMind.ArchitectureTests` checks what a compiler rule cannot. The test names below identify the evidence for the corresponding decisions in ADR-0024.

| Claim | Evidence |
| --- | --- |
| The shared domain has no framework or infrastructure dependencies. | [DomainPurityTests](../../../tests/backend/DomusMind.ArchitectureTests/DomainPurityTests.cs) |
| Module domain folders have no framework dependencies in Operation and Knowledge. | [OperationModuleTests](../../../tests/backend/DomusMind.ArchitectureTests/OperationModuleTests.cs), [KnowledgeAndRemovalsModuleTests](../../../tests/backend/DomusMind.ArchitectureTests/KnowledgeAndRemovalsModuleTests.cs) |
| A command or query in the Application layer has one registered handler. | [HandlerRegistrationTests](../../../tests/backend/DomusMind.ArchitectureTests/HandlerRegistrationTests.cs) |
| `LoggerMessage` event IDs are unique. | [LoggerMessageEventIdTests](../../../tests/backend/DomusMind.ArchitectureTests/LoggerMessageEventIdTests.cs) |
| Projects inherit the shared analyzer and individual projects cannot opt out. | [AnalyzerAttachmentTests](../../../tests/backend/DomusMind.ArchitectureTests/AnalyzerAttachmentTests.cs) |
| The unmoved-module inventory matches the feature folders and can only shrink. | [ModuleBaselineTests](../../../tests/backend/DomusMind.ArchitectureTests/ModuleBaselineTests.cs), [CI comparison against the base branch](../../../scripts/check-module-baseline-only-shrinks.sh) |
| `DomusMind.Modules.Languages` owns its schema, has no controller and remains in the solution with its Contracts assembly. | [LanguagesModuleTests](../../../tests/backend/DomusMind.ArchitectureTests/LanguagesModuleTests.cs) |
| Logs and traces exclude the request marker, and declared removable-content modules reconcile against the ledger. | [DeferredObligationTests](../../../tests/backend/DomusMind.ArchitectureTests/DeferredObligationTests.cs) |
| Documentation about the Languages move and the unmoved modules matches the code. | [ModuleDocumentationTests](../../../tests/backend/DomusMind.ArchitectureTests/ModuleDocumentationTests.cs) |

The module domain-folder checks are scoped to the modules named in the table. The composed application checks below cover handler registration and schema ownership across the API.

## Guardrails on the composed application

The tests in `tests/backend/DomusMind.Api.Tests/Guardrails` start the real `Program.cs` on PostgreSQL and inspect what it composes. A module is covered because the application uses it, not because a test names it.

| Rule | What it refuses |
| --- | --- |
| `handler-registration` | A command or query of any assembly of the API without exactly one registered handler |
| `module-schema` | A `DbContext` whose EF model maps a table outside its own schema, or maps its own SQL |
| `controller-action` | A new controller action; [ADR-0026](../09-architecture-decisions/ADR-0026-write-each-use-case-as-one-file-with-its-endpoint.md) puts endpoints in use-case files |
| `one-use-case-per-handler` | A handler class that implements several handler interfaces, which DMARCH006 does not see |
| `agent-route-tool` | A route of the agents host that neither requires a tool nor states why it needs none |
| `unmoved-source` | A new file in `DomusMind.Application` outside its abstractions |
| `undeclared-response`, `hidden-from-contract` | An operation that does not say what a success answers, or that the contract leaves out. The contract itself is compared with [`architecture/api-contract.txt`](../../../architecture/api-contract.txt) |
| `anonymous-refusal`, `role-refusal`, `household-boundary`, `access-refusal`, `access-admission` | An endpoint that answers a caller it should refuse, or refuses one it should admit |

A middleware branch that answers requests, a skipped guardrail and an endpoint that exists only in Production are refused without a list.

**Access.** [`architecture/endpoint-access.txt`](../../../architecture/endpoint-access.txt) declares who may call each endpoint and the source of that decision. An endpoint that is not declared fails, and the policy on the route must fit the audience. Real requests then check the declaration: an anonymous caller for every endpoint that is not public, a manager and a child for the ones reserved to the operator and the agents, and the manager of another household for every operation that names a household in its path, query or body. An audience narrower than the household needs its own refused caller, listed in [`architecture/refusal-cases.txt`](../../../architecture/refusal-cases.txt). `unreviewed` marks the endpoints nobody has decided yet.

**A new endpoint** therefore needs its line in the access list, its responses, and the updated contract (`GUARDRAILS_UPDATE_CONTRACT=1`). When the generated request is not valid for it, add a value to `SampleRequests`.

**Product.** `scripts/product-guardrails.mjs` reports stale test citations, rules without current evidence and recorded drift. It compares current evidence with [the list of known gaps](../../../architecture/known-product-gaps.txt) and reports new and resolved gaps. The list is the historical comparison baseline and can only shrink. New findings remain advisory so product decisions and their implementation can land in separate pull requests.

**Legacy source.** The list checker compares tracked C# line counts against the base branch separately for Auth and Telegram in the Application layer. A slice can reorganize or remove code at the same or a smaller total size. The count includes comments and whitespace. The composed application guardrail also checks for new source files in that layer.

**Known violations.** What exists today is listed in [`architecture/known-violations.txt`](../../../architecture/known-violations.txt) with an issue and a reason. A new violation fails and so does an entry that no longer applies. In a pull request, `scripts/check-guardrail-lists.mjs` also refuses a new entry, an audience widening without an active product rule, a new public endpoint without an accepted ADR, and the loss of a tested refusal. The rule authorizing an audience widening can be approved in an earlier PR. Reviewers check that the cited rule grants the new audience. [GuardrailsCanFailTests](../../../tests/backend/DomusMind.Api.Tests/Guardrails/GuardrailsCanFailTests.cs) exercises deliberate violations for registration, schema, pipeline branches, use-case count, agent tool declarations, access declarations and OpenAPI. The [list-checker tests](../../../scripts/check-guardrail-lists.test.mjs) exercise amendments to the versioned policy.

What they cannot see:

- Another household on a route that names a resource and no household, except in the Calendar cases.
- The operations under `household-boundary-unproven`: a check removed there goes unnoticed.
- The tools behind `/mcp`, which is one endpoint.
- Raw SQL in the code, and additional code offset by deletions in the same legacy slice.
- General discovery of commands that commit more than once. The [debt register](../11-risks-and-technical-debt/README.md) records the verified Setup command while the transaction step of [ADR-0025](../09-architecture-decisions/ADR-0025-run-commands-and-queries-through-a-fixed-decorator-chain.md) remains pending.
- A rule that is wrong or missing in the product model, and whether a test that cites a rule is a good test.
- A change to the guardrails themselves. Review them as protected code.

## Suppression policy

A violation is fixed. If a fix is a broad refactor owned by a later issue, the smallest scope is suppressed with `[SuppressMessage]` whose justification holds reason, owner and review date, and the suppression is listed in [`architecture/suppressions.md`](../../../architecture/suppressions.md). Tests fail on a `#pragma warning` for `DMARCH*` or a bare `#pragma warning disable` with no ID list, on an assembly-level or module-level `[SuppressMessage]`, on a `[SuppressMessage]` whose file and rule are not in a register row or whose justification does not repeat the row's owner and review date, on a `NoWarn`, a `dotnet_diagnostic.DMARCH*` downgrade or a category-wide `dotnet_analyzer_diagnostic` downgrade, and on a review date in the past. DMARCH002 reports at the first source file of the assembly, because a reference has no better location. The register is empty because nothing is suppressed, not because the rules ran on all code.

DMARCH002 is reported at the start of the first source file of the assembly, so no type-level `[SuppressMessage]` can cover it: it is effectively unsuppressible and is fixed by removing the reference. It is also dropped if that first file is generated code.

## Rollout

The `Platform` and `ModelGateway` modules (and the `Languages` module above) were born as module assemblies, so they are not in the baseline file: `PlatformModuleTests` and `ModelGatewayModuleTests` assert that each scan finds files and that the module maps only its own schema, and `AgentsHostTests` asserts that the agents host references only `DomusMind.Agents.Contracts` and `DomusMind.ServiceDefaults`.

Moved: `Languages`, `Setup`, `HouseholdAssets`, `Inbox`, `Responsibilities`, `Documents`, `Lists`, `MealPlanning`, `Tasks`, `Calendar`, `Family`. New modules, never in the baseline: `Operation`, `Platform`, `ModelGateway`, `Knowledge`, `Removals`. Not yet moved, per the baseline file: `Auth`, `Chats`.

Each module issue enables the module-scoped rules by moving the module into its own assembly and removing its line from the baseline file. There is no rule deadline.

## Open gaps

- The baseline file and suppression register live in `architecture/` at the repository root with the row format `| DMARCH### | location | reason | owner | yyyy-MM-dd |`; the ADR does not fix a location or format.
- The Languages move migration is tested against a throwaway database on a Testcontainers PostgreSQL server (pgvector image), or on the server named by `DOMUSMIND_TEST_POSTGRES` when that variable is set; see [section 11](../11-risks-and-technical-debt/README.md).
- `LanguagesModuleTests` also fails when module sources use core persistence, features, domain or shared contracts; the project reference to `DomusMind.Application` itself is a recorded gap (section 11).
- Rule numbering and the scoping by assembly-name pattern are set here; the ADR lists the rules without IDs.
