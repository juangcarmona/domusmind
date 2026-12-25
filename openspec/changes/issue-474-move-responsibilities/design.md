# Design

<!-- pdac-scope: none reason="Engineering move under accepted architecture decisions; product behavior is unchanged." -->

## Governing documents

ADR-0023 governs assembly, Contracts, schema, DbContext, data move and rollback. ADR-0024 governs analyzers and architecture tests. ADR-0025 governs the dispatcher chain. ADR-0026 governs one file per use case and its Minimal API endpoint. Architecture sections 05 and 08 describe the building blocks and crosscutting behavior. The Languages move in `0d3fbfc3` and `issue-474-first-module-move` is the implementation template.

## Boundaries

The module owns the Area aggregate and `responsibility_domains`. Other modules use explicit Contracts read ports that return scalar projections. Domain events remain the reaction mechanism. Family membership and authorization stay owned by Family; Responsibilities reads members through a port it owns and Infrastructure implements until Family has a Contracts assembly. No consumer may use the Responsibilities DbContext or table.

`ResponsibilityDomainId` stays in `DomusMind.Domain` as a strongly typed, GUID-backed identifier, like `FamilyId` and `MemberId` ([ADR-0009](../../../docs/architecture/09-architecture-decisions/ADR-0009-use-guid-backed-strongly-typed-identifiers.md); section 05 names it as a shared identifier). Calendar, Lists, Tasks and Household Assets keep their typed optional Area links, columns and JSON values. An earlier attempt replaced those links with raw `Guid` values to keep the Domain project dependency-free; that is not needed, because the identifier has no dependency beyond `DomusMind.Domain`, and it is rejected because ADR-0009 requires typed identifiers. Moving the identifier into Contracts would create a Domain-to-Contracts cycle and break `DomainPurityTests`. The Area aggregate, its value object and four of its events move into the module as internal types. `ResponsibilityDomainArchived` lives in the Contracts assembly (namespace `DomusMind.Domain.Responsibilities.Events`, which the API-surface analyzer treats as domain vocabulary) because Tasks reacts to it. Callers use the Contracts readers to validate or display the referenced Area.

Archive currently changes Area, Tasks and Routines in one core DbContext call. The move turns the latter changes into a Tasks reaction to `ResponsibilityDomainArchived`, preserves the archived-Area clearing rule, and tests the transaction boundary so an archive response cannot leave those records with stale Area IDs.

## Migration

The core migration removes Area mapping without dropping its table. After core migration, the Responsibilities migration creates its schema and moves the table with `ALTER TABLE public.responsibility_domains SET SCHEMA responsibilities`. Its Down moves the table back. The migration history resides in `responsibilities`. PostgreSQL tests insert synthetic rows, compare every row after Up, run Down, and compare again; they also cover the core-then-module startup order and the foreign-key inventory.

The core migration source declares no foreign key to or from `responsibility_domains`; the optional Area IDs in other contexts are value columns. `The_moved_table_has_no_foreign_keys_to_or_from_other_tables` confirms this against the live PostgreSQL catalog, so the decision is to keep none.

## HTTP

The module maps the same thirteen operations under `/api/responsibility-domains`. Every use-case file owns its endpoint, command or query, and handler. Endpoints dispatch through the existing chain and preserve the controller's response and error codes. Characterization tests compare OpenAPI paths, verbs, authentication, and JSON shapes before removing the controller.
