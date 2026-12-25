# Evidence

Branch `claude/epic-442-move-mealplanning`, merged with main after Responsibilities (#496).

## Migrations

- Core: `20261225203247_MoveMealPlanningToMealPlanningModule` (empty; ownership only).
- Module: `20261225172011_MoveMealPlanningToMealPlanningSchema` (`ALTER TABLE ... SET SCHEMA mealplanning` for six tables, tested Down).

## Checks

- `dotnet build DomusMind.slnx -c Release`: 0 warnings, 0 errors.
- `dotnet test DomusMind.slnx -c Release` against PostgreSQL: Domain 257, Architecture 148, Analyzers 34, Node 136, Application 562, Platform 60, AppHost 24, Api 622, Agents.Host 201, Knowledge 132, Infrastructure 437 passed; 0 failed (a few skipped by design).
- ProductShape `validate`: 0 errors.
- `citations verify --provider openspec`: 0 stale, 0 unresolved (PRODUCT069 is environmental, OpenSpec CLI not found by the tool).
- `citations verify docs/architecture`: 190 current, 0 stale, 0 unresolved.
- OpenSpec `validate --all`: 40 passed, 0 failed.
- `arcshape validate --links`: valid.

## Gaps

- Production-data rehearsal of the schema move is an operator step (architecture section 11).
- `IShoppingListItemCounter` stays an Infrastructure adapter over the core list table until the Lists port from #498 is on main.
