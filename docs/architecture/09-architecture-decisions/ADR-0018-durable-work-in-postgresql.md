---
id: ADR-0018
title: Keep durable work in PostgreSQL, without a message broker
status: Proposed
date: "2026-12-23"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0018: Keep durable work in PostgreSQL, without a message broker

Renumbered on 23 December 2026; formerly ADR-0028 (`docs/architecture/09-architecture-decisions/ADR-0028-durable-work-in-postgresql.md`). Content unchanged.

The owner selected this direction on 23 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445). It is Proposed until the owner accepts it.

## Context

Some work must survive a restart and run at most once:

- notices and publications;
- scheduled triggers;
- document extraction and reindexing;
- sends whose outcome is uncertain.

The product requires that each occurrence runs at most once, that a missed one is not replayed by itself, and that an uncertain send is checked before anything is sent again. A household produces a few hundred such items a day at most. RabbitMQ was a candidate.

## Decision

1. Durable work is a table in the core's database, written in the same transaction as the change that causes it (an outbox).
2. Workers in the core claim items with row locks, run them with an idempotency key and record the outcome. Retries, deadlines and dead items are columns, not a separate service.
3. Calls between the core and the agents host are direct. An agent run that must survive a restart is recorded in the queue before it starts.
4. A broker is added only when a measured need appears: a second consumer process that must scale apart, or a volume that the database cannot carry. A new ADR records that need.

## Alternatives considered

- **RabbitMQ from the start.** It adds a service to run, secure, monitor, back up and recover, and a second place where state lives during a restore. The family's volume does not need it.
- **In-memory queues.** Work would be lost on a restart, which the product forbids.

## Consequences

- One transaction covers the change and the work it causes, so no work is lost or duplicated between them.
- A restore of the core database restores pending work with it. Recovery rules, such as not replaying missed publications, apply to the queue too.
- The queue's load is measured. If it grows past what the database carries, the broker decision is reopened.

<!-- pdac:cite id="BR-TRIGGER-IS-NOT-PUBLICATION" digest="sha256:72c714aed3cfcef806f47cedd71f29e0b23ad12a5b982b7904c58cf530f6494d" -->
