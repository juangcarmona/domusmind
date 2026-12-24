# Evidence: issue #472 architecture analyzers (ADR-0024)

Branch `claude/epic-442-analyzers`, worktree `.claude/worktrees/epic-442-build`.

## Validation commands

| Command | Result |
| --- | --- |
| `dotnet build DomusMind.slnx --configuration Release -m:1 -nodeReuse:false` | Exit 0, 0 errors, 21 warnings (NuGet vulnerability advisories, ASPIRE004 on the analyzer project, RS1030 at `DomainTypeExposureAnalyzer.cs:74`, RS1037 at `ModuleReferenceAnalyzer.cs:11` and `OneHandlerPerFileAnalyzer.cs:14`). |
| First build attempt, default MSBuild node reuse | Aborted with `Internal CLR error (0x80131506)`; not reproduced on the single-node retry above. |
| `dotnet test DomusMind.slnx -m:1 -nodeReuse:false` | Exit 0. Per project: Api 192 passed / 5 skipped; Application 561 passed; ArchitectureAnalyzers.Tests 26 passed; ArchitectureTests 17 passed / 2 skipped; Domain 257 passed; Infrastructure 178 passed / 219 skipped. 0 failed. |
| `scripts/check-broken-architecture-fixture.sh` | Exit 0; the broken fixture fails with `DMARCH001 DMARCH006` as expected. |
| `npx -y @prodshape/cli@0.22.0 validate` | Exit 0, 0 errors, 4 warnings (PRODUCT105 on `BR-CHAT-ASSISTANT-READ-ONLY`; PRODUCT111 on three low-confidence drafts). Pre-existing, outside #472. |
| `npx -y @prodshape/cli@0.22.0 citations verify --provider openspec` | Exit 0; 57 documents, 35 bound, 22 exempt, 0 unclassified; 938 citations current. |
| `npx -y @prodshape/cli@0.22.0 citations verify docs/architecture` | Exit 0; 182 citations current, 0 stale, 0 unresolved. |
| `npx --no-install arcshape validate --links --citations` | Exit 0; valid arc42, 12 sections. |

## Acceptance checklist (issue #472)

| Item | Status | Evidence |
| --- | --- | --- |
| Command, query and handler types not public; handlers `internal sealed` | Covered | DMARCH001, `src/backend/DomusMind.ArchitectureAnalyzers/MessageAndHandlerVisibilityAnalyzer.cs`; rule ID in `ArchitectureRules.cs:11`; fixtures `tests/backend/DomusMind.ArchitectureAnalyzers.Tests/RuleFixtureTests.cs:20-71` |
| Domain entities not exposed by API or contract types | Covered | DMARCH004, `DomainTypeExposureAnalyzer.cs`; fixtures `RuleFixtureTests.cs:155-227` (member, return, base type, generic argument, clean cases) |
| No controllers in module assemblies | Covered | DMARCH005, `ModuleControllerAnalyzer.cs`; fixture `RuleFixtureTests.cs:243` |
| One handler per use-case file | Covered | DMARCH006, `OneHandlerPerFileAnalyzer.cs`; fixtures in `RuleFixtureTests.cs` (24 DMARCH001-006 fixture facts in total) |
| Module references only through `.Contracts` | Covered | DMARCH002, `ModuleReferenceAnalyzer.cs`; fixtures `RuleFixtureTests.cs:84-116` |
| Each rule has positive and negative compiler fixtures | Covered | `RuleFixtureTests.cs`, 26 analyzer tests passing |
| Deliberately broken fixture fails the build in CI | Covered | `tests/architecture-fixtures/BrokenFixture/BrokenUseCase.cs`; `scripts/check-broken-architecture-fixture.sh`; CI step `.github/workflows/backend-ci.yml:95` |
| Domain references no framework or infrastructure package | Covered | `tests/backend/DomusMind.ArchitectureTests/DomainPurityTests.cs:21-33` |
| Every command and query has exactly one registered handler | Covered | `tests/backend/DomusMind.ArchitectureTests/HandlerRegistrationTests.cs:33` |
| `LoggerMessage` event IDs unique | Covered | `tests/backend/DomusMind.ArchitectureTests/LoggerMessageEventIdTests.cs:11` |
| Every module project has analyzers attached | Covered | `tests/backend/DomusMind.ArchitectureTests/AnalyzerAttachmentTests.cs:8-31`; shared wiring `Directory.Build.props:9` |
| Unmoved-module list only shrinks | Covered | `tests/backend/DomusMind.ArchitectureTests/ModuleBaselineTests.cs:25`; baseline `architecture/modules-not-yet-moved.txt` |
| Existing violations fixed or narrowly suppressed | Covered | Register `architecture/suppressions.md` is empty; no `NoWarn` or severity downgrade (`SuppressionPolicyTests.cs:47`) |
| `docs/devops.md` describes the checks | Covered | `docs/devops.md:16` and `:21` |
| Section 08 describes the checks | Covered | `docs/architecture/08-crosscutting-concepts/architecture-enforcement.md`, linked from `08-crosscutting-concepts/README.md` |
| `dotnet build` and `dotnet test` pass | Covered | See the table above |

## ADR-0024 obligations

| Obligation | Status | Evidence |
| --- | --- | --- |
| 1. Analyzers `DomusMind.ArchitectureAnalyzers`, attached to every module and layer project | Covered | `Directory.Build.props:9`; analyzers DMARCH001 to 006 |
| 2. Architecture test project `DomusMind.ArchitectureTests`: domain purity | Covered | `DomainPurityTests.cs:21` |
| 2. DbContext maps only its own schema | Covered, vacuous today | `ModuleObligationTests.cs:28`; no module assembly exists yet |
| 2. Module domain folders reference no framework namespace | Covered, vacuous today | `ModuleObligationTests.cs:14` |
| 2. Logging marker text appears in no log or trace | **Missing (recorded gap)** | `tests/backend/DomusMind.ArchitectureTests/DeferredObligationTests.cs:9`, skipped: needs the ADR-0027 request pipeline, which does not exist |
| 2. Removal-ledger reconciliation (ADR-0027) | **Missing (recorded gap)** | `DeferredObligationTests.cs:14`, skipped: no module has removable content |
| 2. Handler registration, LoggerMessage uniqueness, analyzers attached, shrinking baseline | Covered | See the acceptance checklist |
| 3. Stable IDs, positive and negative fixtures, shown failing build | Covered | DMARCH001 to 006 in `ArchitectureRules.cs`; fixtures; broken-fixture CI step |
| 4. Narrow suppressions with rule, reason, owner, review date | Covered | `architecture/suppressions.md`, `SuppressionPolicyTests.cs:13-47` |
| 5. Rollout: module-scoped rules apply when modules move | Covered | `docs/architecture/08-crosscutting-concepts/architecture-enforcement.md`, Rollout section |

## Gaps and open items

1. **Two ADR-0024 obligations are not enforced yet:** the logging-marker test and the removal-ledger reconciliation test are skipped (`DeferredObligationTests.cs:9` and `:14`). They depend on ADR-0027 code that does not exist. The change records them as gaps, which task 3.8 allows, but the ADR obligation stays open.
2. **Module-scoped rules are vacuous today:** DMARCH001, 002, 003, 005 and 006 and the DbContext and domain-folder tests apply only once a module assembly exists. This is the rollout the ADR and issue specify, not a defect.
3. **Analyzer warnings:** RS1030 (`DomainTypeExposureAnalyzer.cs:74`) and RS1037 (`ModuleReferenceAnalyzer.cs:11`, `OneHandlerPerFileAnalyzer.cs:14`) are emitted by the analyzer project itself. They do not fail the build.
4. **Infrastructure tests:** 219 are skipped in `DomusMind.Infrastructure.Tests` and 5 in Api tests. These were not investigated in this run.
5. **Build stability:** the first Release build aborted with an internal CLR error under default node reuse. It passed on a single-node retry. Worth watching in CI.
6. **Pre-existing product warnings:** PRODUCT105 and PRODUCT111 warnings are outside #472.

## Verdict

All acceptance items of issue #472 are covered and all validation commands pass. ADR-0024 is not fully met: the logging-marker and removal-ledger obligations are open gaps (items 1 and 2 above).
