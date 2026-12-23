---
id: ADR-0021
title: Build knowledge on maintained .NET AI libraries
status: Proposed
date: "2026-12-23"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0021: Build knowledge on maintained .NET AI libraries

Renumbered on 23 December 2026; formerly ADR-0031 (`docs/architecture/09-architecture-decisions/ADR-0031-build-knowledge-on-dotnet-libraries.md`). Content unchanged.

The owner asked for this research on 23 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445) and asked for this record. It is Proposed until the owner accepts it. It details point 3 of [ADR-0016](ADR-0016-one-dotnet-platform.md).

## Context

Knowledge becomes a module of the core ([ADR-0017](ADR-0017-platform-containers.md)). The module has to:

- extract text from documents, including scans;
- split it into passages and compute embeddings through the model gateway;
- search text and vectors in PostgreSQL, returning only what the caller may read;
- give agents memory;
- keep removed content removed after an older backup is restored.

A desk review on 23 December 2026 of official documentation and package pages found the following. Versions and dates come from that review and must be checked again when the work starts.

| Library | State | Use |
| --- | --- | --- |
| Microsoft.Extensions.AI | Stable, MIT | Embeddings and chat through an OpenAI-compatible client pointed at LiteLLM |
| Microsoft.Extensions.VectorData with CommunityToolkit.VectorData.PgVector | Stable, MIT | Passages and vectors in our own PostgreSQL tables; hybrid search; filters over columns |
| Microsoft Agent Framework `TextSearchProvider` | Stable, MIT | Agents call a search function that DomusMind supplies |
| MAF `ChatHistoryMemoryProvider` | Preview, MIT | Conversation memory over the same store |
| Microsoft.Extensions.DataIngestion and DocumentExtraction | Preview, MIT, monthly releases | Reading, chunking and extraction; scans through a vision model or Tesseract |
| PdfPig, TesseractOCR, DocumentFormat.OpenXml | Stable, open licences | PDFs with text, local OCR, Office files |
| Kernel Memory | Archived | Not used |
| Mem0 for .NET | Community only; keeps its own store | Not used |

## Decision

1. **Use the stable libraries directly:** Microsoft.Extensions.AI, VectorData with the PostgreSQL connector, and MAF's `TextSearchProvider`.
2. **Use the preview libraries behind a thin adapter of ours,** with pinned versions, so their changes stay contained: ingestion, extraction and chat-history memory.
3. **Permissions are applied by DomusMind's search function.** It decides what the person may read, then queries with that filter. Each passage carries the permission data the filter needs.
4. **Every passage and memory is a row in DomusMind's tables.** No library may keep content in a store that DomusMind cannot purge.
5. **DomusMind writes what the libraries lack:**
   - the purge driven by the removal ledger, run again after any restore;
   - permission data on passages and the filter;
   - a reader for Word, Excel and PowerPoint;
   - remembered facts and their lifecycle;
   - re-indexing a document, replacing and deleting its passages;
   - Spanish full-text search, if the connector's ranking is not good enough.

## Alternatives considered

- **Write the whole engine ourselves,** as the Rust engine did. It costs more and repeats what maintained libraries already do.
- **Kernel Memory.** Archived by Microsoft.
- **Mem0 or another service with its own store.** Its store could revive removed content after a restore, which the product forbids.

## Consequences

Two facts must be checked with a small trial before building:

- whether EF Core migrations or the connector own the tables, so that they do not clash;
- whether ingesting a document again replaces its old passages.

The preview libraries can break between releases. Their adapter is the only code that changes when they do.

## References

- [Microsoft.Extensions.AI](https://www.nuget.org/packages/Microsoft.Extensions.AI)
- [PostgreSQL vector store connector](https://learn.microsoft.com/semantic-kernel/concepts/vector-store-connectors/out-of-the-box-connectors/postgres-connector)
- [Data ingestion in .NET](https://learn.microsoft.com/dotnet/ai/conceptual/data-ingestion)
- [Agent Framework context providers](https://learn.microsoft.com/agent-framework/agents/conversations/context-providers)
- [Agent Framework RAG](https://learn.microsoft.com/agent-framework/agents/rag)
- [Kernel Memory](https://github.com/microsoft/kernel-memory), archived

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->
<!-- pdac:cite id="BR-KNOWLEDGE-CLASSIFICATION" digest="sha256:2db6d4cc04c605d3a8e03bce9e17380bf184fd747df9a346f14c7e27e9617000" -->
<!-- pdac:cite id="BR-SEARCH-ONLY-WITHIN-SCOPE" digest="sha256:93ba05eda81713cd5c5aa2bad211b980c46a40da38ffe877fbfdbaab03ff7b2d" -->
