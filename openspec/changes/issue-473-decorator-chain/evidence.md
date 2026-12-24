# Evidence: issue #473 decorator chain (ADR-0025)

Branch `claude/epic-442-decorator-chain`.

## Validation commands

| Command | Result |
| --- | --- |
| `dotnet build DomusMind.slnx --configuration Release -m:1 --disable-build-servers -nodeReuse:false` | Exit 0, 0 errors, 18 warnings (NuGet advisories, ASPIRE004). |
| `dotnet test DomusMind.slnx -m:1 --disable-build-servers -nodeReuse:false` | 0 failed. Api 193 passed / 5 skipped; Application 563; ArchitectureAnalyzers.Tests 34; ArchitectureTests 23 passed / 1 skipped (removal ledger); Domain 257; Infrastructure 189 passed / 219 skipped (PostgreSQL-gated). |
| ProductShape `validate` | 0 errors, 4 pre-existing warnings. |
| `citations verify --provider openspec` | 938 current, 0 stale, 0 unresolved. |
| `citations verify docs/architecture` | 182 current, 0 stale, 0 unresolved. |
| `arcshape validate --links --citations` | Exit 0. |

## Acceptance checklist

| Item | Status | Evidence |
| --- | --- | --- |
| Invalid request never reaches its handler; all errors reported | Covered | `DecoratorChainTests` |
| Logging records type, outcome, duration, correlation; no content | Covered | `DecoratorChainTests`, marker test in `DeferredObligationTests` |
| Order logging, validation, handler; missing handler logged | Covered | `DecoratorChainTests` |
| HTTP 400 mapping without field values | Covered | `RequestValidationResponseTests`, `Program.cs` exception handler |
| Pilot slice | `RenameList` validator | `RenameListCommandValidator`, handler tests |
| Removal-ledger test | Open gap (ADR-0027) | section 11 |
