# Design

<!-- pdac-scope: none reason="Engineering design for a behavior-preserving module move." -->

The Inbox move of issue #474 is the template. Meal Planning adds three inbound ports and one outbound port.

The module owns its domain (kept in the `DomusMind.Domain.MealPlanning` namespaces, now `internal`), 16 one-file use cases, its EF model and the `mealplanning` schema. The six tables keep their names. The API composes the module and maps each use-case endpoint; handler authorization stays inside the handler, and every request continues through the application dispatcher chain.

`DomusMind.Modules.MealPlanning.Contracts` holds the HTTP models (unchanged shapes), the `ShoppingListRequested` event and the ports:

- `IShoppingListSourceReader`: the consolidated ingredients of a plan, for the Lists reaction.
- `IMealPlanWeekReader`: the week a linked plan covers, for the list detail.
- `IMealPlanAgendaReader`: the week's slots, for the Telegram shared Agenda.
- `IMealPlanQueries`: the plan of a family week through the query dispatcher, for MCP.

The event keeps its `DomusMind.Domain.MealPlanning.Events` namespace inside the Contracts assembly: the event log infers the module from the aggregate namespace, and DMARCH004 forbids a Contracts type outside a domain namespace from exposing `IDomainEvent`. The Contracts assembly therefore references the Domain project only.

Persistence follows Inbox. `MealPlanningDbContext` opens its own connection from the `domusmind` connection string. `MealPlanningEventCommitParticipant` joins the core connection and transaction opened by `EventLogWriter`, saves the module aggregates, then the event-log rows and the dispatched reactions commit together. A failed reaction rolls both contexts back. A later unit of work in the same scope drops the finished transaction and joins the next one.

Meal Planning needs the item count of the shopping list that the reaction creates. `IShoppingListItemCounter` is defined by the module and implemented by Infrastructure against the core lists tables until Lists exposes a port.

The core migration removes the six EF mappings without dropping their tables. The module migration creates the schema and moves each table with `ALTER TABLE ... SET SCHEMA`, so rows, constraints and indexes move with it. The reverse migration returns the tables to `public`. A PostgreSQL test exercises Up and Down with rows in all six tables and checks the foreign keys.
