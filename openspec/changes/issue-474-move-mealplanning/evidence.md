# Evidence

Branch `claude/epic-442-move-mealplanning`, merged with main after Lists (#498).

## Migrations

- Core: `20261225213009_MoveMealPlanningToMealPlanningModule` (empty; ownership only).
- Module: `20261225172011_MoveMealPlanningToMealPlanningSchema` (`ALTER TABLE ... SET SCHEMA mealplanning` for six tables, tested Down).

## Checks

- `dotnet build DomusMind.slnx -c Release`: 0 warnings, 0 errors.
- `dotnet test DomusMind.slnx -c Release` against PostgreSQL: Domain 257, Architecture 156, Analyzers 34, Node 136, Application 564, Platform 60, AppHost 24, Api 641, Agents.Host 201, Knowledge 132, Infrastructure 438 passed; 0 failed (12 skipped).
- ProductShape `validate`: 0 errors.
- `citations verify --provider openspec`: 0 stale, 0 unresolved (PRODUCT069 is environmental, OpenSpec CLI not found by the tool).
- `citations verify docs/architecture`: 190 current, 0 stale, 0 unresolved.
- OpenSpec `validate --all`: 42 passed, 0 failed.
- `arcshape validate --links`: valid.

## Gaps

- Production-data rehearsal of the schema move is an operator step (architecture section 11).
- The derived shopping list item count comes from the Lists port `IListItemCountReader` (merged from #498); the temporary `IShoppingListItemCounter` Infrastructure adapter is removed, as is the duplicate `ShoppingListSourceReader` in Application. Lists reads the linked plan week through `IMealPlanWeekReader`, so the Infrastructure list reference reader no longer touches meal plan tables.
