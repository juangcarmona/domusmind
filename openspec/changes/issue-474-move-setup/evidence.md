# Evidence

<!-- pdac-scope: none reason="Verification record without product behavior." -->

## Moved code

`DomusMind.Modules.Setup` owns two one-file use cases, the first-run state repository and `SetupDbContext` in schema `setup`. `DomusMind.Modules.Setup.Contracts` owns `ISystemInitializationState` and the existing HTTP models. Auth accesses the state through that port. The API composes and migrates Setup after the core migration and maps the unchanged setup routes.

## Migration

The core migration `MoveSystemInitializationToSetupModule` changes only the EF model snapshot. The module migration `MoveSystemInitializationToSetupSchema` moves `public.system_initialization` into `setup` with `ALTER TABLE SET SCHEMA`; its Down moves it back. The PostgreSQL test inserts a synthetic row before Up, verifies the row in `setup`, runs Down, verifies the row in `public`, and checks both EF models for pending changes.

## Checks

- Release solution build: zero warnings and zero errors.
- Focused Setup API and PostgreSQL migration tests: two passed, none failed.
- ProductShape validate: zero errors; four existing product-model warnings.
- ProductShape OpenSpec citations: 1,038 current; architecture citations: 190 current.
- OpenSpec validate all: 36 passed, zero failed.
- Markdown lint on the changed documents: zero issues.
- Full solution tests with the supplied PostgreSQL connection and `-m:1`: 2,565 passed, 12 pre-existing live-integration skips, zero failed. The serialized run avoids the PostgreSQL client limit observed when projects run concurrently.

## Open gaps

- The operator must back up operational data and rehearse the Up and Down on a restored copy before release. Tests use synthetic data only.
- ADR-0025's shared transaction decorator remains unimplemented. Setup and Auth currently write through separate contexts during initialization; the accepted transaction design is needed before relying on an atomic cross-context write.
- The repository contains live-integration tests that skip themselves without their external services. This change did not disable or add any skips.
