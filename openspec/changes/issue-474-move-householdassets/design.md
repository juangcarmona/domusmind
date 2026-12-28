# Design

<!-- pdac-scope: none reason="Engineering design for a behavior-preserving module move." -->

The Languages issue #474 implementation is the template. HouseholdAssets adds cross-module readers, transactions and events, so the move must preserve those independently.

The module owns its domain, use cases, EF model and `householdassets` schema. A small Contracts assembly exposes only the reads required by Documents and Telegram. Core and other modules must never query its tables directly. The API composes the module and maps each use-case endpoint; handler authorization remains inside the handler. Every request continues through the application dispatcher chain.

The core migration removes the two EF mappings without dropping their tables. The module migration creates its schema and moves both existing tables with `ALTER TABLE ... SET SCHEMA`. The reverse migration returns both tables to `public`. A PostgreSQL test must exercise Up and Down with synthetic rows and the existing foreign keys. A separate test must prove that asset data and event log entries commit atomically.

`IAssetMutationLock` begins the transaction on `HouseholdAssetsDbContext` and attaches the core DbContext to the same connection and transaction before acquiring the household advisory lock. The event writer saves pending module entities, then appends event-log rows and dispatches events through the core context. A failed dispatch leaves both writes uncommitted; disposal rolls the transaction back. A PostgreSQL test checks that failure path.
