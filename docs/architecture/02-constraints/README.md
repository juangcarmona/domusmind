---
title: Architecture Constraints
arc42-section: "02"
description: The technical, product, organizational and convention constraints that restrict DomusMind's architecture, and their consequences.
---

# Architecture Constraints

Constraints imposed from outside the architecture are separated from team decisions.
A team decision is listed only where it binds every change; its rationale lives in the
linked ADR, and it is negotiable only by superseding that ADR.

## Technical constraints

| Constraint | Source | Architectural consequence | Negotiable |
| --- | --- | --- | --- |
| Backend on .NET 10 and ASP.NET Core; persistence on PostgreSQL through EF Core (Npgsql) | Implementation baseline ([`DomusMind.slnx`](../../../DomusMind.slnx), [`deploy/docker-compose.yml`](../../../deploy/docker-compose.yml)) | One relational store for all modules and the event log; migrations are applied by the API at startup. | Only with a migration plan |
| External calendars come from Microsoft Outlook through Microsoft Graph with delegated, read-only scopes, pulled rather than pushed | Product constraint (below); Microsoft identity platform | DomusMind holds each connection's token cache server-side, refreshes through a background worker and never writes to Graph. The integration needs a Microsoft app registration supplied as configuration; without it the connect flow reports the feature as unconfigured. See [ADR-0003](../09-architecture-decisions/ADR-0003-use-delegated-graph-auth-for-outlook-calendar-ingestion.md). | No, within Phase 1 |
| The deliverable must run on a household's own container host | Self-hosting distribution ([`deploy/`](../../../deploy/)) | API and web app ship as one container image; all settings arrive as environment variables; no managed cloud service is required at runtime. See [deployment view](../07-deployment-view/README.md). | No |

The Graph constraint derives from:

<!-- pdac:cite id="CON-CALENDAR-OUTLOOK-PULL-ONLY" digest="sha256:c575d9e19b4520f13a09facea0c1196b6a42ec1f4554865cdb470485d46eb4b0" -->

## Product constraints

These are owned by the product model; only their architectural consequence is stated
here. They are accepted constraints, not delivered behaviour: see [what is not built](../11-risks-and-technical-debt/README.md#accepted-behaviour-that-is-not-built).

| Constraint | Architectural consequence | Negotiable |
| --- | --- | --- |
| Current product scope | Household modules, specialist agents and a knowledge engine work as one product. Inbox is not part of it, although its module still runs until #439 removes it. Documents, agent memory, integrations, home readings and nodes do only what their own accepted artifacts define. | Product decision |
| Household-first | The family is the partition key of household data and the unit of authorization. | Product decision |
| Separate axes | One module owns each axis; cross-module read surfaces project data and never write it back. | Product decision |
| Explicit household decisions | A member decides in the conversation where they ask. A small reversible change applies at once with Undo, and any other change needs one confirmation by the member who asked. Agents, schedules and stored memory only propose. The owning area always authorizes and validates. Publications only read and send. Scheduled calendar refresh imports read-only external data. | Product decision |

<!-- pdac:cite id="CON-PRODUCT-CURRENT-SCOPE" digest="sha256:ccb930a3bc6bba4de9538ab5d46424c5c2b8941982f57230df2aebff4b4dae4e" -->
<!-- pdac:cite id="CON-PRODUCT-HOUSEHOLD-FIRST" digest="sha256:40c8628e2f44fba175c52ed382f24022d58756b9784aeb6d53fc21b0348a2792" -->
<!-- pdac:cite id="CON-PRODUCT-SEPARATE-AXES" digest="sha256:f0adb53673dfbfd7051791182578f9ee2f44e0a37b7699c16258854579342a13" -->
<!-- pdac:cite id="CON-PRODUCT-NO-MAGIC-AUTOMATION" digest="sha256:0921973adcf71492802dde1b34abab7b538624f599682fc2512d4ddabbb1f22a" -->
<!-- pdac-drift ids="CON-PRODUCT-NO-MAGIC-AUTOMATION" summary="The table says every change that is not small needs a confirmation by the member who asked and that agents only propose; the model also lets an adult give a standing permission so agents make an allowed small change without asking (#442)" -->

## Organizational and process constraints

| Constraint | Source | Architectural consequence | Negotiable |
| --- | --- | --- | --- |
| The product model is the single source of product intent; specs and architecture cite it | [`docs/product/`](../../product/README.md), `product-ci` workflow | Architecture and OpenSpec documents carry ProductShape citations that CI verifies; they never restate requirements. | No |
| Behaviour is specified per capability in OpenSpec | [`openspec/specs/`](../../../openspec/specs/) | Slices are implemented against a spec; architecture documents stay at the level of shape. | No |

## Convention constraints

Team decisions that every change must respect. They are stated as rules in
the [accepted ADRs](../09-architecture-decisions/README.md).

| Convention | ADR |
| --- | --- |
| Domain-centric modular monolith; the domain stays framework-agnostic; projects are not collapsed | [ADR-0004](../09-architecture-decisions/ADR-0004-build-a-domain-centric-modular-monolith.md) |
| Internal application mediator; no MediatR or similar | [ADR-0001](../09-architecture-decisions/ADR-0001-use-an-internal-application-mediator.md) |
| REST API through ASP.NET Core controllers, documented with OpenAPI; no Minimal APIs | [ADR-0005](../09-architecture-decisions/ADR-0005-expose-a-rest-api-through-aspnet-core-controllers.md) |
| Explicit mapping to API contract models; no AutoMapper; domain entities never exposed | [ADR-0006](../09-architecture-decisions/ADR-0006-map-explicitly-without-automapper.md) |
| EF Core used directly; no generic repositories | [ADR-0007](../09-architecture-decisions/ADR-0007-use-ef-core-directly-without-generic-repositories.md) |
| One command modifies one aggregate; cross-module collaboration through persisted domain events | [ADR-0008](../09-architecture-decisions/ADR-0008-collaborate-across-modules-through-persisted-domain-events.md) |
| Authentication is local and separate from household member identity | [ADR-0002](../09-architecture-decisions/ADR-0002-keep-authentication-local-and-separate-from-member-identity.md) |
| MCP protocol endpoints use the official SDK in the existing API host; household access remains separately authorized | [ADR-0011](../09-architecture-decisions/ADR-0011-expose-mcp-through-an-in-process-sdk-endpoint.md) |
