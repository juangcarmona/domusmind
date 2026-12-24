# Evidence for issue #448

Run on branch `claude/epic-442-knowledge` against the local pgvector container (`DOMUSMIND_TEST_POSTGRES`), all commands with `-m:1 --disable-build-servers -nodeReuse:false`.

## Commands and results

| Command | Result |
| --- | --- |
| `dotnet build DomusMind.slnx --configuration Release --no-incremental` | 0 errors, 0 warnings |
| `dotnet restore DomusMind.slnx --force` | 0 warnings |
| `dotnet test DomusMind.slnx --configuration Release` (second run, after the test fix below) | 0 failed. Agents.Host 11 passed 1 skipped; Api 274; AppHost 24; Application 563; Analyzers 34; Architecture 83; Domain 257; Infrastructure 414 passed 10 skipped; Knowledge 129; Platform 25 |
| `npx -y @prodshape/cli@0.22.0 validate` | 0 errors, 4 warnings (PRODUCT111 draft confidence, existing) |
| `npx -y @prodshape/cli@0.22.0 citations verify --provider openspec` | 963 citations current, 0 stale, 0 unresolved |
| `npx -y @prodshape/cli@0.22.0 citations verify docs/architecture` | 182 citations current, 0 stale |
| `npx --no-install arcshape validate --links --citations` | exit 0; only the existing PRODUCT105 and PRODUCT111 warnings |

## Test failure found and fixed in this slice

The first full run failed 47 of 129 Knowledge tests with PostgreSQL error 53300 (`too many clients already`). Each test creates its own database, so each had its own Npgsql pool, and the idle pooled connections of finished tests filled `max_connections` (100) of the shared server before the collection ended. Fix: the test databases use `Pooling = false` (`TestDatabases.cs`). After it, the project passes 129 of 129 alone and in the solution run. No production code changed.

## Warnings against the baseline

0 warnings against a baseline of 9 distinct warnings recorded in #447 (18 in #473). The baseline warnings were ASPIRE004 and NU1902 and NU1903 package advisories on `DomusMind.Deployment` and the AppHost. They did not appear in this run, even after a forced restore, so the drop is an environment effect (the advisory data was not reported) and not a fix. No new warning from the Knowledge or Removals projects or from an analyzer.

## Skipped tests and why

- `RealModelTests` (Agents.Host) and the real-model embedding test: need `DOMUSMIND_REAL_MODEL_ENDPOINT`, which was not set. The real-model round trip is not counted as done.
- 10 Infrastructure tests (Telegram live tests, YAKER live integration, documents pilot): need external services, existing skips.
- No Knowledge, Removals, Platform or Api test is skipped; PostgreSQL-backed tests ran.

## Claims checked against the code

Sections 05, 08, 11 and the knowledge components view were rewritten from the code: table names (`sources`, `passages`, `memory_entries`, `handoffs`, `handoff_entries`, `handoff_receipts`, `reconciliation_state`, ledger `records`), chunk size 1000, vector(768), `simple` full-text configuration, reciprocal rank constant 60, pool 100, limit 50, extraction limit 60 seconds, routes, migration order in `Program.cs`, the enabled ADR-0027 architecture test (the stale "skipped" gap row was removed). Two description errors were found and corrected while checking: the ledger table name and a "route group" claim (routes are plain paths).

## What counts toward acceptance

- Own assembly, schema, DbContext and ledger database: met (slice 1).
- Scope-first search with exact vector plus full text: met on synthetic English text.
- Memory types, handoffs, source recheck: met; approval authority is a recorded gap.
- Removal denial after restore, start and rebuild: met, including an end-to-end run of the real `Program.cs`.
- Extraction one at a time with a time limit: met for PDF.
- Not met: the real-model round trip, Open XML and OCR extractors, production queue and version-source adapters, real content (retention, approval authority and backup are not agreed).

## Gaps

The gap list is in the proposal and in section 11 ("Knowledge and memory slice (issue #448)"). The ADR-0025 transaction decorator remains open (carried from #473).
