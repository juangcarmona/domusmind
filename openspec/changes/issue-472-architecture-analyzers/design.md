# Design

<!-- pdac-scope: none reason="Engineering design for ADR-0024; no product behaviour." -->

## Context

ADR-0024 (accepted) requires own Roslyn analyzers and an architecture test project. ADR-0001 defines the handler interfaces, ADR-0023 the module assemblies and `.Contracts` rule, ADR-0026 the use-case file with its endpoint and one handler, ADR-0027 the removal ledger. Today there are only layer projects (Api, Application, Contracts, Domain, Infrastructure, Mcp); module assemblies do not exist yet.

## Decisions

- `DomusMind.ArchitectureAnalyzers` is a netstandard2.0 analyzer project, referenced by every backend project as an analyzer through one shared `Directory.Build.props`, so new projects get it automatically. It recognises the ADR-0001 interfaces (`ICommand<>`, `IQuery<>`, `ICommandHandler<,>`, `IQueryHandler<,>`).
- Rule IDs use the prefix `DMARCH` and are stable and versioned: DMARCH001 messages and handlers not public, handlers `internal sealed`; DMARCH002 module references only through `.Contracts`; DMARCH003 domain entities and aggregates not public outside their module; DMARCH004 API and contract types do not expose a domain type; DMARCH005 no controllers in module assemblies; DMARCH006 one handler per use-case file. Final numbering is set in implementation and recorded in section 08.
- Severity is error. Rules that cannot hold in layer projects yet (001, 005, 006 for existing code; 002 and 003 without module assemblies) are scoped by assembly name pattern `DomusMind.Modules.*`, so they apply to a module when it moves. Rules 004 applies now.
- `DomusMind.ArchitectureTests` (xUnit) checks: domain references no framework or infrastructure package; each module DbContext maps only its own schema (vacuous until a module exists); module domain folders reference no framework namespace; marker text in no log or trace; removal-ledger reconciliation per module (vacuous until ADR-0027 content exists); unique `LoggerMessage` event IDs across the solution; exactly one registered handler per command and query; every module project has the analyzers attached; a checked-in list of modules not yet moved that may only shrink.
- Fixture tests use the Roslyn testing harness: per rule, at least one positive (diagnostic reported) and one negative (clean) case. A deliberately broken fixture project, excluded from the solution build, is compiled by a CI step that must fail with the expected rule ID.
- Suppressions: smallest scope, via `[SuppressMessage]` with justification text holding reason, owner and review date, plus an entry in one suppression register file. A test fails on any blanket `NoWarn` or `.editorconfig` severity downgrade for `DMARCH*`, and on expired review dates.
- Existing violations are found by enabling the rules, then fixed or suppressed narrowly, never silenced globally.

## Risks / Trade-offs

Analyzers are code with their own tests and versioned IDs. Existing handlers and controllers may fail rules 001 and 004; the owner accepted rework (ADR-0024). Where the docs are silent (exact ID numbering, suppression register format, `Directory.Build.props` vs per-project reference) the smallest option above is chosen and listed as an open gap.

## Migration Plan

Land the analyzer project and tests with rules in warning-free state for current code (fixes or suppressions in the same change), then wire CI. Module issues enable module-scoped rules as each module moves; no rule deadline.
