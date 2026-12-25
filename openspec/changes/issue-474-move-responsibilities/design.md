# Design

<!-- pdac-scope: none reason="Engineering move under accepted architecture decisions; product behavior is unchanged." -->

## Governing documents

ADR-0023 governs assembly, Contracts, schema, DbContext, data move and rollback. ADR-0024 governs analyzers and architecture tests. ADR-0025 governs the dispatcher chain. ADR-0026 governs one file per use case and its Minimal API endpoint. Architecture sections 05 and 08 describe the building blocks and crosscutting behavior. The Languages move in `0d3fbfc3` and `issue-474-first-module-move` is the implementation template.

## Boundaries

The module owns the Area aggregate and `responsibility_domains`. Other modules use a public Contracts ID type and explicit read ports that return scalar projections. Domain events remain the reaction mechanism. Family membership and authorization stay owned by Family; Responsibilities consumes their contracts. No consumer may use the Responsibilities DbContext or table.

The optional Area links in Calendar, Household Assets, Lists and Tasks use nullable `Guid` values at their own domain boundary. They retain the same database columns and public JSON values. This lets the core Domain project remain dependency-free while the Area aggregate and its strongly typed ID move to the Responsibilities module. Callers use the Contracts reader to validate or display the referenced Area.

Archive currently changes Area, Tasks and Routines in one core DbContext call. The module move must turn the latter changes into a Tasks reaction to `ResponsibilityDomainArchived`, preserve the archived-Area clearing rule, and test the transaction boundary so an archive response cannot leave those records with stale Area IDs.

## Migration

The core migration removes Area mapping without dropping its table. After core migration, the Responsibilities migration creates its schema and moves the table with `ALTER TABLE public.responsibility_domains SET SCHEMA responsibilities`. Its Down moves the table back. The migration history resides in `responsibilities`. PostgreSQL tests must insert synthetic rows before Up, compare every row after Up, run Down, and compare again. They must also cover a fresh database and any cross-schema foreign keys.

The current core migration source does not declare a foreign key whose principal table is `responsibility_domains`; the optional Area IDs in other contexts are value columns. This must be confirmed against the live PostgreSQL catalog in the migration test before relying on it for rollback.

## HTTP

The module maps the same thirteen operations under `/api/responsibility-domains`. Every use-case file owns its endpoint, command or query, and handler. Endpoints dispatch through the existing chain and preserve the controller's response and error codes. Characterization tests compare OpenAPI paths, verbs, authentication, and JSON shapes before removing the controller.
