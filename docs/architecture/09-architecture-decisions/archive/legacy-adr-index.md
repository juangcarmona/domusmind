# Architecture Decision Records

Archived on 23 December 2026 when the ADRs were renumbered; this was `docs/adr/README.md`. Its numbers and paths are the old ones; the [section 09 index](../README.md) maps them to the current records.

This directory preserves DomusMind's legacy Architecture Decision Records at their existing paths. New records follow installed ArcShape's canonical [section 09 collection and index](../README.md). Each record owns its context, rationale, alternatives, consequences and status. Numbers remain unique across both locations and never change; reversing an accepted decision requires a new reviewed record. No legacy record is moved or reaccepted by this layout clarification.

| Number | Title | Status | Date |
| --- | --- | --- | --- |
| 0001 | [Use an internal application mediator](../ADR-0001-use-an-internal-application-mediator.md) | Accepted | 2026-03-10 |
| 0002 | [Keep authentication local and separate from member identity](../ADR-0002-keep-authentication-local-and-separate-from-member-identity.md) | Accepted | 2026-03-10 |
| 0003 | [Use delegated Graph auth for Outlook calendar ingestion](../ADR-0003-use-delegated-graph-auth-for-outlook-calendar-ingestion.md) | Accepted | 2026-04-07 |
| 0004 | [Build a domain-centric modular monolith](../ADR-0004-build-a-domain-centric-modular-monolith.md) | Accepted | 2026-03-10 |
| 0005 | [Expose a REST API through ASP.NET Core controllers](../ADR-0005-expose-a-rest-api-through-aspnet-core-controllers.md) | Accepted | 2026-03-10 |
| 0006 | [Map explicitly without AutoMapper](../ADR-0006-map-explicitly-without-automapper.md) | Accepted | 2026-03-10 |
| 0007 | [Use EF Core directly without generic repositories](../ADR-0007-use-ef-core-directly-without-generic-repositories.md) | Accepted | 2026-03-10 |
| 0008 | [Collaborate across modules through persisted domain events](../ADR-0008-collaborate-across-modules-through-persisted-domain-events.md) | Accepted | 2026-03-10 |
| 0009 | [Use ULID-based strongly typed identifiers](0009-use-ulid-based-strongly-typed-identifiers.md) | Superseded by ADR-0010 | 2026-10-01 |
| 0010 | [Use GUID-backed strongly typed identifiers](../ADR-0009-use-guid-backed-strongly-typed-identifiers.md) | Accepted | 2026-10-01 |
| 0011 | [Pilot an OIDC BFF in development](../ADR-0010-pilot-oidc-bff-in-development.md) | Accepted | 2026-10-28 |
| 0012 | [Expose MCP through an in-process SDK endpoint](../ADR-0011-expose-mcp-through-an-in-process-sdk-endpoint.md) | Accepted | 2026-10-20 |
| 0013 | [Protect MCP with in-process OpenIddict](0013-protect-mcp-with-in-process-openiddict.md) | Proposed | 2026-10-20 |
| 0014 | [Supervise selected-child Shepherd activation](../ADR-0012-supervise-selected-child-shepherd-activation.md) | Accepted | 2026-12-13 |
