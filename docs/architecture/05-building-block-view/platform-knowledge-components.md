---
title: Knowledge module components
description: Accepted C4 component view of the knowledge module inside the core, decided with the owner on 23 December 2026.
---

# Knowledge module components (C4 level 3)

**Accepted target, partly built.** Accepted by the owner on 23 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445); search, passage indexing, extraction, agent memory, handoffs and the removal guard were built in [#448](https://github.com/juangcarmona/domusmind/issues/448) (marked "Built" below). Knowledge is a module of the core, not a separate program ([ADR-0017](../09-architecture-decisions/ADR-0017-platform-containers.md)). It is the assembly `DomusMind.Modules.Knowledge` with its own schema and DbContext ([ADR-0023](../09-architecture-decisions/ADR-0023-own-assembly-and-schema-per-new-module.md)). [ADR-0021](../09-architecture-decisions/ADR-0021-build-knowledge-on-dotnet-libraries.md) records the libraries.

```mermaid
flowchart TB
    accTitle: Components of the knowledge module
    docs["Household Documents module<br/>publishes and removes versions"]
    others["Other modules<br/>Agenda, assets, lists"]
    api["Module endpoints<br/>for the web app and for agents"]
    queue["Core queue"]
    gateway["Model endpoint<br/>local embedding model"]
    coredb[("Core database<br/>knowledge schema, pgvector")]
    ledgerdb[("Removal ledger")]

    subgraph knowledge["DomusMind.Modules.Knowledge"]
        sources["Source intake"]
        extraction["Text extraction"]
        indexing["Passage indexing"]
        search["Scoped search"]
        facts["Remembered facts"]
        memory["Agent memory and handoffs"]
        contacts["Contacts and connections"]
        removals["Removal guard"]
    end

    docs -- "domain events" --> sources
    others -- "domain events" --> contacts
    sources --> queue
    queue --> extraction
    extraction --> indexing
    indexing -- "embeddings" --> gateway
    indexing --> coredb
    api --> search
    api --> facts
    api --> memory
    search --> coredb
    facts --> coredb
    memory --> coredb
    contacts --> coredb
    removals --> ledgerdb
    removals -- "purges and blocks" --> coredb
    search -. "reads open only after" .-> removals
```

| Component | Status | Responsibility |
| --- | --- | --- |
| Source intake | Partly | Receives a published, permitted version or a removal from another module through domain events, records it and queues the indexing work in the same transaction. A permanently retired source cannot be published again. |
| Text extraction | Partly | Reads PDF, Word, Excel and PowerPoint, and runs OCR on scans, as background work: one document at a time, with a time limit. |
| Passage indexing | Built | Splits the text into passages, computes embeddings with a local model and writes passages with their source, version and place. A new version replaces the old passages in one transaction. |
| Scoped search | Built | Accepts only a permitted scope created by the scope resolver, fixes the sources and versions before matching, then ranks by meaning (exact vector search, no approximate index) and text. If meaning-based search cannot run, it says so and returns no text matches instead. Each claim carries its classification and source. |
| Remembered facts | Not built | Keeps the short facts members told an agent, with who they are for, how long they last, and who changed or removed them. |
| Agent memory and handoffs | Built | Keeps each agent's working notes with owner, type, source, audience and end date, and sealed handoffs addressed to a recipient. A note whose source changed is marked to be checked again. |
| Contacts and connections | Not built | Keeps household contacts and the links between records of other modules, without changing those records. |
| Removal guard | Built | Reconciles the module against the core-wide removal ledger ([ADR-0027](../09-architecture-decisions/ADR-0027-keep-removals-in-a-core-wide-ledger.md)): purges or blocks passages, summaries and memory derived from a removed source. After a start, a restore or a rebuild, reads stay closed until the latest removal has been applied. |

## Agents and knowledge

Agents call the typed core tools under a live work token. The remembered-facts tool searches the topic of an accepted fact after filtering by the request's current audience. A private Chats request can read the member's own personal facts and family facts. Verified Telegram family planning can read family facts. Results exclude expired and removed entries. An old match contributes only a confirmation flag. The native Telegram planner consults facts after interpreting the proposed Agenda action, and the delivery adapter resolves the same fact versions just before sending its reminders.

Agents call typed tools through the core. Gecko's private home reference tools derive the family and account from the live Chats request. Only the original member-authored statement can teach the reference. Earlier teaching statements are excluded from model context so the agent must consult the current fact.

A private home reference holds the account, family, source request, confirmation time and exact catalogue identity. The recall tool returns a fact reference. The home-reading tool resolves the exact device from it, then checks the reference and the current home disclosure around the live read. Undo writes to the removal ledger before clearing the fact. The Chats list and Undo run without a model.

## Built in #448

Assemblies: `DomusMind.Modules.Knowledge` (+ `.Contracts`) with schema `knowledge` in the core database and its own `KnowledgeDbContext`; `DomusMind.Modules.Removals` (+ `.Contracts`) with the ledger in a separate database `removals`, its own role and `RemovalsDbContext` ([ADR-0027](../09-architecture-decisions/ADR-0027-keep-removals-in-a-core-wide-ledger.md) decision 1). `Program.cs` registers, migrates (core, Languages, Platform, ModelGateway, Removals, Knowledge) and maps both. Neither module has a controller.

| Decision | Value | Where it lives |
| --- | --- | --- |
| Tables | `sources`, `passages` (with embedding `vector` and a generated full-text column), `memory_entries`, `handoffs` (with `handoff_entries` and `handoff_receipts`), `reconciliation_state`; ledger table `records` | `KnowledgeDbContext`, `RemovalsDbContext` |
| Chunk size | At most 1000 characters, cut at sentence ends, no overlap | `PassageChunker.MaxLength` |
| Embedding model | The core uses the configured local model and validates the configured dimensions (768 by default). Search considers passages with matching dimensions. Rebuild the index when changing the model, including models that use the same dimensions. | `KnowledgeOptions.EmbeddingDimensions` |
| Ranking | Exact vector distance and `ts_rank_cd` over the `simple` full-text configuration, fused by reciprocal rank (constant 60, pool 100, limit at most 50); no collection-wide statistics, so scope cannot leak through ranking | `KnowledgeSearch` |
| Extraction limit | 60 seconds per document, one at a time, `Knowledge:ExtractionTimeLimit`; a run that outlived the limit never writes | `KnowledgeIndexWorker` |
| Routes | Web: `POST /api/knowledge/search`, `GET /api/knowledge/memory`, `GET`, `DELETE` and `POST .../accept` on `/api/knowledge/memory/{id}`. Agent: `/api/agent/knowledge/search`, `/api/agent/memory`, `/api/agent/handoffs`. One file per use case in `Endpoints/` | `KnowledgeModule.MapKnowledgeEndpoints` |
| Ledger kinds | A ledger record names `SourceKind` (the owning module's name, for example `documents`) and `SourceId`; it records no content and grants nothing | `IRemovalLedger` |

Not built, with the gaps recorded in [section 11](../11-risks-and-technical-debt/README.md#knowledge-and-memory-slice-issue-448): the production queue adapter and version sources, Open XML and OCR extraction, remembered-fact intake and management, contacts and connections, and real-model relevance measurement. The Rust engine keeps serving until this module gives the same results ([ADR-0020](../09-architecture-decisions/ADR-0020-migrate-incrementally.md)).

Document readiness refers to the current authorized PDF revision. The index worker writes page coverage with passages in the same transaction. An older index keeps its existing passages and is queued to record coverage without guessing which pages were read. While there is no completed coverage, the work queue supplies the progress and retry outcome for the current revision and rebuild generation.

Beaver receives the document name and page link from Documents after retrieval. Documents rechecks the exact revision, the requester's access and the original's availability before issuing the citation. Work stores only the exact references consulted. The core rechecks them before returning specialist answers, the final answer or conversation history. Previously stored answers without their evidence are withheld.

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->
<!-- pdac:cite id="BR-SEARCH-ONLY-WITHIN-SCOPE" digest="sha256:93ba05eda81713cd5c5aa2bad211b980c46a40da38ffe877fbfdbaab03ff7b2d" -->
<!-- pdac:cite id="BR-KNOWLEDGE-CLASSIFICATION" digest="sha256:2db6d4cc04c605d3a8e03bce9e17380bf184fd747df9a346f14c7e27e9617000" -->
Agent memory stores the household resolved by the core at creation. Its read and write paths require both current membership in that household and access under the entry's audience. Agent calls also require an operation grant for the household recorded on the admitted work. The core reapplies removals and checks the entry again after source checks and before returning it. A member must currently be an adult to accept or withdraw memory shared with the household. Existing handoffs carry the same stored household boundary when reaching memory entries. Legacy memory and handoffs lack that evidence and remain inaccessible. The removal ledger still applies to preserved legacy entries. Document-derived entries require permission for the original version. Agent memory calls withhold those entries until the caller can establish the document audience of the reply.

<!-- pdac:cite id="BR-MEMORY-IS-NOT-AUTHORITY" digest="sha256:5869c18d99852353861dcbd51d9dde56f80dc7438f982737b989b26c851a7f99" -->
<!-- pdac:cite id="BR-REMEMBERED-FACTS" digest="sha256:11291ac486db895ce9539bbaca678e8510b54c83e3272069a90a3a746f12d8b3" -->
<!-- pdac:cite id="BR-HOUSEHOLD-CONTENT-PROCESSING" digest="sha256:732471187fb2691f6b833e9a2c89b3be238bf6cfa134b28c2d3e9337bdf06fa6" -->
