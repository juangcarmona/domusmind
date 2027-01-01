---
title: Architecture Decisions
arc42-section: "09"
description: Index of architecturally significant decisions and the architecture views they affect.
---

# Architecture Decisions

All of DomusMind's architecture decision records live in this section, in one collection. On 23 December 2026 the owner restarted the numbering from ADR-0001. Accepted decisions were carried over unchanged and only renumbered, so the architecture of the existing code does not change. Each renumbered record names its former number and path.

The table lists every record alphabetically by title, including Proposed and archived ones. Decision status is separate from product acceptance and implementation delivery.

| Decision | ADR | Status | Date | Affected architecture |
| --- | --- | --- | --- | --- |
| Build a domain-centric modular monolith | [ADR-0004](ADR-0004-build-a-domain-centric-modular-monolith.md) | Accepted; module form extended by ADR-0023 | 2026-03-10 | [04 Strategy](../04-solution-strategy/README.md), [05 Blocks](../05-building-block-view/README.md), [07 Deployment](../07-deployment-view/README.md) |
| Build DomusMind as one platform in .NET | [ADR-0016](ADR-0016-one-dotnet-platform.md) | Accepted | 2026-12-23 | [04 Strategy](../04-solution-strategy/README.md), [05 Blocks](../05-building-block-view/platform-target-containers.md) |
| Build knowledge on EF Core, pgvector and Agent Framework context providers | [ADR-0021](ADR-0021-build-knowledge-on-dotnet-libraries.md) | Accepted | 2026-12-23 | [05 Blocks](../05-building-block-view/platform-knowledge-components.md), [08 Concepts](../08-crosscutting-concepts/README.md) |
| Collaborate across modules through persisted domain events | [ADR-0008](ADR-0008-collaborate-across-modules-through-persisted-domain-events.md) | Accepted; delivery amended by ADR-0018 and ADR-0027 | 2026-03-10 | [05 Blocks](../05-building-block-view/README.md), [06 Runtime](../06-runtime-view/README.md), [08 Concepts](../08-crosscutting-concepts/README.md), [11 Risks](../11-risks-and-technical-debt/README.md) |
| Compose household document answers from authorized evidence | [Archived ADR-0021](archive/ADR-0021-compose-answers-from-authorized-document-evidence.md) | Archived; never accepted (Proposed) | 2026-12-22 | None |
| Compose independent products around the household monolith | [Archived ADR-0019](archive/ADR-0019-compose-independent-platform-products.md) | Archived; never accepted (Proposed); replaced by ADR-0016 | 2026-12-21 | None |
| Configurable household session duration | [ADR-0014](ADR-0014-configurable-household-session-duration.md) | Accepted | 2026-12-17 | [08 Concepts](../08-crosscutting-concepts/README.md) |
| Connect personal Google accounts through the DomusMind core | [ADR-0031](ADR-0031-connect-personal-google-accounts.md) | Proposed | 2026-12-30 | [05 Blocks](../05-building-block-view/README.md), [06 Runtime](../06-runtime-view/README.md) |
| Consolidate product and source while retaining justified runtime boundaries | [Archived ADR-0024](archive/ADR-0024-integrated-platform-and-runtime-boundaries.md) | Archived; never accepted (Proposed); replaced by ADR-0016 and ADR-0017 | 2026-12-23 | None |
| Enforce the architecture with Roslyn analyzers and architecture tests | [ADR-0024](ADR-0024-enforce-architecture-with-analyzers-and-tests.md) | Accepted | 2026-12-23 | [08 Concepts](../08-crosscutting-concepts/README.md) |
| Expose a REST API through ASP.NET Core controllers | [ADR-0005](ADR-0005-expose-a-rest-api-through-aspnet-core-controllers.md) | Accepted; superseded module by module by ADR-0026 | 2026-03-10 | [03 Context](../03-context-and-scope/README.md), [05 Blocks](../05-building-block-view/README.md), [08 Concepts](../08-crosscutting-concepts/README.md) |
| Expose MCP through an in-process SDK endpoint | [ADR-0011](ADR-0011-expose-mcp-through-an-in-process-sdk-endpoint.md) | Accepted | 2026-10-20 | [03 Context](../03-context-and-scope/README.md), [05 Blocks](../05-building-block-view/README.md), [06 Runtime](../06-runtime-view/README.md), [07 Deployment](../07-deployment-view/README.md) |
| Give each core module its own assembly, schema and DbContext | [ADR-0023](ADR-0023-own-assembly-and-schema-per-new-module.md) | Accepted | 2026-12-23 | [05 Blocks](../05-building-block-view/platform-knowledge-components.md) |
| Interpret family requests in Herd and execute them in DomusMind | [Archived ADR-0022](archive/ADR-0022-interpret-family-requests-in-herd.md) | Archived; never accepted (Proposed) | 2026-12-22 | None |
| Keep authentication local and separate from member identity | [ADR-0002](ADR-0002-keep-authentication-local-and-separate-from-member-identity.md) | Accepted | 2026-03-10 | [03 Context](../03-context-and-scope/README.md), [05 Blocks](../05-building-block-view/README.md), [08 Concepts](../08-crosscutting-concepts/README.md) |
| Keep durable work in PostgreSQL, without a message broker | [ADR-0018](ADR-0018-durable-work-in-postgresql.md) | Accepted | 2026-12-23 | [05 Blocks](../05-building-block-view/platform-target-containers.md), [08 Concepts](../08-crosscutting-concepts/README.md) |
| Keep every removal in a core-wide ledger that outlives a restore | [ADR-0027](ADR-0027-keep-removals-in-a-core-wide-ledger.md) | Accepted | 2026-12-24 | [05 Blocks](../05-building-block-view/platform-knowledge-components.md), [08 Concepts](../08-crosscutting-concepts/README.md) |
| Keep family Agenda delivery and qualify a private Shepherd channel | [Archived ADR-0018](archive/ADR-0018-keep-family-agenda-and-qualify-private-agent-channel.md) | Archived; never accepted (Proposed) | 2026-12-21 | None |
| Keep one Telegram receiver and store conversations in DomusMind | [ADR-0015](ADR-0015-keep-one-telegram-receiver-and-store-conversations.md) | Accepted | 2026-12-23 | [05 Blocks](../05-building-block-view/telegram-components.md), [06 Runtime](../06-runtime-view/telegram-flows.md), [08 Concepts](../08-crosscutting-concepts/telegram-safety-and-delivery.md) |
| Keep specs only while their issue is open | [ADR-0032](ADR-0032-keep-specs-only-while-their-issue-is-open.md) | Accepted | 2026-12-31 | [02 Constraints](../02-constraints/README.md) |
| Run reviewed recipes and open work on nodes | [ADR-0033](ADR-0033-run-reviewed-recipes-and-open-work-on-nodes.md) | Accepted | 2026-12-31 | None recorded |
| Map explicitly without AutoMapper | [ADR-0006](ADR-0006-map-explicitly-without-automapper.md) | Accepted | 2026-03-10 | [05 Blocks](../05-building-block-view/README.md), [08 Concepts](../08-crosscutting-concepts/README.md) |
| Own household documents and project only permitted search evidence | [Archived ADR-0017](archive/ADR-0017-own-documents-and-project-search.md) | Archived; never accepted (Proposed) | 2026-12-21 | None |
| Own Telegram polling and publications in DomusMind | [Archived ADR-0014](archive/ADR-0014-own-telegram-polling-and-publications-in-domusmind.md) | Archived; superseded by ADR-0015 | 2026-12-14 | None |
| Pilot an OIDC BFF in development | [ADR-0010](ADR-0010-pilot-oidc-bff-in-development.md) | Accepted | 2026-10-28 | [06 Runtime](../06-runtime-view/README.md), [07 Deployment](../07-deployment-view/README.md), [08 Concepts](../08-crosscutting-concepts/README.md) |
| Production OIDC and explicit application access binding | [ADR-0013](ADR-0013-production-oidc-and-explicit-access-binding.md) | Accepted | 2026-12-16 | [06 Runtime](../06-runtime-view/README.md), [07 Deployment](../07-deployment-view/README.md), [08 Concepts](../08-crosscutting-concepts/README.md) |
| Protect MCP with in-process OpenIddict | [Archived ADR-0013](archive/0013-protect-mcp-with-in-process-openiddict.md) | Archived; never accepted (Proposed) | 2026-10-20 | [06 Runtime](../06-runtime-view/README.md) |
| Reach machines through an outbound node program, not SSH | [ADR-0019](ADR-0019-reach-machines-through-an-outbound-node-program.md) | Accepted | 2026-12-23 | [05 Blocks](../05-building-block-view/platform-node-components.md), [03 Context](../03-context-and-scope/platform-target-context.md), [07 Deployment](../07-deployment-view/README.md) |
| Reach the target incrementally, replacing one running part at a time | [ADR-0020](ADR-0020-migrate-incrementally.md) | Accepted | 2026-12-23 | [07 Deployment](../07-deployment-view/README.md), [11 Risks](../11-risks-and-technical-debt/README.md) |
| Recover the existing family audience after receiver outages | [Archived ADR-0020](archive/ADR-0020-revalidate-audience-after-a-bounded-receiver-restart.md) | Archived; never accepted (Proposed) | 2026-12-22 | [06 Runtime](../06-runtime-view/telegram-flows.md) |
| Retain Owl topics across Telegram turns | [Archived ADR-0023](archive/ADR-0023-retain-owl-topics-across-telegram-turns.md) | Archived; never accepted (Proposed) | 2026-12-22 | None |
| Route every model call through the core | [ADR-0028](ADR-0028-route-every-model-call-through-the-core.md) | Accepted | 2026-12-24 | [05 Blocks](../05-building-block-view/platform-target-containers.md) |
| Run agents on pulled work with typed core tools and stored skill versions | [ADR-0022](ADR-0022-agents-pull-work-and-use-typed-core-tools.md) | Accepted | 2026-12-23 | [05 Blocks](../05-building-block-view/platform-agents-host-components.md) |
| Run commands and queries through a fixed decorator chain | [ADR-0025](ADR-0025-run-commands-and-queries-through-a-fixed-decorator-chain.md) | Accepted | 2026-12-23 | [08 Concepts](../08-crosscutting-concepts/README.md) |
| Run DomusMind as a core, an agents host and a node program | [ADR-0017](ADR-0017-platform-containers.md) | Accepted | 2026-12-23 | [03 Context](../03-context-and-scope/platform-target-context.md), [05 Blocks](../05-building-block-view/platform-target-containers.md) |
| Store family files in Nextcloud behind an asynchronous storage port | [ADR-0029](ADR-0029-store-family-files-in-nextcloud-behind-a-storage-port.md) | Superseded by ADR-0030 | 2026-12-25 | Historical |
| Store family files on a configured filesystem | [ADR-0030](ADR-0030-store-family-files-on-a-configured-filesystem.md) | Accepted | 2026-12-26 | [05 Blocks](../05-building-block-view/README.md), [07 Deployment](../07-deployment-view/README.md), [11 Risks](../11-risks-and-technical-debt/README.md) |
| Supervise selected-child Shepherd activation | [ADR-0012](ADR-0012-supervise-selected-child-shepherd-activation.md) | Accepted | 2026-12-13 | None recorded |
| Use an internal application mediator | [ADR-0001](ADR-0001-use-an-internal-application-mediator.md) | Accepted; extended by ADR-0025 | 2026-03-10 | [04 Strategy](../04-solution-strategy/README.md), [05 Blocks](../05-building-block-view/README.md), [06 Runtime](../06-runtime-view/README.md) |
| Use delegated Graph auth for Outlook calendar ingestion | [ADR-0003](ADR-0003-use-delegated-graph-auth-for-outlook-calendar-ingestion.md) | Accepted | 2026-04-07 | [03 Context](../03-context-and-scope/README.md), [06 Runtime](../06-runtime-view/README.md), [08 Concepts](../08-crosscutting-concepts/README.md) |
| Use EF Core directly without generic repositories | [ADR-0007](ADR-0007-use-ef-core-directly-without-generic-repositories.md) | Accepted | 2026-03-10 | [05 Blocks](../05-building-block-view/README.md), [08 Concepts](../08-crosscutting-concepts/README.md) |
| Use GUID-backed strongly typed identifiers | [ADR-0009](ADR-0009-use-guid-backed-strongly-typed-identifiers.md) | Accepted | 2026-10-01 | [04 Strategy](../04-solution-strategy/README.md), [05 Blocks](../05-building-block-view/README.md), [08 Concepts](../08-crosscutting-concepts/README.md) |
| Use ULID-based strongly typed identifiers | [Archived ADR-0009](archive/0009-use-ulid-based-strongly-typed-identifiers.md) | Archived; superseded by ADR-0009 | 2026-10-01 | None |
| Write each use case as one file with its endpoint, inside its module | [ADR-0026](ADR-0026-write-each-use-case-as-one-file-with-its-endpoint.md) | Accepted | 2026-12-24 | [08 Concepts](../08-crosscutting-concepts/README.md) |

## Archive

[`archive/`](archive/legacy-adr-index.md) keeps the records that were not carried over: superseded records and proposals that were never accepted. They keep their original file names, status and content, and use the old numbering. A note under each title gives the reason. [`legacy-adr-index.md`](archive/legacy-adr-index.md) is the former `docs/adr/` index. An archived proposal binds nothing; a new record is needed to adopt any part of it.

## Former numbers

Before 23 December 2026, records lived in two places: `docs/adr/` and this section. ADR-0014 was used in both.

| Former number | Now |
| --- | --- |
| ADR-0001 (`docs/adr/`) | [ADR-0001](ADR-0001-use-an-internal-application-mediator.md) |
| ADR-0002 (`docs/adr/`) | [ADR-0002](ADR-0002-keep-authentication-local-and-separate-from-member-identity.md) |
| ADR-0003 (`docs/adr/`) | [ADR-0003](ADR-0003-use-delegated-graph-auth-for-outlook-calendar-ingestion.md) |
| ADR-0004 (`docs/adr/`) | [ADR-0004](ADR-0004-build-a-domain-centric-modular-monolith.md) |
| ADR-0005 (`docs/adr/`) | [ADR-0005](ADR-0005-expose-a-rest-api-through-aspnet-core-controllers.md) |
| ADR-0006 (`docs/adr/`) | [ADR-0006](ADR-0006-map-explicitly-without-automapper.md) |
| ADR-0007 (`docs/adr/`) | [ADR-0007](ADR-0007-use-ef-core-directly-without-generic-repositories.md) |
| ADR-0008 (`docs/adr/`) | [ADR-0008](ADR-0008-collaborate-across-modules-through-persisted-domain-events.md) |
| ADR-0009 (`docs/adr/`), ULID identifiers | [Archived](archive/0009-use-ulid-based-strongly-typed-identifiers.md) |
| ADR-0010 (`docs/adr/`) | [ADR-0009](ADR-0009-use-guid-backed-strongly-typed-identifiers.md) |
| ADR-0011 (`docs/adr/`) | [ADR-0010](ADR-0010-pilot-oidc-bff-in-development.md) |
| ADR-0012 (`docs/adr/`) | [ADR-0011](ADR-0011-expose-mcp-through-an-in-process-sdk-endpoint.md) |
| ADR-0013 (`docs/adr/`), MCP with OpenIddict | [Archived](archive/0013-protect-mcp-with-in-process-openiddict.md) |
| ADR-0014 (`docs/adr/`), child Shepherd activation | [ADR-0012](ADR-0012-supervise-selected-child-shepherd-activation.md) |
| ADR-0014 (section 09), Telegram polling | [Archived](archive/ADR-0014-own-telegram-polling-and-publications-in-domusmind.md) |
| ADR-0015 | [ADR-0013](ADR-0013-production-oidc-and-explicit-access-binding.md) |
| ADR-0016 | [ADR-0014](ADR-0014-configurable-household-session-duration.md) |
| ADR-0017 | [Archived](archive/ADR-0017-own-documents-and-project-search.md) |
| ADR-0018 | [Archived](archive/ADR-0018-keep-family-agenda-and-qualify-private-agent-channel.md) |
| ADR-0019 | [Archived](archive/ADR-0019-compose-independent-platform-products.md) |
| ADR-0020 | [Archived](archive/ADR-0020-revalidate-audience-after-a-bounded-receiver-restart.md) |
| ADR-0021 | [Archived](archive/ADR-0021-compose-answers-from-authorized-document-evidence.md) |
| ADR-0022 | [Archived](archive/ADR-0022-interpret-family-requests-in-herd.md) |
| ADR-0023 | [Archived](archive/ADR-0023-retain-owl-topics-across-telegram-turns.md) |
| ADR-0024 | [Archived](archive/ADR-0024-integrated-platform-and-runtime-boundaries.md) |
| ADR-0025 | [ADR-0015](ADR-0015-keep-one-telegram-receiver-and-store-conversations.md) |
