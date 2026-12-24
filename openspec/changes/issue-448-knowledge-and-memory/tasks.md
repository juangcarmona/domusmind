# Tasks

<!-- pdac-scope: none reason="Procedural implementation checklist for ADR-0021, ADR-0023 and ADR-0027; behaviour is in the spec delta." -->

Every command uses `-m:1 --disable-build-servers -nodeReuse:false` and `DOMUSMIND_TEST_POSTGRES='Host=127.0.0.1;Port=55447;Database=postgres;Username=postgres'`. Each slice is Red then Green and leaves build and tests passing. Build and test only affected projects inside a slice; the whole solution once at the end of a slice.

## 1. Module assemblies, schema and removal ledger store

- [x] 1.1 Red: architecture tests (non-zero scan counts) that `Knowledge` and `Removals` exist, have no controller, pass DMARCH rules, map only their schema; PostgreSQL migration tests for both contexts (`HasPendingModelChanges` false, `vector` extension, history table in schema).
- [x] 1.2 Create `DomusMind.Modules.Knowledge(.Contracts)` and `DomusMind.Modules.Removals(.Contracts)`, add to `DomusMind.slnx`; entities `sources`, `passages`, `memory_entries`, `handoffs`, `reconciliation_state`; `RemovalLedger` entity and `IRemovalLedger` implementation on database `removals`.
- [x] 1.3 Compose in `Program.cs` (register, migrate, map); AppHost and `infra/dev-postgres` add database and role `removals`; configuration key `ConnectionStrings:removals`.
- [x] 1.4 Red then Green: ledger writes name no content, record and read back by sequence, and the ledger database is not the core database.

## 2. Scoped search and indexing

- [x] 2.1 Red: `PermittedScope` creatable only by `ScopeResolver` (architecture test and compile-fail fixture); hidden-document test; empty and missing scope; replaced version; meaning-unavailable result; exact vector plus full-text ranking over synthetic passages.
- [x] 2.2 Green: `IPermittedVersionSource`, `ScopeResolver`, `KnowledgeSearch`, `PassageIndexer` replacing passages in one transaction with the source version, projections with `AsNoTracking()`.
- [x] 2.3 Red then Green (real-model test not run, see proposal gaps): extraction worker one at a time with time limit, chunker, PdfPig extractor on a synthetic PDF, local embedding generator via the core endpoint; one real-model test gated on `DOMUSMIND_REAL_MODEL_ENDPOINT`.
- [x] 2.4 Endpoints (web and agent route group) as one file per use case (ADR-0026) behind the ADR-0025 chain.

## 3. Memory types and handoffs

- [x] 3.1 Red: memory type rules (owner, audience, lifetime, source, private note visibility, proposal then accepted exact version), expiry purge, recheck marking on source change, listing without a model.
- [x] 3.2 Red: handoff complete or incomplete (expired, withdrawn, unreadable entry), exact entry ids, sender private notes excluded, acknowledgement is not approval or execution, corrected version must be received again, two sessions with different models (two fake identities).
- [x] 3.3 Green: implement the entities, handlers and endpoints; memory never returned as authority.

## 4. Removal guard and reconciliation

- [x] 4.1 Red: reconciliation at start, after a simulated older-schema restore and after rebuild; withdrawn, expired and retired sources stay denied; reads closed until applied; ledger unreadable closes reads; ledger record grants nothing; retired identity cannot be published, even before first publication; derived memory blocked with its source.
- [x] 4.2 Green: `RemovalGuard` hosted service and gate, rebuild command (`KnowledgeModule.RebuildIndexAsync`, `--rebuild-knowledge-index` on the Api), `IKnowledgeReadGate` used by search, memory and handoffs; enable the skipped ADR-0027 architecture test (list of reconciling modules).
- [x] 4.3 End-to-end run of the real `Program.cs` (WebApplicationFactory over the Api entry point, PostgreSQL, both databases) in `KnowledgeRemovalEndToEndTests`: publish a synthetic source, search, remove, restore the old schema, restart, confirm denied. It found that Development refused to start (no `IIndexJobQueue`); fixed with `UnwiredIndexJobQueue`.

## 5. Documentation, evidence and validation

- [ ] 5.1 Update sections 05, 08, 11 and the knowledge components view (tables and decisions of this issue, remove "not decided here" items now decided); check each claim against the code.
- [ ] 5.2 `evidence.md`: commands, results, warning count against the baseline, skipped tests with reasons, gaps above.
- [ ] 5.3 `dotnet build DomusMind.slnx --configuration Release` with no new warnings; `dotnet test DomusMind.slnx` with PostgreSQL tests running; ProductShape `validate`, `citations verify --provider openspec`, `citations verify docs/architecture`; `npx --no-install arcshape validate --links --citations`.
