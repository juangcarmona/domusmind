# Evidence for issue #448

Branch `claude/epic-442-knowledge`, worktree `epic-442-build`. Commands ran with `-m:1 --disable-build-servers -nodeReuse:false` and `DOMUSMIND_TEST_POSTGRES` pointing at the local pgvector container `epic442-pg` (port 55447, up for 18 hours at the start of this run).

Verdict: **partial; the PR is scoped as partial**. Items 2 and 3 are met with recorded gaps, item 1 partly, item 4 is not met (no module registers a version source, content source or production queue; retention, approval authority and backup are not agreed). Several ADR obligations remain open (see Gaps).

## Commands and results

| Command | Result |
| --- | --- |
| `dotnet build DomusMind.slnx --configuration Release` | 0 warnings, 0 errors, exit 0 |
| `dotnet test DomusMind.slnx --configuration Release --no-build` | exit 0. Agents.Host 11 passed, 1 skipped (real-model); Api 274; AppHost 24; Application 563; ArchitectureAnalyzers 34; ArchitectureTests 86; Domain 257; Infrastructure 414 passed, 10 skipped (external services); Knowledge 132 passed, 1 skipped (real embedding model); Platform 25. 0 failed |
| `npx -y @prodshape/cli@0.22.0 validate` | 0 errors, 4 warnings across 868 artifacts (PRODUCT105 on `br-chat-assistant-read-only`; PRODUCT111 on three draft artifacts). All pre-existing, none in the Knowledge scope |
| `npx -y @prodshape/cli@0.22.0 citations verify --provider openspec` | 73 documents current (41 bound, 32 exempt, 0 unclassified); 963 citations current, 0 stale, 0 tampered, 0 unresolved |
| `npx -y @prodshape/cli@0.22.0 citations verify docs/architecture` | 182 citations current, 0 stale, 0 tampered, 0 unresolved |
| `npx --no-install arcshape validate --links --citations` | exit 0; "Valid arc42 documentation: 12 sections"; 182 ProductShape citations verified |

Web app checks (`npm run build`, lint, tests) do not apply: this change touches no web project.

Not re-run in this stage: `dotnet restore --force` and the architecture scan file-count check (see Gaps, lesson from #474).

## Warnings against the baseline

The Release build reports 0 warnings. The #447 baseline of nine distinct warnings (ASPIRE004, NU1902, NU1903 on `DomusMind.Deployment` and the AppHost) did not appear in this run. The drop is not a fix and is not claimed as one. No warning comes from the Knowledge or Removals projects or from an analyzer.

## Skipped tests and why

- `RealModelTests` (Agents.Host, `tests/backend/DomusMind.Agents.Host.Tests/RealModelTests.cs`) needs `DOMUSMIND_REAL_MODEL_ENDPOINT`, which is not set. The real-model round trip is **not** done.
- `LocalEmbeddingsTests` real-model test uses `RealEmbeddingFactAttribute` and is reported as Skipped without `DOMUSMIND_REAL_MODEL_ENDPOINT`. It is not evidence of a real-model run.
- 10 Infrastructure tests need external services (Telegram live, YAKER live integration, documents pilot). Existing skips, not introduced here.
- No Knowledge, Removals, Platform or Api test is skipped. The PostgreSQL-backed tests ran.

## Acceptance checklist (issue #448, focus of this PR)

| Item | Status | Citations and notes |
| --- | --- | --- |
| 1. Memory types define ownership, lifetime, provenance, scope, sharing and evidence dependencies; refresh semantics for operational database changes and human corrections | **Partly met** | Memory entries, states and expiry: `src/backend/DomusMind.Modules.Knowledge/Memory/MemoryEntries.cs:44,61`. Source change marks entries "check again": `Memory/SourceRecheck.cs:19-30`. Check-again entries withhold the body: `Memory/MemoryAccess.cs:31`. Gap: sharing is not a separate field, the refresh is read-time comparison only, and there is no re-check action (slice 3 gap 4). Human corrections are covered only through handoff re-receipt (test 3.2); the docs do not define operational database refresh semantics, so that part is an open gap |
| 2. Complete exact finite handoffs across two sessions or models without the sender's private notes (a private note cannot be listed in a handoff and is dropped on opening); acknowledgement is neither approval nor execution | **Met, with gap** | Sealing refuses a private note (`handoff.private_note_not_shareable`, `HandoffTests.A_private_note_cannot_be_listed_in_a_handoff`). Receiver lists exact entries, excludes expired, withdrawn and check-again entries: `Handoffs/HandoffReceiver.cs:73`; handoff domain: `Domain/Handoff.cs`; acknowledgement records receipt only: `src/backend/DomusMind.Modules.Knowledge.Contracts/KnowledgeMemoryContracts.cs:59-60`. Gap: how a sender names a recipient that does not exist yet is not decided (slice 3 gap 3) |
| 3. Expiry, withdrawal, revocation and retired sources stay denied after rebuilding indexes or restoring an older database | **Met, with gap** | Removal guard hosted service: `src/backend/DomusMind.Modules.Removals/` and `src/backend/DomusMind.Modules.Knowledge/Removal/RemovalGuard.cs:12`; rebuild command `src/backend/DomusMind.Api/Program.cs:158` calling `KnowledgeModule.RebuildIndexAsync` (`Knowledge/KnowledgeModule.cs:105`); end-to-end run of the real pipeline with a restored older schema: `tests/backend/DomusMind.Api.Tests/Knowledge/KnowledgeRemovalEndToEndTests.cs` (passed in the Api run). Gaps: no module queues re-indexing after rebuild; a withdrawn (not retired) source stays blocked until a lifting record exists: **a recorded deviation from BR-REMOVAL-SURVIVES-RESTORE** ("ordinary withdrawal still allows a new version"), see Gaps 10. Memory withdrawal writes the ledger first (`Memory/MemoryEntries.cs`, source kind `knowledge-memory`) and `RemovalReconciler` purges the entry again after an older backup is restored (`RemovalReconciliationTests.A_withdrawn_memory_entry_stays_withdrawn_after_an_older_backup_is_restored`). Ledger writers are serialized by an advisory lock so an incremental read never skips a record (`RemovalLedgerTests`). The module removal gate also covers memory and handoff writes. Only memory withdrawal and the core ledger tests write the ledger: no owning module (Documents, Family) does yet, so source removals are exercised through the ledger directly |
| 4. Reuse and integrate the synthetic candidate with current restricted retrieval and permanent retirement; agree retention, approval authority and backup obligations before real content | **Missing** | Synthetic path only. Approval authority defaults to `AnyMemberAuthority` (`Knowledge/Memory/AnyMemberAuthority.cs:10`), which the proposal records as a gap. Retention and backup are not agreed in the docs. No real content is admitted. Integration with the current restricted retrieval of other modules is not done: no module registers `IPermittedVersionSource` (`Knowledge.Contracts/KnowledgeSearchContracts.cs:13`) |

Open decision of the issue ("durable denial/refresh mechanism"): **decided from the docs**, ADR-0027 decisions 1 to 6. Ledger in a separate database `removals` with its own role: `infra/dev-postgres/init.sql:6-19`, `src/backend/DomusMind.AppHost/AppHost.cs:13,31`. Reconciliation at start, after restore and after rebuild, reads closed until applied: `Removal/RemovalGuard.cs:12`, `Program.cs:158`. Recorded in `proposal.md`.

## ADR and model obligations

| Obligation | Status | Evidence |
| --- | --- | --- |
| ADR-0021 decisions 1, 4: pgvector exact search and full-text | Met on synthetic English | `Search/` in the Knowledge module; Knowledge tests (132 passed, 1 skipped) |
| ADR-0021 decision 2: passages replaced in the transaction that records the version | Met | Indexer in the Knowledge module; Knowledge tests |
| ADR-0021 decision 3 and ADR-0028 decision 3: embeddings through the core local endpoint | Met, real-model run **not** done | `LocalEmbeddingsTests` real-model test is Skipped without the endpoint; `LocalEmbeddings` also refuses any endpoint whose kind is not Local, tested with a selection that wrongly allows a hosted one |
| ADR-0021 decision 5: memory and handoffs in the core | Met | Knowledge schema `knowledge` (ADR-0023) |
| ADR-0021 decision 6: reads check the current version | Met | `ScopeResolver`, `PermittedScope.cs:9` (internal, created only by the resolver) |
| ADR-0021 decision 8: extraction, one at a time with time limit | Met for PDF (PdfPig) | Extraction worker and time limit (`Knowledge:ExtractionTimeLimit`, default 60 seconds); Open XML and Tesseract **not built** |
| ADR-0023 decisions 1 to 3: own assembly, schema, DbContext | Met | `src/backend/DomusMind.Modules.Knowledge/`, `DomusMind.Modules.Knowledge.Contracts/`, `DomusMind.Modules.Removals/` in `DomusMind.slnx` |
| ADR-0023 decision 2 and ADR-0027 decision 7: contracts and queue work, not in-memory events | Partly met | `UnwiredIndexJobQueue` is the placeholder for the production `IIndexJobQueue` (ADR-0027 gap, slice 4 gap 6); the Platform queue exposes no enqueue contract |
| ADR-0023 decision 5: other modules register a version source when they move | **Open** | Documents, Family and the others do not register `IPermittedVersionSource` yet |
| ADR-0025 transaction decorator across two DbContexts | **Open** | Carried from #473; not built. Indexing uses one Knowledge transaction |
| ADR-0026 decision 4: agent route group | Met (plain route paths) | Knowledge endpoints, one file per use case |
| ADR-0027 decision 1: separate cluster or logical dump in production | Operator step | Code refuses a ledger connection whose host, port and database equal the core's by literal string comparison; `localhost` against `127.0.0.1` is not caught, so this is a weak guard and not proof of separation (slice 4 gap 5). Production backup not executed |
| ADR-0027 consequence: architecture test lists reconciling modules | Met | Enabled architecture test, `DomusMind.ArchitectureTests` (86 passed) |
| Product model `BR-SEARCH-ONLY-WITHIN-SCOPE`, `BR-MEMORY-IS-NOT-AUTHORITY`, `BR-REMOVAL-SURVIVES-RESTORE`, `FR-AGENT-MEMORY` | Met on the tested behaviour; citations verified (963 current) | `openspec/changes/issue-448-knowledge-and-memory/proposal.md` |
| QR-KNOWLEDGE-RELEVANCE (Spanish and paraphrase thresholds) | **Not met, not claimed** | Measured on synthetic English only |

## Decisions taken from the docs

- Assembly and schema: ADR-0023 decisions 1 to 3.
- Denial mechanism and refresh: ADR-0027 decisions 1 to 6, and ADR-0021 decision 6.
- Semantic top-k alone is not enough for a handoff: BR-MEMORY-IS-NOT-AUTHORITY, UC-CONTINUE-AGENT-WORK.
- The full list of smallest reversible choices (chunk size, `simple` full-text configuration, vector(768), reciprocal rank fusion, ledger module home, memory refresh by read-time comparison) is in `proposal.md` under "Docs silent".

## Operator steps not executed here

- Production ledger backup and separate cluster (ADR-0027 decision 1).
- `dotnet DomusMind.Api.dll --rebuild-knowledge-index` after a restore, once owning modules queue their versions.
- `DOMUSMIND_REAL_MODEL_ENDPOINT` run of `RealModelTests` and `LocalEmbeddingsTests` before the real-model round trip counts as done.

## Gaps (open, must be carried or closed before done)

1. Acceptance item 4: retention, approval authority and backup not agreed; no real content admitted; integration with current restricted retrieval not done.
2. Acceptance item 1: no sharing field; no operational database or human correction refresh semantics in the docs; no re-check action.
3. Real-model round trip not run (`DOMUSMIND_REAL_MODEL_ENDPOINT` unset). Spanish and paraphrase quality not measured.
4. ADR-0025 transaction decorator not built (carried from #473).
5. No module registers `IPermittedVersionSource`, `IDocumentContentSource` or a production `IIndexJobQueue`; rebuild has no re-index queue.
6. Open XML and Tesseract extractors not built (PdfPig only).
7. Closed: the non-zero file-count check of the scans holds (`KnowledgeSearchScopeTests.The_scan_sees_the_module_and_the_scope_type`).
8. Approval authority for memory: `AnyMemberAuthority` lets any signed-in member accept (slice 3 gap 1).
9. Handoff recipient naming for a session that does not exist yet (slice 3 gap 3).
10. Deviation: a withdrawn (not retired) source cannot be indexed again. BR-REMOVAL-SURVIVES-RESTORE allows a new version after ordinary withdrawal, but the ledger has no lifting record, and a lifting design must survive a full reconciliation. Until ADR-0027 adds a lifting kind, a corrected document uses a new source id (section 11).
11. ADR-0028 embedding calls are not recorded in `models.model_calls` (that table is keyed by work item). Stays an open gap.
12. `KnowledgeCaller.UserId` is the authentication identity (renamed from `Subject`); the first `IPermittedVersionSource` must map it to a member. The `household` memory audience is readable by every session actor, whichever member requested the work: taken as the meaning of "household", to be confirmed by a product decision.
13. Extraction cannot be killed: the timeout records the failure at once and the worker keeps its slot until the abandoned extraction ends; content above `Knowledge:MaxContentBytes` is refused. A stuck extraction blocks the queue until restart, and a clean host shutdown waits for it until the host shutdown timeout ends. The rebuild command must run with the API stopped.
14. The indexer locks the source row (`FOR UPDATE`) so a reconciler removal cannot leave orphan passages; no test forces that interleaving.

Write routes (record, edit, withdraw, seal, correct) answer 503 `knowledge.reads_closed` while the gate is closed, like the reads; `KnowledgeMemoryEndpointTests.Memory_and_handoff_reads_and_writes_answer_503_while_the_removal_ledger_is_unreadable` covers them.
