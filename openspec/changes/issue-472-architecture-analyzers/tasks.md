# Tasks

<!-- pdac-scope: none reason="Procedural implementation checklist for ADR-0024; no product behaviour." -->

## 1. Analyzer project

- [x] 1.1 Create `DomusMind.ArchitectureAnalyzers` (netstandard2.0), add to `DomusMind.slnx`, with rule ID helper and a shared descriptor category.
- [x] 1.2 Attach it to every backend project and test project that needs it through a shared `Directory.Build.props`; verify a newly added project inherits it.
- [x] 1.3 DMARCH rule: command, query and handler types are not public; handlers are `internal sealed` (ADR-0001 interfaces).
- [x] 1.4 DMARCH rule: a module references another module only through its `.Contracts` assembly (module-scoped).
- [x] 1.5 DMARCH rule: domain entities and aggregates are not public outside their module (module-scoped).
- [x] 1.6 DMARCH rule: API and contract types never expose a domain type, including through members and base types.
- [x] 1.7 DMARCH rule: no controllers in module assemblies (module-scoped).
- [x] 1.8 DMARCH rule: a use-case file holds exactly one handler.
- [x] 1.9 Record the scoping of each rule (layer project now, or per module on move) and the stable IDs.

## 2. Fixtures

- [x] 2.1 Add `DomusMind.ArchitectureAnalyzers.Tests` with a positive and a negative compiler fixture for each rule.
- [x] 2.2 Add a deliberately broken fixture project outside the normal solution build.
- [x] 2.3 Add a CI step that builds the broken fixture and passes only if the build fails with the expected rule ID.

## 3. Architecture tests

- [x] 3.1 Create `DomusMind.ArchitectureTests` and add to `DomusMind.slnx`.
- [x] 3.2 Test: domain references no framework or infrastructure package.
- [x] 3.3 Test: every command and query has exactly one registered handler.
- [x] 3.4 Test: `LoggerMessage` event IDs are unique across the solution.
- [x] 3.5 Test: every module project has the analyzers attached.
- [x] 3.6 Test: the list of modules not yet moved to their own assembly only shrinks (checked-in baseline).
- [x] 3.7 Tests for module-dependent obligations, vacuous while no module exists: DbContext maps only its own schema; module domain folders reference no framework namespace.
- [x] 3.8 Tests for the logging marker (marker text appears in no log or trace) and removal-ledger reconciliation, or record each as a gap until the code it checks (ADR-0027, request pipeline) exists.

## 4. Existing violations

- [x] 4.1 Build with the rules enabled and list every violation. Result: the full solution build reports none, because the module-scoped rules do not run on layer projects. A regex scan of `DomusMind.Application` finds about 173 public handlers, 187 public commands and queries and a few multi-handler files; these are recorded as debt in section 11 and fixed per module on move.
- [x] 4.2 Fix each violation, or add a narrow suppression with rule, reason, owner and review date in the suppression register.
- [x] 4.3 Test that no blanket suppression (`NoWarn`, severity downgrade) exists for `DMARCH*` and that no suppression is past its review date.

## 5. Documentation and validation

- [x] 5.1 Describe the checks, rule IDs, suppression policy and rollout in section 08 of the architecture.
- [x] 5.2 Describe the CI checks and the broken-fixture step in `docs/devops.md`.
- [x] 5.3 `dotnet build DomusMind.slnx --configuration Release` and `dotnet test DomusMind.slnx` pass.
- [x] 5.4 ProductShape `validate`, `citations verify --provider openspec`, `citations verify docs/architecture` and arcshape validation pass.
