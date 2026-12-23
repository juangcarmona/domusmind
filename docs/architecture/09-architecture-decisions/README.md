---
title: Architecture Decisions
arc42-section: "09"
description: Index of architecturally significant decisions and the architecture views they affect.
---

# Architecture Decisions

New ADRs live directly in this section, following installed ArcShape. The legacy ADRs in [`docs/adr/`](../../adr/README.md) remain at their original paths and own their status, context, rationale, alternatives and consequences. This index does not reaccept or move those records.

## Canonical collection

New records are listed alphabetically by title, including Proposed records. Their decision status is separate from product acceptance and implementation delivery.

| Decision | ADR | Status | Date | Affected architecture |
| --- | --- | --- | --- | --- |
| Compose independent products around the household monolith | [ADR-0019](ADR-0019-compose-independent-platform-products.md) | Proposed | 2026-12-21 | [05 Building blocks](../05-building-block-view/README.md), [06 Runtime](../06-runtime-view/README.md), [08 Concepts](../08-crosscutting-concepts/README.md), [07 Deployment](../07-deployment-view/household-pilots-candidate.md) |
| Configurable household session duration | [ADR-0016](ADR-0016-configurable-household-session-duration.md) | Accepted | 2026-12-17 | [08 Concepts](../08-crosscutting-concepts/README.md) |
| Interpret family requests in Herd and execute them in DomusMind | [ADR-0022](ADR-0022-interpret-family-requests-in-herd.md) | Proposed | 2026-12-22 | [06 Runtime](../06-runtime-view/telegram-flows.md), [08 Concepts](../08-crosscutting-concepts/telegram-safety-and-delivery.md) |
| Retain Owl topics across Telegram turns | [ADR-0023](ADR-0023-retain-owl-topics-across-telegram-turns.md) | Proposed | 2026-12-22 | [06 Runtime](../06-runtime-view/README.md), [08 Concepts](../08-crosscutting-concepts/README.md) |
| Keep family Agenda delivery and qualify a private Shepherd channel | [ADR-0018](ADR-0018-keep-family-agenda-and-qualify-private-agent-channel.md) | Proposed | 2026-12-21 | [05 Building blocks](../05-building-block-view/README.md), [06 Runtime](../06-runtime-view/README.md), [08 Concepts](../08-crosscutting-concepts/README.md) |
| Keep one Telegram receiver and store conversations in DomusMind | [ADR-0025](ADR-0025-keep-one-telegram-receiver-and-store-conversations.md) | Accepted | 2026-12-23 | [05 Blocks](../05-building-block-view/telegram-components.md), [06 Runtime](../06-runtime-view/telegram-flows.md), [08 Concepts](../08-crosscutting-concepts/telegram-safety-and-delivery.md) |
| Own household documents and project only permitted search evidence | [ADR-0017](ADR-0017-own-documents-and-project-search.md) | Proposed | 2026-12-21 | [05 Building blocks](../05-building-block-view/README.md), [06 Runtime](../06-runtime-view/README.md), [08 Concepts](../08-crosscutting-concepts/README.md), [07 Deployment](../07-deployment-view/household-pilots-candidate.md) |
| Own Telegram polling and publications in DomusMind | [ADR-0014](ADR-0014-own-telegram-polling-and-publications-in-domusmind.md) | Superseded by ADR-0025 | 2026-12-14 | [03 Context](../03-context-and-scope/README.md), [05 Blocks](../05-building-block-view/telegram-components.md), [06 Runtime](../06-runtime-view/telegram-flows.md), [07 Deployment](../07-deployment-view/README.md), [08 Concepts](../08-crosscutting-concepts/telegram-safety-and-delivery.md) |
| Production OIDC and explicit application access binding | [ADR-0015](ADR-0015-production-oidc-and-explicit-access-binding.md) | Accepted | 2026-12-16 | [06 Runtime](../06-runtime-view/README.md), [07 Deployment](../07-deployment-view/README.md), [08 Concepts](../08-crosscutting-concepts/README.md) |
| Compose household document answers from authorized evidence | [ADR-0021](ADR-0021-compose-answers-from-authorized-document-evidence.md) | Proposed | 2026-12-22 | [06 Runtime](../06-runtime-view/README.md), [08 Concepts](../08-crosscutting-concepts/README.md) |
| Recover the existing family audience after receiver outages | [ADR-0020](ADR-0020-revalidate-audience-after-a-bounded-receiver-restart.md) | Proposed | 2026-12-21 | [06 Runtime](../06-runtime-view/README.md) |

## Legacy decisions

| Decision | ADR | Affected architecture |
| --- | --- | --- |
| Use an internal application mediator | [ADR-0001](../../adr/0001-use-an-internal-application-mediator.md) | [04 Solution strategy](../04-solution-strategy/README.md), [05 Building block view](../05-building-block-view/README.md), [06 Runtime view](../06-runtime-view/README.md) |
| Keep authentication local and separate from member identity | [ADR-0002](../../adr/0002-keep-authentication-local-and-separate-from-member-identity.md) | [03 Context and scope](../03-context-and-scope/README.md), [05 Building block view](../05-building-block-view/README.md), [08 Crosscutting concepts](../08-crosscutting-concepts/README.md) |
| Use delegated Graph auth for Outlook calendar ingestion | [ADR-0003](../../adr/0003-use-delegated-graph-auth-for-outlook-calendar-ingestion.md) | [03 Context and scope](../03-context-and-scope/README.md), [06 Runtime view](../06-runtime-view/README.md), [08 Crosscutting concepts](../08-crosscutting-concepts/README.md) |
| Build a domain-centric modular monolith | [ADR-0004](../../adr/0004-build-a-domain-centric-modular-monolith.md) | [04 Solution strategy](../04-solution-strategy/README.md), [05 Building block view](../05-building-block-view/README.md), [07 Deployment view](../07-deployment-view/README.md) |
| Expose a REST API through ASP.NET Core controllers | [ADR-0005](../../adr/0005-expose-a-rest-api-through-aspnet-core-controllers.md) | [03 Context and scope](../03-context-and-scope/README.md), [05 Building block view](../05-building-block-view/README.md), [08 Crosscutting concepts](../08-crosscutting-concepts/README.md) |
| Map explicitly without AutoMapper | [ADR-0006](../../adr/0006-map-explicitly-without-automapper.md) | [05 Building block view](../05-building-block-view/README.md), [08 Crosscutting concepts](../08-crosscutting-concepts/README.md) |
| Use EF Core directly without generic repositories | [ADR-0007](../../adr/0007-use-ef-core-directly-without-generic-repositories.md) | [05 Building block view](../05-building-block-view/README.md), [08 Crosscutting concepts](../08-crosscutting-concepts/README.md) |
| Collaborate across modules through persisted domain events | [ADR-0008](../../adr/0008-collaborate-across-modules-through-persisted-domain-events.md) | [05 Building block view](../05-building-block-view/README.md), [06 Runtime view](../06-runtime-view/README.md), [08 Crosscutting concepts](../08-crosscutting-concepts/README.md), [11 Risks and technical debt](../11-risks-and-technical-debt/README.md) |
| Use GUID-backed strongly typed identifiers | [ADR-0010](../../adr/0010-use-guid-backed-strongly-typed-identifiers.md) | [04 Solution strategy](../04-solution-strategy/README.md), [05 Building block view](../05-building-block-view/README.md), [08 Crosscutting concepts](../08-crosscutting-concepts/README.md) |
| Pilot an OIDC BFF in development | [ADR-0011](../../adr/0011-pilot-oidc-bff-in-development.md) | [06 Runtime view](../06-runtime-view/README.md), [07 Deployment view](../07-deployment-view/README.md), [08 Crosscutting concepts](../08-crosscutting-concepts/README.md) |
| Expose MCP through an in-process SDK endpoint | [ADR-0012](../../adr/0012-expose-mcp-through-an-in-process-sdk-endpoint.md) | [03 Context and scope](../03-context-and-scope/README.md), [05 Building block view](../05-building-block-view/README.md), [06 Runtime view](../06-runtime-view/README.md), [07 Deployment view](../07-deployment-view/README.md) |

[ADR-0009](../../adr/0009-use-ulid-based-strongly-typed-identifiers.md) (ULID identifiers) is superseded by ADR-0010 and shapes no view; it was never implemented.

[ADR-0013](../../adr/0013-protect-mcp-with-in-process-openiddict.md) remains Proposed, dated 2026-10-20; its MCP authorization design is described in [section 06](../06-runtime-view/README.md). No status change is inferred from implementation.

## Proposed integrated platform direction

[ADR-0024](ADR-0024-integrated-platform-and-runtime-boundaries.md) records the owner-selected product/monorepo direction and proposes replacement of ADR-0019's independent-product recommendation. Runtime choices and migration remain subject to #445 review.

On 23 December 2026 the owner asked for the architecture to be designed as if for the first time, from the accepted product model, and selected the direction below. These records are Proposed until the owner accepts them. Once accepted, ADR-0026 and ADR-0027 supersede ADR-0019 and ADR-0024. The [target context](../03-context-and-scope/platform-target-context.md) and [target containers](../05-building-block-view/platform-target-containers.md) draw it.

| Decision | ADR | Status | Date | Affected architecture |
| --- | --- | --- | --- | --- |
| Build DomusMind as one platform in .NET | [ADR-0026](ADR-0026-one-dotnet-platform.md) | Proposed | 2026-12-23 | [04 Strategy](../04-solution-strategy/README.md), [05 Blocks](../05-building-block-view/platform-target-containers.md) |
| Run DomusMind as a core, an agents host and a node program | [ADR-0027](ADR-0027-platform-containers.md) | Proposed | 2026-12-23 | [03 Context](../03-context-and-scope/platform-target-context.md), [05 Blocks](../05-building-block-view/platform-target-containers.md) |
| Keep durable work in PostgreSQL, without a message broker | [ADR-0028](ADR-0028-durable-work-in-postgresql.md) | Proposed | 2026-12-23 | [05 Blocks](../05-building-block-view/platform-target-containers.md), [08 Concepts](../08-crosscutting-concepts/README.md) |
| Reach machines through an outbound node program, not SSH | [ADR-0029](ADR-0029-reach-machines-through-an-outbound-node-program.md) | Proposed | 2026-12-23 | [03 Context](../03-context-and-scope/platform-target-context.md), [07 Deployment](../07-deployment-view/README.md) |
| Reach the target incrementally, replacing one running part at a time | [ADR-0030](ADR-0030-migrate-incrementally.md) | Proposed | 2026-12-23 | [07 Deployment](../07-deployment-view/README.md), [11 Risks](../11-risks-and-technical-debt/README.md) |
| Build knowledge on maintained .NET AI libraries | [ADR-0031](ADR-0031-build-knowledge-on-dotnet-libraries.md) | Proposed | 2026-12-23 | [05 Blocks](../05-building-block-view/platform-target-containers.md), [08 Concepts](../08-crosscutting-concepts/README.md) |
