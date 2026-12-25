# Proposal

<!-- pdac-scope: none reason="Assembly and persistence ownership change; the Meal Planning product behaviour remains unchanged." -->

## Why

Move the existing Meal Planning bounded context under ADR-0023, ADR-0024, ADR-0025 and ADR-0026, using the Languages, Setup, Household Assets and Inbox moves of issue #474 as the pattern. Its product behaviour and HTTP contract remain authoritative. No Product Change or OpenSpec requirement is proposed.

## Scope

- Create `DomusMind.Modules.MealPlanning`, with a `DomusMind.Modules.MealPlanning.Contracts` assembly because Lists, Telegram and MCP use Meal Planning reads and because Lists reacts to its `ShoppingListRequested` event.
- Move the meal plan, recipe and weekly template aggregates, the 16 existing use cases, their EF configurations and six tables to the `mealplanning` schema with its own DbContext and migrations history.
- Preserve the exact routes, verbs, authorization, request and response models of `MealPlansController`, `RecipesController` and `WeeklyTemplatesController`. The controllers become one-file Minimal API use cases (ADR-0026).
- Replace direct reads of meal plan and recipe tables by Lists (shopping-list reaction and linked-plan week), Telegram (shared Agenda) and MCP (`meal_plan_get`) with Contracts ports. The shopping-list collaboration stays event based: Meal Planning raises `ShoppingListRequested`, Lists reacts.
- Remove `MealPlanning` from `architecture/modules-not-yet-moved.txt` only after the assembly and its tests work. Update architecture sections 05, 08 and 11.

## Open gaps dependent on code not yet written

- A shared transaction must cover the module DbContext, the core event log and the Lists reaction. The module joins the core event-log transaction through an `IEventLogCommitParticipant`, as Inbox does; a PostgreSQL test must show commit and rollback together, including a failing reaction.
- Meal Planning reads the item count of a derived shopping list from the core lists tables. Lists has not moved on `main`, so a module-owned port implemented by Infrastructure covers it until Lists exposes its own port (open PR for the Lists move).
- Lists, Telegram and MCP must keep authorization, filters, ordering and limits when they read through ports.
- The six tables have foreign keys between slots and plans, ingredients and recipes, and slot templates and weekly templates. The migration must keep rows, constraints and indexes and have a tested Down on PostgreSQL.
- The controllers have no Anti-Forgery attribute; the BFF request boundary already guards `/api` mutations. Minimal API equivalents must keep route, body and Location headers.
- The 16 use cases need OpenAPI baseline assertions after conversion and architecture assertions.
- A production data-copy rehearsal requires an operator-owned backup and is outside this change; it remains an explicit deployment gate.
