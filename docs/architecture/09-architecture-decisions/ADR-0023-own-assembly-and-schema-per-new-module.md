---
id: ADR-0023
title: Give each core module its own assembly, schema and DbContext
status: Accepted
date: "2026-12-23"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0023: Give each core module its own assembly, schema and DbContext

The owner decided this on 23 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445), accepting some rework for stronger boundaries. It extends [ADR-0004](ADR-0004-build-a-domain-centric-modular-monolith.md): the core stays one deployable, domain-centric modular monolith, and only the physical form of a module changes.

## Context

Today every module of the core is a set of folders across five layer projects, all modules share one `DomusMindDbContext`, and data ownership per module is a convention ([ADR-0004](ADR-0004-build-a-domain-centric-modular-monolith.md)). Nothing stops one module from using another's entities or tables except review.

Knowledge is the first new module of the platform. It brings heavy dependencies (PDF and Office readers, OCR with native libraries, pgvector) and derived data that is purged and rebuilt independently.

## Decision

1. **A module is its own assembly,** `DomusMind.Modules.<Name>`, holding its domain, application and infrastructure code in folders inside it. The domain folder stays framework-free.
2. **Other modules reach it only through `DomusMind.Modules.<Name>.Contracts`,** created only when another module uses it: stable interfaces and domain events. The agents host uses only `DomusMind.Agents.Contracts` ([ADR-0022](ADR-0022-agents-pull-work-and-use-typed-core-tools.md)). Cross-module reactions still go through domain events ([ADR-0008](ADR-0008-collaborate-across-modules-through-persisted-domain-events.md)).
3. **Each module owns a PostgreSQL schema** in the core database, with its own DbContext and migrations, its migrations history table inside that schema. No module reads another's tables.
4. **The host stays thin.** `DomusMind.Api` composes the modules, and each module maps its own endpoints ([ADR-0026](ADR-0026-write-each-use-case-as-one-file-with-its-endpoint.md)); the internal mediator stays ([ADR-0001](ADR-0001-use-an-internal-application-mediator.md)).
5. **Knowledge is built this way first, then Documents.** The other modules move when they are next changed for another reason, with no deadline. Existing modules move one at a time, each in its own change with a database backup, a tested migration of its tables into its schema and a way back. Until a module has moved, it stays in the layer projects and the shared DbContext.

## Alternatives considered

- **Keep modules as folders and enforce boundaries by namespace.** Cheaper, but a namespace rule misses access through reflection and dependency injection, and every module keeps pulling every dependency.
- **Move every module at once.** One large change over real household data, with no way to stop halfway.
- **A database per module.** Stronger isolation, but more backups and no shared transaction with the queue.

## Consequences

- During the migration the core has two forms of module. The architecture tests list which modules have not moved yet ([ADR-0024](ADR-0024-enforce-architecture-with-analyzers-and-tests.md)).
- Moving an existing module touches its namespaces, its registrations and its tables; each move is planned work.
- A change that also queues work shares one connection and transaction across two DbContexts.
- Eleven relationships link tables of different modules today. Each move drops them or keeps them as cross-schema foreign keys, decided and tested in that move.
- A module assembly references ASP.NET Core for its endpoints; its domain folder must not, which the architecture tests check.
- Handlers that read another module's aggregates today, such as Calendar and Lists checking family members, use that module's contracts instead.

## References

- [ADR-0004](ADR-0004-build-a-domain-centric-modular-monolith.md), [ADR-0007](ADR-0007-use-ef-core-directly-without-generic-repositories.md), [ADR-0018](ADR-0018-durable-work-in-postgresql.md), [ADR-0021](ADR-0021-build-knowledge-on-dotnet-libraries.md)
- [Lighthouse .NET profile: structure and boundaries](../../profiles/dotnet/architecture.md)
