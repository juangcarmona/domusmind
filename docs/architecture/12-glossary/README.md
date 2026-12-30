---
title: Glossary
arc42-section: "12"
description: Architecture-specific technical terms used across the architecture views.
---

# Glossary

This glossary defines architecture terms only. Household and business terms (household, member, plan, task, routine, list, area and the rest) are defined in the product model as `TERM-*` artifacts under [`docs/product/model/domain/terms/`](../../product/model/domain/terms/), and bounded contexts as `BC-*` artifacts under [`docs/product/model/domain/bounded-contexts/`](../../product/model/domain/bounded-contexts/). The architecture never redefines them.

| Term | Definition |
| --- | --- |
| Aggregate | Consistency boundary in `DomusMind.Domain`, modified only through its root, which enforces invariants and raises domain events. |
| Aggregate root | The entity through which every change to an aggregate passes; the only type a command handler loads to change state. |
| Command | Explicit request to change state, implementing `ICommand<TResponse>`; one command modifies one aggregate. |
| Command handler | `ICommandHandler<TCommand, TResponse>` implementation in a slice; loads one aggregate through EF Core, calls it, writes its events to the event log and saves. Handlers never call other handlers. |
| Context exception | Per-module exception carrying an error code (for example `ListException`) that a controller maps to an HTTP status. |
| Dispatcher | Internal mediator (`ICommandDispatcher`, `IQueryDispatcher`, `IDomainEventDispatcher`) that resolves the handler for a message from dependency injection; see [ADR-0001](../09-architecture-decisions/ADR-0001-use-an-internal-application-mediator.md). |
| Domain event | Immutable record of a fact that has happened in an aggregate, implementing `IDomainEvent`; see [ADR-0008](../09-architecture-decisions/ADR-0008-collaborate-across-modules-through-persisted-domain-events.md). |
| Domain event handler | `IDomainEventHandler<TEvent>` implementation through which one module reacts to another module's event; none exist yet (see [11](../11-risks-and-technical-debt/README.md)). |
| Event log | Append-only `event_log` table holding every persisted domain event with its type, module, time and JSON payload. |
| Member identity | The domain member inside a family, distinct from the authentication user that signs in; see [ADR-0002](../09-architecture-decisions/ADR-0002-keep-authentication-local-and-separate-from-member-identity.md). |
| Module | A bounded context realised as a folder per context in each backend project (`Features/<Context>` in Application, `<Context>` in Domain), not as a separate deployable. |
| Projection | Query-time composition of rows from one or more modules into a read model; nothing about it is persisted. |
| Query | Explicit read request implementing `IQuery<TResponse>`, handled by an `IQueryHandler` that projects with `AsNoTracking()` and never changes state. |
| Read model | Response shape built by a projection for one surface, such as the weekly grid or the enriched timeline. Read models are not aggregates. |
| Slice | Vertical capability folder under `Features/<Context>/<Capability>` holding the command or query, its handler and its response mapping. |
| Strongly typed identifier | Per-aggregate `readonly record struct` wrapping a `Guid` (for example `TaskId`), so identifiers of different aggregates cannot be mixed; see [ADR-0009](../09-architecture-decisions/ADR-0009-use-guid-backed-strongly-typed-identifiers.md). |
| Temporal projection | The read-side inclusion of list items with timing in the Agenda read models, without transferring ownership from the Lists module. |

## Architecture terms that realise product terms

The Agenda is a set of read models and projections, not a module; its meaning belongs to the product model.

<!-- pdac:cite id="TERM-AGENDA" digest="sha256:33774c64622b00c9f63f756eb629bc119e67acc557bbc446555a6111cf790976" -->

The household timeline is likewise a projection over several modules' aggregates.

<!-- pdac:cite id="TERM-HOUSEHOLD-TIMELINE" digest="sha256:36a5f8f4457d08ce2acd207c69aaba66f247b8fa7b1084d8330850d8af3b0331" -->

A list item shown in the Agenda is a temporal projection of a Lists aggregate, not a Calendar or Tasks entity.

<!-- pdac:cite id="TERM-PROJECTED-LIST-ITEM" digest="sha256:1d7dee71c8e9ef330968975a9a7b48e15b547f1b823286d462ab6b5ed059078f" -->

The Calendar aggregate `CalendarEvent` is the implementation of the household plan.

<!-- pdac:cite id="TERM-PLAN" digest="sha256:a1ff0f3de21aac20325b367ed1898b3eb3688f97d6c3e0b60b798c724025b07b" -->

The `Family` aggregate and the family identifier that scopes every module's data implement the household boundary.

<!-- pdac:cite id="TERM-HOUSEHOLD" digest="sha256:a42c633025c7d5d8a7bb22541eb6a91f4fe73e1818dac182428130f53a812a5b" -->

Imported external calendar entries are stored as read-only `ExternalCalendarEntry` records outside the `CalendarEvent` aggregate.

<!-- pdac:cite id="TERM-EXTERNAL-CALENDAR-ENTRY" digest="sha256:1591f204cb6607d62de4a20fcd43b8d8ed490627b564bd7c571e356299fd85fa" -->

## Integrated platform proposal — issue #442

The owner selected one DomusMind product/monorepo. Archived [ADR-0024](../09-architecture-decisions/archive/ADR-0024-integrated-platform-and-runtime-boundaries.md) records the proposed boundary transition; [#445](https://github.com/juangcarmona/domusmind/issues/445) owns this section's detailed target view. The [refinement agreement](../../engineering/platform-442-refinement.md) separates selected direction, current evidence and unresolved design. Existing deployed views remain evidence of the preceding runtime, not a completed migration.
