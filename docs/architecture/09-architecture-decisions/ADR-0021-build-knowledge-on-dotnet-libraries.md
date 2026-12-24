---
id: ADR-0021
title: Build knowledge on EF Core, pgvector and Agent Framework context providers
status: Accepted
date: "2026-12-23"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0021: Build knowledge on EF Core, pgvector and Agent Framework context providers

The owner decided this on 23 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445), after a challenge of an earlier draft that stored passages through `Microsoft.Extensions.VectorData`. It details point 3 of [ADR-0016](ADR-0016-one-dotnet-platform.md). The [knowledge module components](../05-building-block-view/platform-knowledge-components.md) draw it.

## Context

Knowledge is a module of the core ([ADR-0017](ADR-0017-platform-containers.md)) with its own assembly and schema ([ADR-0023](ADR-0023-own-assembly-and-schema-per-new-module.md)). The product makes it own searchable passages, remembered facts, household contacts and connections, agent memory and handoffs. Search is fixed to the permitted sources before ranking. A removal stays in effect after an index rebuild or an older backup is restored. Household documents are always processed locally.

Microsoft Agent Framework offers knowledge on the agent's side only:

- `TextSearchProvider` (stable) runs a search function supplied by the application, before each model call or as a tool, and adds the results with their source.
- `AIContextProvider` and `ChatHistoryProvider` are base classes for application-specific memory and history.
- `ChatHistoryMemoryProvider` stores every conversation in a vector store of its own.

On the storage side, `Microsoft.Extensions.VectorData` exposes collections through its own connection and schema, and `Microsoft.Extensions.DataIngestion` is still a preview whose writer creates its own schema. DomusMind uses EF Core directly, without generic repositories ([ADR-0007](ADR-0007-use-ef-core-directly-without-generic-repositories.md)), and writes work in the same transaction as the change that causes it ([ADR-0018](ADR-0018-durable-work-in-postgresql.md)).

## Decision

1. **Storage is EF Core.** Passages, embeddings, full-text vectors, remembered facts, agent memory and handoffs are entities of the knowledge module's DbContext, in its own schema, created by its migrations. Vectors use `Pgvector.EntityFrameworkCore`; full-text search uses PostgreSQL text search through Npgsql. Queries are projections with `AsNoTracking()`.
2. **One transaction per change.** Re-indexing a document version replaces its passages in the transaction that records the new version. The knowledge DbContext shares the connection and transaction with the core's queue when a change also queues work.
3. **Embeddings use `Microsoft.Extensions.AI`** (`IEmbeddingGenerator`) through the core's model endpoints ([ADR-0028](ADR-0028-route-every-model-call-through-the-core.md)). Document text and questions about documents use a local model only.
4. **Search applies the scope first.** Search accepts only a permitted-scope type that only the knowledge module's scope resolver can create; on each request it asks the owning modules, through their contracts, for the versions the caller may read, and the permitted sources and versions are fixed before matching. Vector search is exact over the permitted rows, with no approximate index, because an approximate index filters after it searches. Ranking uses nothing computed over the whole collection. If meaning-based search cannot run, the result says so and does not fall back to text matches. Each passage names its source, version and place.
5. **Agent memory and handoffs live in the core,** not in the agents database, so a removal reaches them and they follow the same restore rules.
6. **Removals follow the core-wide ledger** ([ADR-0027](ADR-0027-keep-removals-in-a-core-wide-ledger.md)). Knowledge reads stay closed until the module has applied the latest removal record, and derived passages, summaries and memory are purged with their source.
7. **Agents use Agent Framework's providers, backed by the core.** In the agents host, `TextSearchProvider` calls the core's search; memory, remembered facts and conversation history use our own `AIContextProvider` and `ChatHistoryProvider` that call the core ([ADR-0022](ADR-0022-agents-pull-work-and-use-typed-core-tools.md)). `ChatHistoryMemoryProvider` is not used. Agent Framework keeps messages added by context providers in the conversation history, so the history provider stores references to passages, never their text.
8. **Text extraction** uses PdfPig, the Open XML SDK and Tesseract inside the knowledge module, as background work, one document at a time, with a time limit. Chunking is ours; a chunker from `Microsoft.Extensions.DataIngestion` may be used behind our own interface once the library is stable.

## Alternatives considered

- **`Microsoft.Extensions.VectorData` with the PostgreSQL connector.** A generic collection over its own connection and schema: it bypasses EF migrations and the shared transaction, and works as the generic repository that ADR-0007 rules out.
- **`ChatHistoryMemoryProvider`.** It would copy conversations into a store outside the core, where a removal or a restore could not reach them.
- **Write the whole engine ourselves,** as the Rust engine did. Extraction, embeddings and agent-side retrieval already exist as maintained .NET libraries.
- **Kernel Memory, Mem0 or another memory service.** Kernel Memory is archived; a service with its own store could revive removed content after a restore.

## Consequences

- The two open questions of the earlier draft are settled: EF migrations own the tables, and re-indexing replaces passages in one transaction.
- `Pgvector.EntityFrameworkCore` is a 0.x package; its version is pinned and its use stays inside the knowledge module.
- Exact vector search is fine for a family's volume; an approximate index needs a new decision and a test that the scope still holds.
- OCR and native libraries run in the core process; extraction limits protect the web app and Telegram.

## References

- [Agent Framework RAG and `TextSearchProvider`](https://learn.microsoft.com/agent-framework/agents/rag), [context providers](https://learn.microsoft.com/agent-framework/agents/conversations/context-providers), [`ChatHistoryMemoryProvider`](https://learn.microsoft.com/agent-framework/concepts/agents/conversations/chat-history-memory-provider)
- [Microsoft.Extensions.AI](https://www.nuget.org/packages/Microsoft.Extensions.AI), [Data ingestion in .NET](https://learn.microsoft.com/dotnet/ai/conceptual/data-ingestion)
- [pgvector for .NET](https://github.com/pgvector/pgvector-dotnet)

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->
<!-- pdac:cite id="BR-KNOWLEDGE-CLASSIFICATION" digest="sha256:2db6d4cc04c605d3a8e03bce9e17380bf184fd747df9a346f14c7e27e9617000" -->
<!-- pdac:cite id="BR-SEARCH-ONLY-WITHIN-SCOPE" digest="sha256:93ba05eda81713cd5c5aa2bad211b980c46a40da38ffe877fbfdbaab03ff7b2d" -->
<!-- pdac:cite id="BR-HOUSEHOLD-CONTENT-PROCESSING" digest="sha256:e4b8dd259463b3e22d475fca4b3b6b6fb073cf02ae90750278a31a6082ceca65" -->
<!-- pdac:cite id="BR-MEMORY-IS-NOT-AUTHORITY" digest="sha256:f806318dae3f3cedab9b4a630d7a6b1c97445592c91c97c74e55848c21af6873" -->
