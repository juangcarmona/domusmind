# Design

<!-- pdac-scope: none reason="Engineering design for ADR-0021, ADR-0023 and ADR-0027; product behaviour is in the spec delta." -->

## Layout

- `DomusMind.Modules.Knowledge` (folders `Domain`, `Application`, `Infrastructure`, `Endpoints`; Domain is framework-free) and `DomusMind.Modules.Knowledge.Contracts` (`IPermittedVersionSource`, `PermittedVersion`, `KnowledgeEvents`, request/response models for the endpoints, `IKnowledgeSearch` for other modules).
- `DomusMind.Modules.Removals` and `.Contracts` (`IRemovalLedger`: `RecordAsync`, `ReadSinceAsync`, `ReadAllAsync`; record = source kind, source id, reason kind, removed at, retired flag; no content).
- One public composition class per module (`KnowledgeModule`, `RemovalsModule`), as in Languages and Platform.

## Data (schema `knowledge`, history table in the schema)

- `sources`: id, owning module, source id, current version, state (`published`, `withdrawn`, `retired`), updated at.
- `passages`: id, source ref, version, ordinal, place (page or section), text, `embedding vector(N)`, `tsv tsvector` (generated). No vector index; unique (source, version, ordinal).
- `memory_entries`: id, type, owner, audience, source (module, record id, version) nullable, state (`proposal`, `accepted`, `check_again`), accepted version and accepter, created, expires at, body.
- `handoffs` and `handoff_entries`: id, version, sender, recipient, objective, status, sealed at; listed entry ids (exact); `handoff_receipts` (acknowledgement only).
- `reconciliation_state`: last applied ledger sequence, applied at, status.
- Schema `removals` lives in database `removals` (separate connection string `ConnectionStrings:removals`).

## Search

`ScopeResolver.ResolveAsync(caller)` asks each registered `IPermittedVersionSource` for the versions the caller may read and returns `PermittedScope` (internal constructor, internal to the Knowledge assembly; the architecture test lists creators). `KnowledgeSearch.SearchAsync(PermittedScope, query)` first filters rows by (source, version) in the scope, then ranks inside that set only: exact `<=>` cosine distance and `ts_rank_cd` without collection statistics, fused by reciprocal rank. Embedding failure returns `SearchResult.MeaningUnavailable` with no passages. Queries are projections with `AsNoTracking()`. The guard blocks every read until reconciled.

## Removal guard

At start (hosted service, before reads open), after a restore (detected when the ledger's highest sequence is above `reconciliation_state` or the knowledge database identity changed) and after a rebuild (the rebuild command calls it), the guard reads the ledger, marks sources `withdrawn` or `retired`, deletes their passages, purges memory with that source, and stores the applied sequence. The ledger unreadable leaves the gate closed and logs an operator-level event. The retired list is also checked by source intake so a retired identity cannot be published.

## Memory and handoffs

Handoff open: load the exact entry ids, drop none silently; each entry must be unexpired, not `check_again`, not purged, and readable by the recipient (audience); any miss returns `Incomplete(missing ids)` without the unreadable entry content. Sender private notes are never listed unless named. Acknowledge writes a receipt only. Recheck: on read, `IPermittedVersionSource.CurrentVersionAsync` for the entry source; a difference sets `check_again`.

## Extraction

`IDocumentTextExtractor` (PdfPig first; Office and OCR behind the same interface), a `KnowledgeIndexWorker` claiming one platform queue item at a time with `CancellationTokenSource.CancelAfter(limit)`; failure is retryable through the queue. Chunking behind `IPassageChunker`.

## Tests

Module tests use Testcontainers pgvector or `DOMUSMIND_TEST_POSTGRES`; a separate throwaway database for the ledger. Scan tests assert a non-zero file count. Synthetic English content only, a deterministic fake embedding generator for most tests, plus one real-model test gated on `DOMUSMIND_REAL_MODEL_ENDPOINT`. A restore is simulated by dumping the knowledge schema, removing, restoring the dump and restarting the guard.

## Risks

Reconciliation cost grows with the ledger (family volume: negligible, measured). Exact search cost is measured on synthetic volume and reported. A hand-written migration for `vector`/`tsvector` is checked by `HasPendingModelChanges`.
