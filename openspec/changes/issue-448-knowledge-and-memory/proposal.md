# Proposal

<!-- pdac-scope: cited -->

## Why

Issue #448 builds the Knowledge module accepted in ADR-0021 and ADR-0023: passages with exact vector and full-text search, memory types, finite handoffs and restore-safe removals. The product model already states the behaviour (BC-KNOWLEDGE and the rules below); no Product Change is needed. Product behaviour is specified in this change's spec delta.

<!-- pdac:cite id="BR-SEARCH-ONLY-WITHIN-SCOPE" digest="sha256:93ba05eda81713cd5c5aa2bad211b980c46a40da38ffe877fbfdbaab03ff7b2d" -->

<!-- pdac:cite id="BR-MEMORY-IS-NOT-AUTHORITY" digest="sha256:f806318dae3f3cedab9b4a630d7a6b1c97445592c91c97c74e55848c21af6873" -->

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->

<!-- pdac:cite id="FR-AGENT-MEMORY" digest="sha256:93148217f100bfb09e936cd2d4f4282840805045e50f981dee295dd4f0b4caba" -->

## What Changes

- New assemblies `DomusMind.Modules.Knowledge` and `.Contracts` (schema `knowledge`, own `KnowledgeDbContext`, pgvector via `Pgvector.EntityFrameworkCore`, pinned).
- New assemblies `DomusMind.Modules.Removals` and `.Contracts`: the core-wide removal ledger (ADR-0027) in its own database `removals`, with a writer and reader contract.
- Passages, exact vector search plus full-text search, scope-first (`PermittedScope` creatable only by `ScopeResolver`).
- Memory entries by type, remembered handoffs, source recheck marking, expiry purge.
- Removal guard: reconciliation at start, after restore and after rebuild; reads closed until applied.
- Background extraction one document at a time with a time limit (PdfPig first; Open XML and Tesseract behind the same interface, see gaps).
- AppHost and `infra/dev-postgres` create the ledger database and role; endpoints for the web app and agents are mapped by the module (ADR-0026).
- Synthetic content only. The Rust engine keeps serving until results match (ADR-0020); no cutover here.

## Capabilities

### New Capabilities

- `knowledge-and-memory`

### Modified Capabilities

None.

## Open decisions of the issue, resolved from the docs

| Open decision | Answer | Source |
| --- | --- | --- |
| Durable denial mechanism | Core-wide ledger in a separate database (own cluster in production, separate database with its own role and logical backup in development); the command writes the ledger first, then commits; the owning module stops serving in the same transaction; knowledge reads check current permitted versions on each request; reconciliation purges or blocks at start, after restore and after rebuild; reads stay closed until the latest record is applied or if the ledger is unreadable | ADR-0027 decisions 1 to 6; ADR-0021 decision 6 |
| Refresh mechanism for memory | The docs (decision brief B4, FR-AGENT-MEMORY) leave this open: smallest reversible option taken, read the current source version through the owning module's contract on every read and mark a changed or removed source "check again" (see gaps) | ADR-0027 decision 2 (same check pattern); FR-AGENT-MEMORY |
| Is semantic top-k enough for a handoff | No: a handoff lists exact entry identifiers and is delivered complete or reported incomplete | BR-MEMORY-IS-NOT-AUTHORITY; UC-CONTINUE-AGENT-WORK |
| Storage and search technology | EF Core entities, pgvector exact search (no approximate index), PostgreSQL full-text through Npgsql | ADR-0021 decisions 1 and 4 |
| Assembly and schema | Own assembly, schema `knowledge`, own DbContext, history table in the schema | ADR-0023 decisions 1 to 3 |
| Where memory and handoffs live | In the core, not the agents database, so removals and restores reach them | ADR-0021 decision 5 |
| Embeddings | `IEmbeddingGenerator` through the core's local endpoint only | ADR-0021 decision 3; ADR-0028 decision 3 |
| Extraction | PdfPig, Open XML SDK, Tesseract in the module; one at a time with a time limit | ADR-0021 decision 8 |
| Re-index transaction | Passages replaced in the transaction that records the version | ADR-0021 decision 2 |
| Cross-module collaboration | Contracts and queue work, not in-memory events | ADR-0023 decision 2; ADR-0027 decision 7 |
| Retention, approval authority and backup obligations before real content | Not decided by the docs and not needed for synthetic content: recorded as a gap; nothing real is indexed | issue acceptance 4 |

## Docs silent: smallest reversible option, recorded as gaps

- Memory refresh: read-time source comparison (above). Event-driven or periodic refresh can be added later without changing the stored shape (source module, record, version).
- Home of the ledger: a new module `Removals` (ADR-0027 says core-wide, no module named); reversible by moving the contract.
- Chunk size (at most 1000 characters, cut at sentence ends, no overlap: a smaller first step, changed by configuration of the chunker only), full-text configuration (`simple`), embedding dimension (set by the configured model, default 768), rank fusion (reciprocal rank fusion, no collection-wide statistics so scope cannot leak): the component view leaves these to this issue; each is configuration and measured, not fixed, in evidence.
- Extraction time limit default 60 seconds, configurable (`Knowledge:ExtractionTimeLimit`); the limit holds even when an extractor ignores cancellation, and a run that outlived it never writes.
- Ledger backup: development uses a separate database and role; production needs a separate cluster or a logical dump taken apart (operator step, ADR-0027 decision 1), not executed here.
- Testcontainers (pgvector image) by default for module tests, `DOMUSMIND_TEST_POSTGRES` when set, with a throwaway database per test and a separate throwaway ledger database. Each agent should give its test run its own server or database names (lesson from #447).

## ADR obligations that depend on code not yet written (open gaps)

- ADR-0027 decision 3 for other modules: Documents, Family and the others do not write the ledger or expose a current-version contract yet; the ledger writer and `IPermittedVersionSource` contract are built here and wired to the Documents module only when it moves (ADR-0023 decision 5). Until then a synthetic in-test source stands in. The Rust engine and the Infrastructure DocumentDeletionLedger keep running.
- ADR-0027 decision 7 (queue between modules): Knowledge enqueues indexing work through the Platform queue; the ADR-0025 transaction decorator that shares a transaction across two DbContexts is not built (carried from #473): indexing replaces passages in one Knowledge transaction and enqueues through a shared connection test.
- ADR-0027 consequence "an architecture test lists the reconciling modules": added here for Knowledge.
- ADR-0021 decision 7 (agent context providers): built in #449 and #450; here only the core endpoints they call.
- ADR-0026 decision 4 agent route group: Knowledge maps one for passages, memory and handoffs.
- Real-model embedding quality (QR-KNOWLEDGE-RELEVANCE): measured on synthetic English text only; the Spanish and paraphrase thresholds are not met and are not claimed. The real-model round trip counts as done only if `DOMUSMIND_REAL_MODEL_ENDPOINT` actually ran it.
- Slice 2 gaps: the production `IIndexJobQueue` over the Platform queue is not wired (the Platform queue is internal to its module and exposes no enqueue or claim contract for other modules); the hosted service idles with an Information log until it exists. No module registers an `IPermittedVersionSource` or `IDocumentContentSource` yet, so production scope is empty until Documents moves. Open XML and Tesseract extractors are not built (PdfPig only). Embedding calls through `ILocalEmbeddings` are not recorded in `models.model_calls` (keyed by work item); the call is local-only and bounded. The real-model embedding test returns early without `DOMUSMIND_REAL_MODEL_ENDPOINT` and has not been run.
- Slice 3 gaps: (1) who holds the authority to accept a decision or result is not in the product model; the default `AnyMemberAuthority` lets every signed-in member accept and `IMemoryAcceptanceAuthority` is the seam for a stricter rule; agents have no accept route. (2) No module registers an `ISourceVersions` yet, so every entry with a source reads as "check again" in production until its owning module registers one (fail closed). (3) A session is named `session:{work item id}`; how a sender names a recipient session that does not exist yet is not decided, so a handoff is addressed to an actor string the sender already knows (a member, or an existing session). (4) An entry marked "check again" stays marked: there is no re-check action yet, the owner withdraws it and records a new one. (5) Expired entries are purged by any memory read and by the explicit purge; the periodic purge job belongs to the reconciliation hosted service of slice 4. (6) Entries without a model type split: types that need no acceptance are stored with state `accepted` and no accepter, to keep the three-state schema.
- Slice 4 gaps: (1) The ledger names a source by `SourceKind` and `SourceId`; the docs do not say what a kind is, so the smallest reversible rule is taken: the kind is the name of the owning module (`documents`), the same string Knowledge stores as `OwningModule` and as the memory `SourceModule`. (2) A ledger record blocks its source permanently: the ledger is append-only and the docs define no record that lifts a withdrawal, so a withdrawn (not retired) source also stays unpublishable until such a record exists. (3) After `--rebuild-knowledge-index` the owning modules must queue their current versions for indexing; no module does yet (same gap as the queue adapter of slice 2). (4) Reads call the ledger once per request to catch up; family volume makes that negligible and it is what makes a removal effective before the next read. (5) Separate PostgreSQL clusters for core and ledger (ADR-0027 decision 1) are a deployment matter: the code only refuses a ledger connection that names the core database. (6) The Development host failed `ValidateOnBuild` because `IIndexJobQueue` had no registration; `UnwiredIndexJobQueue` is the placeholder until the Platform adapter exists.
- Acceptance item 4 (retention, approval authority, backup before real content): not agreed in the docs; no real content is admitted.

## Impact

New: `src/backend/DomusMind.Modules.Knowledge*`, `DomusMind.Modules.Removals*`, tests, `DomusMind.slnx`. Changed: `DomusMind.Api` (composition, `Program.cs`), `DomusMind.AppHost`, `infra/dev-postgres`, `Directory.Packages.props` (Pgvector.EntityFrameworkCore, PdfPig), docs sections 05, 08, 11 and the knowledge components view. `architecture/modules-not-yet-moved.txt` is unchanged: both modules are born as assemblies.
