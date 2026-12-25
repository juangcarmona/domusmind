---
title: Deployment View
arc42-section: "07"
description: How DomusMind's single application image, its PostgreSQL database and the separate public site map onto self-hosted, hosted and development infrastructure.
---

# Deployment View

DomusMind has three materially different deployment variants: the **self-hosted household installation** (the product runtime), the **public site** (marketing and documentation, no product data), and the **local development environment**. The build and release pipelines that produce the artifacts are operational concerns and live in [DevOps](../../devops.md).

## Infrastructure Level 1: Self-Hosted Installation

### Overview

A household runs DomusMind on one Docker host as a Compose stack. Stable releases use the maintained [`deploy/docker-compose.yml`](../../../deploy/docker-compose.yml), including PostgreSQL, the API and SPA, and the selected Inbox interpreter. Commit builds also provide a Compose file generated from the separate [`DomusMind.Deployment`](../../../src/backend/DomusMind.Deployment/AppHost.cs) Aspire AppHost; this bundle currently covers a fresh installation with the default Ollama provider. Ollama is the default local provider; an OpenAI-compatible endpoint can be selected with the external-interpreter Compose override in the stable release. The operator supplies installation values in a host-side `.env` (stable template: [`deploy/.env.example`](../../../deploy/.env.example)) and, for external access, their own TLS-terminating reverse proxy.

![DomusMind deployment overview](./diagrams/domusmind-deployment-overview.png)
<!-- diagram-source: ./diagrams/domusmind-deployment-overview.mmd sha256:df907c1f03392f9583290a05237619f7bce716ccd5e52b2c6f507a4a226477bd png-sha256:4f7c09d8dc14ce5ababd11655a3f5e763c34fd7738e66c2b9d55f096d140812d -->

- **`domusmind`** is the only published service. Its image is built by [`src/backend/DomusMind.Api/Dockerfile`](../../../src/backend/DomusMind.Api/Dockerfile): a Node stage builds the web app, a .NET SDK stage publishes the API with the web app's `dist` copied into `wwwroot`, and the runtime stage is `mcr.microsoft.com/dotnet/aspnet:10.0` listening on plain HTTP port 8080. The container maps to host port `APP_PORT` (default `24365`).
- **`postgres`** (`postgres:17-alpine`) has no host port; only the app reaches it over the Compose network. The app waits for its `pg_isready` health check before starting.
- **`postgres_data`** holds application and event-log state. **`data_protection_keys`** persists the ASP.NET Core Data Protection key ring used to protect saved assistant provider credentials. **`ollama_data`** persists the optional local model download; model weights do not contain household notes. Preserve the Data Protection volume when moving or restoring an installation so saved credentials remain readable (see [DevOps](../../devops.md#backup-and-restore)).
- **`ollama`** is reachable only on the Compose network. The one-shot `ollama-model` resource downloads `llama3.2:3b` into `ollama_data` before the API starts in the default configuration. The external-interpreter override omits both resources and sends note text to the configured endpoint; the Inbox discloses that data flow. <!-- pdac:cite id="QR-INBOX-PRIVATE-HOUSEHOLD-DATA" digest="sha256:c99869fcf965c6e4358a8b385e562ffe7a0e6e53eba33b6f2fe89c901c19f611" -->
- **Reverse proxy** is not part of the stack. The container speaks HTTP only; HTTPS and external exposure are the operator's responsibility, following the pattern `<https://domusmind.example.com> -> <http://host:24365`>. Forwarded scheme, host and client address are honored only from explicitly configured proxy IPs or networks; forwarded hosts can also be allowlisted. The proxy owns public HTTP-to-HTTPS redirection.
- **Application diagnostics** use the image health check against `/api/system/ping`; Compose exposes its health status. The API logs the image version and commit at startup. Swagger is enabled in Development and disabled by default in Production, where an operator can enable it through configuration.
- **Microsoft identity platform and Graph** are reached outbound only when a member connects an Outlook calendar; the Graph client and the periodic refresh worker run inside the `domusmind` process (see [ADR-0003](../09-architecture-decisions/ADR-0003-use-delegated-graph-auth-for-outlook-calendar-ingestion.md)).
- **MCP** uses the same API container and database. OAuth and household capability switches are disabled by default; enabling a named-agent agenda grant requires the operator's TLS endpoint, OAuth issuer and resource configuration. No separate MCP service is deployed ([ADR-0011](../09-architecture-decisions/ADR-0011-expose-mcp-through-an-in-process-sdk-endpoint.md)).

On every start the application applies pending EF Core migrations, then runs the optional bootstrap-admin seed and the supported-language seed before serving requests ([`Program.cs`](../../../src/backend/DomusMind.Api/Program.cs)). There is no separate migration job.

### Topology Rationale

One household installs one instance, and the whole product ships as one image because the backend is a single modular monolith ([ADR-0004](../09-architecture-decisions/ADR-0004-build-a-domain-centric-modular-monolith.md)) and the web app is served from that same process, so the browser always talks same-origin to `/api` and no CORS or second web server is needed. Multi-tenant hosting is not a driver of the topology.
<!-- pdac:cite id="CON-PRODUCT-CURRENT-SCOPE" digest="sha256:ccb930a3bc6bba4de9538ab5d46424c5c2b8941982f57230df2aebff4b4dae4e" -->

Keeping PostgreSQL off the host network makes the application the single entry point to household data; all authentication and family-scoped authorization happen in that process (see [Crosscutting Concepts](../08-crosscutting-concepts/README.md#authentication-authorization-and-identity-separation)).

### Quality and Performance Characteristics

- **Single instance.** The stack runs one application replica. The external-calendar sync lease (a database-backed lease per connection) prevents overlapping syncs between the worker and user-triggered syncs. Shared-list change notices use an in-process notifier and server-sent events, so multiple application replicas would need a shared notification channel. The reverse proxy must pass `text/event-stream` responses through without buffering; clients reconnect and reload the list after a disconnect.
- **Availability** relies on `restart: unless-stopped` for both services. PostgreSQL and the application have health checks; the app probe calls `GET /api/system/ping` from inside the image.
- **Upgrades** replace the image and restart; schema migration happens at startup, so an upgrade is a restart that may take longer while migrations run.
- **Transport security** is outside the container. The container has no HTTPS listener. Forwarded-header middleware runs before HTTPS redirection and accepts headers only from configured proxy sources; production requires the configured HTTPS origin through a trusted proxy; direct HTTP and mismatched hosts are denied except for the internal health probe. Development retains its isolated HTTP option. The production overlay binds the backend to loopback by default.

### Building Block Mapping

| Building block or artifact | Infrastructure element | Environment |
| --- | --- | --- |
| `DomusMind.Api` with `Application`, `Domain`, `Infrastructure`, `Contracts` (one process) | `domusmind` container, port 8080 | Self-hosted |
| `DomusMind.Mcp` protocol adapter | Inside the `domusmind` container; `/mcp` on the same published port when configured | Self-hosted |
| Web app (`src/web/app`, React + Vite build) | Static files in the `domusmind` container's `wwwroot`, SPA fallback in ASP.NET Core | Self-hosted |
| `ExternalCalendarRefreshWorker` hosted service | Inside the `domusmind` process | Self-hosted |
| `DomusMindDbContext` schema and event log | `postgres` container, database `domusmind`, volume `postgres_data` | Self-hosted |
| ASP.NET Core Data Protection key ring | `domusmind` container, volume `data_protection_keys` | Self-hosted |
| Container image | GHCR `ghcr.io/<owner>/domusmind` | Registry |
| Compose file, `.env.example`, install README | Stable and commit-build GitHub Release assets | Distribution |

## Proposed Telegram placement and cutover

This accepted target adds hosted workers and additive PostgreSQL control tables inside the existing API/database deployment, not a separate bot container, broker, scheduler service or Herd daemon. It follows [ADR-0015](../09-architecture-decisions/ADR-0015-keep-one-telegram-receiver-and-store-conversations.md) and still requires later runtime acceptance. The diagrams above show the existing installation, not an activated Telegram integration.

The owner supplied node-home placement and current Herd pairing behavior in [#394](https://github.com/juangcarmona/domusmind/issues/394); this worker did not inspect the live host, bot or credentials. The read-only operator provider-route check is recorded below and did not test authentication, connectivity or inference. The placement keeps the current app/SPA port and PostgreSQL isolation unchanged. Polling uses outbound HTTPS to the Bot API; there is no Telegram ingress port or public webhook to provision.

| Concern | Selected deployment boundary |
| --- | --- |
| Continuous ingress | One `TelegramIngressWorker` in the existing DomusMind API process, one outstanding poll per numeric bot, durable lease/checkpoint in the existing database |
| Publications/delivery | One API-hosted due-job/outbox loop using the existing background-service pattern; read-only `DailyAgenda` is deterministic, not a second Herd scheduled mission |
| Token | Operator's protected runtime secret facility, resolved only by the Bot API adapter; coordinate rotation with the existing Herd sender. Do not copy secret files or commit runtime values |
| Inference | The family bot answers direct Agenda, shopping and basic inventory questions from DomusMind. The optional [Herd specialist candidate](../../integrations/herd-family-specialist-candidate.md) uses a separate private mTLS endpoint and disclosure consent |
| Provider qualification | A read-only operator check on 2026-12-14 found one saved `OpenAICompatible`/`Hosted` route target configured as `GLM 5.2 (Powerful)` with a `chat/completions` endpoint path. Authentication, connectivity and inference were not tested, and the real model version was not verified. Do not publish endpoint, credentials or household identifiers. Interactive inference remains unqualified until the retained route is tested for reachability, structured-output capability and all fallback disclosures; daily Agenda needs no model |
| Existing loopback model | Preserve its loopback bind and concurrency. Do not substitute an unreachable loopback URL or agent URL for a supported endpoint, expose it on the LAN, or create a tunnel in this slice |
| Herd compatibility | Existing producer sends and unrelated missions remain unchanged. Household reads and scheduled Agenda operate independently of Herd. The optional specialist receives a scoped projection and returns its result to DomusMind for revalidation and delivery |

### Ordered activation by later delivery children

1. Deploy additive schema and code with polling, replies and every publication disabled. Preserve current app authentication, networking, unrelated missions and source data. Runtime deployment/approval is not part of this documentation PR.
2. The operator records the bot's ingress ownership handover: finish/stop Herd's interactive pairing poll for this bot, retain its existing sending configuration, then start only the DomusMind poller. Do not run Herd pairing again while DomusMind owns ingress. A competing-consumer conflict keeps the integration paused; never fight it with aggressive retries.
3. After the existing ordinary-member Herd pairing is complete, the group owner promotes the bot to administrator with only the minimum management status needed for reliable `getChatMember`/membership-event reception. Give no delete, invite, restrict, promote or other optional powers. This deliberately does not follow Herd's ordinary-member-only pairing procedure after promotion. Qualify that existing producer sends still work; if they do not, leave DomusMind paused and restore the old ownership/rights rather than changing Herd blindly.
4. Verify actual mention and membership-event reception on the deployed Bot API. `setMySettings` is known to exist in the supplied evidence, but method availability is not proof of `can_read_all_group_messages` behavior. The selected minimum-admin mode avoids relying on that version-specific setting; no automatic privacy toggle or optimistic fallback is required. Ordinary content is still discarded before storage/inference.
5. Establish the initial checkpoint/time floor without invoking stale queued messages. Each person completes their authenticated numeric binding; the manager attests the complete roster and verifies fresh evidence. Issue explicit read grants after disclosures. Missing identity, admin capability or continuous membership evidence is a real runtime pause, never bypassed with DB edits or fabricated tokens.
6. Observe the [verification scenarios](../06-runtime-view/telegram-verification.md) on the intended installation: eligible Spanish middle mention, ordinary-text rejection, revocation/outsider pause, restart/uncertainty, producer compatibility and an explicitly enabled test publication. Configure and disclose a reachable supported provider before claiming inferred answers. No label, CI run or product acceptance proves these connected outcomes.

Rollback first pauses jobs/pairing and invalidates queued authority, then stops the DomusMind poller and closes any in-flight sends conservatively. Only after its lease/ownership is released may the operator restore a previous pairing consumer. Keep replay fences; do not replay retained content, delete authorization records to bypass consent, or automatically demote/reconfigure a bot used by unrelated producers. Schema rollback is not required for the additive disabled records.

### Possible future transfer of Telegram ingress

The [Platform Family candidate](https://github.com/juangcarmona/domusmind/pull/427) keeps the single DomusMind poller. The receiver already owns the cursor, membership evidence and epoch used by the grant and occurrence checks in PostgreSQL. Keeping that ownership lets the family use explicit reads and scheduled Agenda through the same bot. The Herd specialist uses an outbound request with a projected result, while DomusMind keeps control of the audience and delivery.

Herd revision `1d1b8310cca68dd94e0d512aa9ef800082585a87` proposes common Telegram intake and managed triggers. That transfer is outside this candidate and needs joint product and architecture approval. If approved, qualify the cutover with a synthetic group and a restored checkpoint first.

1. Agree who owns the numeric bot, cursor, lease and fencing epoch, which events are forwarded and how DomusMind verifies the current actor, roster and authority. Define replay, deduplication and age limits. Agenda consent, scheduled occurrences and delivery journaling remain with DomusMind unless separately approved.
2. Pause intake for the cutover, record the checkpoint, drain or close in-flight work, and end the old lease before enabling the new owner. Revalidate the exact bot, chat and roster in the new epoch. Preserve recorded and uncertain occurrences and discard stale invocation bodies.
3. Demonstrate one effective receiver, revocation during a request, duplicate update handling, old sends without replay and a rollback. Reverse ownership only after the new receiver releases its lease, then revalidate before resuming disclosure. Keep the existing delivery and phone acceptance separate from this exercise.

<!-- pdac:cite id="FR-TELEGRAM-PAIRING" digest="sha256:05f59ee070641d886da38399e14adb41e5b108ab5788f9725e63207b8e552a56" -->
<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:d89273880eade987c12a5f2c08bde042de09c5c1b6a08ab9bf89f199a79af353" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba" -->

## Infrastructure Level 1: Public Site

The public site ([`src/web/public`](../../../src/web/public), Astro, `<https://domusmind.org`>) is a static build deployed to **Azure Static Web Apps** by [`public-site-cd.yml`](../../../.github/workflows/public-site-cd.yml) on pushes to `main` that touch it. It has no API, holds no household data and shares no runtime with the product; [`staticwebapp.config.json`](../../../src/web/public/staticwebapp.config.json) only configures navigation fallback.

| Building block or artifact | Infrastructure element | Environment |
| --- | --- | --- |
| Public site static build (`dist`) | Azure Static Web Apps (GitHub environment `production`) | Hosted |

## Infrastructure Level 1: Engineering Documentation Site

The Engineering documentation site is a separate static publication on GitHub
Pages. The [`engineering-site.yml`](../../../.github/workflows/engineering-site.yml)
workflow builds its landing page and self-contained arc42, ADR and ProductShape
snapshots from the repository. It contains no product runtime or household data.
Its deployment uses GitHub's Pages artifact and short-lived OIDC permissions;
it does not share the Azure public-site deployment or credential. The publication
and one-time Pages setup are documented in [Engineering site](../../engineering-site.md).

| Building block or artifact | Infrastructure element | Environment |
| --- | --- | --- |
| Engineering landing page and documentation snapshots | GitHub Pages | Hosted |

## Infrastructure Level 1: Local Development

Development uses .NET Aspire through [`DomusMind.AppHost`](../../../src/backend/DomusMind.AppHost/AppHost.cs). Its development-only Keycloak and Vite resources are never used in a self-hosted installation. The separate distribution AppHost generates a Compose file for commit-build releases; consumers run that generated file with Docker Compose. The development AppHost provisions PostgreSQL, the agents host and the development model stub, and, when the selected provider is Ollama, the local model resource for Inbox interpretation. An OpenAI-compatible provider is configured through development AppHost settings and does not start Ollama.

The development BFF pilot adds a Keycloak container with a fixed test realm and configures the API and Vite web app for OIDC. Its `localhost` HTTP authority is for loopback testing only; a browser reached from another machine needs a trusted HTTPS reverse proxy, an issuer URL reachable by both browser and API, and matching exact Keycloak redirect and web-origin settings. The production Compose stack does not include Keycloak and retains local JWT authentication.

![Local development infrastructure](./diagrams/local-development-infrastructure.png)
<!-- diagram-source: ./diagrams/local-development-infrastructure.mmd sha256:d4c187bfd75ab63b52013eaffbeed9662fc711719de3d65c61acd375f7710fea png-sha256:e7ff95d90d5d36085349ababab048dbac3761704cfc20264e655924528bbef6f -->

Aspire provisions PostgreSQL (the pgvector image, with one database and one role each for the core and the agents host, see [development databases](../../devops.md#development-databases-credentials-and-telegram)) with a data volume and pgAdmin, injects the `domusmind` connection string for the `domusmind_core` role into the API, and starts the agents host after the core is healthy and the stub before it, gives every program a health check (`/health`, and `/` for Vite) that the dashboard shows, and runs the web app from source through Vite, which proxies `/api` to the API. In Development, the API exports HTTP server/client and PostgreSQL spans plus runtime and HTTP metrics to the local Aspire Dashboard when Aspire injects an OTLP endpoint. HTTP traces omit raw paths and query strings; outbound HTTP spans retain the host and method while omitting URL paths and queries. Aspire MCP exposes structured and console logs from resources; application log messages omit identities, credentials, exception contents and household payloads. Unlike the self-hosted image, the SPA is not served by ASP.NET Core here; with no `wwwroot`, the API root redirects to Swagger. See [local development](../../devops.md#local-development-and-aspire-telemetry) for setup.

| Building block or artifact | Infrastructure element | Environment |
| --- | --- | --- |
| `DomusMind.Api` | Aspire project resource `api` | Development |
| `DomusMind.Agents.Host` | Aspire project resource `agents-host`; knows the core address, its client credentials and the `agents` database only | Development |
| `DomusMind.Dev.ModelStub` | Aspire project resource `model-stub`; reached only by the core through `Models:Endpoints` | Development |
| Web app source | Aspire Vite resource `web-app` | Development |
| Database | Aspire PostgreSQL resource (pgvector image, databases `domusmind` and `agents`) with pgAdmin | Development |
| Local model | Aspire Ollama resource with `llama3.2:3b` when `AppHost:StartOllama` is `true` (opt-in); also offered as a model endpoint when `AppHost:AgentsOllamaModel` is set | Development |
| External interpreter | Configured OpenAI-compatible endpoint when selected | Development or self-hosted |

## Skill versions in backups

The agents database holds every stored skill version, its evaluations and its history. A backup of an installation includes the `agents` database together with the core database: restoring only the core would leave the host seeding version 1 again and lose every later version and the rollback history. Seeding never overwrites a stored version, and a repository file that differs from a stored first version is reported, not applied. No backup tooling for the agents database is built ([section 11](../11-risks-and-technical-debt/README.md#skills-slice-issue-449)).

## Production identity

[ADR-0013](../09-architecture-decisions/ADR-0013-production-oidc-and-explicit-access-binding.md) defines the production BFF, operator-only initialization, explicit invitations, stable external binding, immediate session invalidation and staged deployment. The in-process MCP issuer remains separate. See the [operator runbook](../../../deploy/README-identity.md).

## Integrated platform proposal — issue #442

The owner selected one DomusMind product/monorepo. Archived [ADR-0024](../09-architecture-decisions/archive/ADR-0024-integrated-platform-and-runtime-boundaries.md) records the proposed boundary transition; [#445](https://github.com/juangcarmona/domusmind/issues/445) owns this section's detailed target view. The [refinement agreement](../../engineering/platform-442-refinement.md) separates selected direction, current evidence and unresolved design. Existing deployed views remain evidence of the preceding runtime, not a completed migration.

## Proposed: Nextcloud as the store for family files — issue #248

**Proposed, not deployed.** [ADR-0029](../09-architecture-decisions/ADR-0029-store-family-files-in-nextcloud-behind-a-storage-port.md) is Proposed. Hostnames, addresses, paths and capacity figures belong to the owner's private infrastructure repository.

| Element | Proposed placement |
| --- | --- |
| Nextcloud | One instance in the main home, with its own database and cache, reachable by the core and by members over the private network; no public exposure |
| Technical account | One account whose app password is a deployment secret of the core; it owns the managed area and is a group administrator of the family groups only |
| Private document volume | Retired. The new storage starts empty and nothing is migrated |
| Backups | Encrypted and versioned, covering Nextcloud data, its database and its configuration, the DomusMind databases, and the removals ledger on its own cluster. The copy goes to the second home over the private network and the keys are held outside both homes |
| Restore order | Ledger untouched, DomusMind databases, Nextcloud, then the reconciliation scan; document reads stay closed until the scan has finished |
| Change notices | The `webhook_listeners` app may call the core as a hint; correctness does not depend on it |

A real restore on another machine, with an older DomusMind database and a newer Nextcloud, is run and timed before the family depends on the storage.
