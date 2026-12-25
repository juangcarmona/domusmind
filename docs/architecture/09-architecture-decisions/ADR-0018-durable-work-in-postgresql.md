---
id: ADR-0018
title: Keep durable work in PostgreSQL, without a message broker
status: Accepted
date: "2026-12-23"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0018: Keep durable work in PostgreSQL, without a message broker

The owner selected this direction on 23 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445). The owner accepted it on 23 December 2026.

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
3. Agent work is queued in the same table. The agents host claims it through the core's API, not from the database, and reports the outcome there ([ADR-0022](ADR-0022-agents-pull-work-and-use-typed-core-tools.md)). An agent run is recorded in the queue before it starts, so it survives a restart.
4. **The queue and the event log live in a `platform` schema** of the core database. A command that changes a module and queues work writes both in one transaction (the transaction decorator of [ADR-0025](ADR-0025-run-commands-and-queries-through-a-fixed-decorator-chain.md)). Domain events that other modules react to are delivered from this queue, not in memory ([ADR-0027](ADR-0027-keep-removals-in-a-core-wide-ledger.md)).
5. **A claim is a lease.** The claimer renews it while it works; an expired lease returns the item to the queue. Every change made by a claimed item carries an idempotency key, so running it again does not repeat it. The agents host waits for work with a long poll that the core wakes with PostgreSQL `LISTEN`/`NOTIFY`.
6. A broker is added only when a measured need appears: a second consumer process that must scale apart, or a volume that the database cannot carry. A new ADR records that need.

## Alternatives considered

- **RabbitMQ from the start.** It adds a service to run, secure, monitor, back up and recover, and a second place where state lives during a restore. The family's volume does not need it.
- **In-memory queues.** Work would be lost on a restart, which the product forbids.

## Consequences

- One transaction covers the change and the work it causes, so no work is lost or duplicated between them.
- A restore of the core database restores pending work with it. Recovery rules, such as not replaying missed publications, apply to the queue too.
- The queue's load is measured. If it grows past what the database carries, the broker decision is reopened.

<!-- pdac:cite id="BR-TRIGGER-IS-NOT-PUBLICATION" digest="sha256:661cd6146bbd3c5c15005b8f8dcc9a8784b8807b9123b75605be447ee67d4cf5" -->
