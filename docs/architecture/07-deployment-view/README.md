---
title: Deployment View
arc42-section: "07"
description: How DomusMind's single application image, its PostgreSQL database and the separate public site map onto self-hosted, hosted and development infrastructure.
---

# Deployment View

DomusMind has three materially different deployment variants: the **self-hosted household installation** (the product runtime), the **public site** (marketing and documentation, no product data), and the **local development environment**. The build and release pipelines that produce the artifacts are operational concerns and live in [DevOps](../../devops.md).

## Infrastructure Level 1: Self-Hosted Installation

### Overview

A household runs DomusMind on one Docker host as a Compose stack, defined by the one maintained [`deploy/docker-compose.yml`](../../../deploy/docker-compose.yml) and shipped with the release as `domusmind-deploy-<version>.zip` (the same files are packaged for commit builds by [`scripts/package-deploy.sh`](../../../scripts/package-deploy.sh)). The stack follows [ADR-0017](../09-architecture-decisions/ADR-0017-platform-containers.md): PostgreSQL, the core (API and SPA), the agents host and, by default, a local Ollama server for the model gateway. An OpenAI-compatible endpoint can replace Ollama with the external-interpreter Compose override. The operator supplies installation values in a host-side `.env` (template: [`deploy/.env.example`](../../../deploy/.env.example)) and, for external access, their own TLS-terminating reverse proxy. The earlier Aspire-generated installation bundle is retired: it could not express the PostgreSQL initialisation, the agents host or the backup scripts.

![DomusMind deployment overview](./diagrams/domusmind-deployment-overview.png)
<!-- diagram-source: ./diagrams/domusmind-deployment-overview.mmd sha256:df907c1f03392f9583290a05237619f7bce716ccd5e52b2c6f507a4a226477bd png-sha256:4f7c09d8dc14ce5ababd11655a3f5e763c34fd7738e66c2b9d55f096d140812d -->

- **`domusmind`** is the only published service. Its image is built by [`src/backend/DomusMind.Api/Dockerfile`](../../../src/backend/DomusMind.Api/Dockerfile): a Node stage builds the web app, a .NET SDK stage publishes the API with the web app's `dist` copied into `wwwroot`, and the runtime stage is `mcr.microsoft.com/dotnet/aspnet:10.0` listening on plain HTTP port 8080. The container maps to host port `APP_PORT` (default `24365`).
- **`agents-host`** is a second image of the same release ([`DomusMind.Agents.Host/Dockerfile`](../../../src/backend/DomusMind.Agents.Host/Dockerfile), `ghcr.io/<owner>/domusmind-agents`, same tags). It has no published port and no database but its own. It reaches the core at `http://domusmind:8080` and addresses it by the public origin (`Core__Origin`): the Production core accepts only requests for its HTTPS origin, so the host sends `X-Forwarded-Proto` and `X-Forwarded-Host`, and the core trusts forwarded headers only from the agents host, which has a fixed address on the Compose network (`AGENTS_HOST_ADDRESS`), and from the network gateway (`DOMUSMIND_GATEWAY`, how a local reverse proxy appears). The rest of the network is not trusted; the release smoke test proves a throwaway container is refused. The host starts after the core is healthy and migrates its own database.
- **`postgres`** (`pgvector/pgvector:pg17`) has no host port; only the programs reach it over the Compose network, and the backup scripts run inside it with `docker compose exec`. On first initialisation [`postgres/10-init.sh`](../../../deploy/postgres/10-init.sh) creates one role and one database per program: `domusmind` (with the `vector` extension), `agents` and the removal ledger `removals` ([ADR-0027](../09-architecture-decisions/ADR-0027-keep-removals-in-a-core-wide-ledger.md)); each role connects only to its own database. Module schemas are created by the core's migrations at start. The programs wait for its `pg_isready` health check before starting.
- **Model gateway.** The core is the only caller of models ([ADR-0028](../09-architecture-decisions/ADR-0028-route-every-model-call-through-the-core.md)). Compose passes it one OpenAI-compatible endpoint (`Models__Endpoints__0__*`, local by default and pointing at the bundled Ollama, with the chat and embedding model names) and gives the agents host only the model name. A different gateway is an operator input.
- **`postgres_data`** holds the three databases. **`documents`** holds the private Documents state and, with the default storage configuration, its managed PDFs. **`data_protection_keys`** persists the ASP.NET Core Data Protection key ring used to protect sign-in sessions and stored secrets. **`ollama_data`** persists the optional local model download; model weights do not contain household notes. Preserve the Data Protection volume when moving or restoring an installation so they remain valid (see [Backup and restore](#backup-and-restore)).
- **`ollama`** is reachable only on the Compose network. The one-shot `ollama-model` resource downloads `llama3.2:3b` into `ollama_data` before the API starts in the default configuration. The external-interpreter override omits both resources.
- **Reverse proxy** is not part of the stack. The container speaks HTTP only; HTTPS and external exposure are the operator's responsibility, following the pattern `<https://domusmind.example.com> -> <http://host:24365`>. Forwarded scheme, host and client address are honored only from explicitly configured proxy IPs or networks; forwarded hosts can also be allowlisted. The proxy owns public HTTP-to-HTTPS redirection.
- **Application diagnostics** use the image health check against `/api/system/ping`; Compose exposes its health status. The API logs the image version and commit at startup. Swagger is enabled in Development and disabled by default in Production, where an operator can enable it through configuration.
- **Sign-in and Telegram** are passed through as settings: Production requires `Authentication__Mode=oidc-bff` with the operator's OIDC provider ([ADR-0013](../09-architecture-decisions/ADR-0013-production-oidc-and-explicit-access-binding.md)); Telegram is off unless the operator enables it and mounts the bot token file with the overlay.
- **Microsoft identity platform and Graph** are reached outbound only when a member connects an Outlook calendar; the Graph client and the periodic refresh worker run inside the `domusmind` process (see [ADR-0003](../09-architecture-decisions/ADR-0003-use-delegated-graph-auth-for-outlook-calendar-ingestion.md)).
- **MCP** uses the same API container and database. OAuth and household capability switches are disabled by default; enabling a named-agent agenda grant requires the operator's TLS endpoint, OAuth issuer and resource configuration. No separate MCP service is deployed ([ADR-0011](../09-architecture-decisions/ADR-0011-expose-mcp-through-an-in-process-sdk-endpoint.md)).

On every start the application applies pending EF Core migrations, then runs the optional bootstrap-admin seed and the supported-language seed before serving requests ([`Program.cs`](../../../src/backend/DomusMind.Api/Program.cs)). There is no separate migration job.

### Topology Rationale

One household installs one instance, and the whole product ships as one image because the backend is a single modular monolith ([ADR-0004](../09-architecture-decisions/ADR-0004-build-a-domain-centric-modular-monolith.md)) and the web app is served from that same process, so the browser always talks same-origin to `/api` and no CORS or second web server is needed. Multi-tenant hosting is not a driver of the topology.
<!-- pdac:cite id="CON-PRODUCT-CURRENT-SCOPE" digest="sha256:712cd316aac1fd24611302e73d6ea6188ac716501d36a7ecad9072f8bfc9d0c4" -->

Keeping PostgreSQL off the host network makes the application the single entry point to household data; all authentication and family-scoped authorization happen in that process (see [Crosscutting Concepts](../08-crosscutting-concepts/README.md#authentication-authorization-and-identity-separation)).

### Quality and Performance Characteristics

- **Single instance.** The stack runs one application replica. The external-calendar sync lease (a database-backed lease per connection) prevents overlapping syncs between the worker and user-triggered syncs. Shared-list change notices use an in-process notifier and server-sent events, so multiple application replicas would need a shared notification channel. The reverse proxy must pass `text/event-stream` responses through without buffering; clients reconnect and reload the list after a disconnect.
- **Availability** relies on `restart: unless-stopped` for every service. PostgreSQL, the core (`GET /api/system/ping`) and the agents host (`GET /alive`) have health checks that Compose reports; the agents host waits for a healthy core. When the agents host is down, the web app, Agenda and lists keep working.
- **Upgrades** replace the image and restart; schema migration happens at startup, so an upgrade is a restart that may take longer while migrations run.
- **Transport security** is outside the container. The container has no HTTPS listener. Forwarded-header middleware runs before HTTPS redirection and accepts headers only from configured proxy sources; production requires the configured HTTPS origin through a trusted proxy; direct HTTP and mismatched hosts are denied except for the internal health probe. Development retains its isolated HTTP option. The production overlay binds the backend to loopback by default.

### Building Block Mapping

| Building block or artifact | Infrastructure element | Environment |
| --- | --- | --- |
| `DomusMind.Api` with `Application`, `Domain`, `Infrastructure`, `Contracts` (one process) | `domusmind` container, port 8080 | Self-hosted |
| `DomusMind.Mcp` protocol adapter | Inside the `domusmind` container; `/mcp` on the same published port when configured | Self-hosted |
| Web app (`src/web/app`, React + Vite build) | Static files in the `domusmind` container's `wwwroot`, SPA fallback in ASP.NET Core | Self-hosted |
| `ExternalCalendarRefreshWorker` hosted service | Inside the `domusmind` process | Self-hosted |
| `DomusMindDbContext` schema, event log and module schemas | `postgres` container, database `domusmind`, volume `postgres_data` | Self-hosted |
| `DomusMind.Agents.Host` | `agents-host` container; database `agents` | Self-hosted |
| Removal ledger (`DomusMind.Modules.Removals`) | `postgres` container, database `removals`, backed up as its own snapshot | Self-hosted |
| Private document store (`DomusMind.Modules.Documents`) | `documents` volume at `/var/lib/domusmind/documents` | Self-hosted |
| Backup and restore scripts | [`deploy/backup/`](../../../deploy/backup/), run on the Docker host against a restic repository the operator provides | Self-hosted |
| ASP.NET Core Data Protection key ring | `domusmind` container, volume `data_protection_keys` | Self-hosted |
| Container images | GHCR `ghcr.io/<owner>/domusmind` and `ghcr.io/<owner>/domusmind-agents` | Registry |
| Compose file, `.env.example`, PostgreSQL initialisation, backup scripts, runbooks | `domusmind-deploy-<version>.zip`, a stable or commit-build GitHub Release asset | Distribution |

## Proposed Telegram placement and cutover

This accepted target adds hosted workers and additive PostgreSQL control tables inside the existing API/database deployment, not a separate bot container, broker, scheduler service or Herd daemon. It follows [ADR-0015](../09-architecture-decisions/ADR-0015-keep-one-telegram-receiver-and-store-conversations.md) and still requires later runtime acceptance. The diagrams above show the existing installation, not an activated Telegram integration.

The owner supplied the placement and current Herd pairing behavior in [#394](https://github.com/juangcarmona/domusmind/issues/394); this worker did not inspect the live host, bot or credentials. The read-only operator provider-route check is recorded below and did not test authentication, connectivity or inference. The placement keeps the current app/SPA port and PostgreSQL isolation unchanged. Polling uses outbound HTTPS to the Bot API; there is no Telegram ingress port or public webhook to provision.

| Concern | Selected deployment boundary |
| --- | --- |
| Continuous ingress | One `TelegramIngressWorker` in the existing DomusMind API process, one outstanding poll per numeric bot, durable lease/checkpoint in the existing database |
| Publications/delivery | One API-hosted due-job/outbox loop using the existing background-service pattern; read-only `DailyAgenda` is deterministic, not a second Herd scheduled mission |
| Token | Operator's protected runtime secret facility, resolved only by the Bot API adapter; coordinate rotation with the existing Herd sender. Do not copy secret files or commit runtime values |
| Inference | The family bot answers direct Agenda, shopping and basic inventory questions from DomusMind. |
| Provider qualification | A read-only operator check on 2026-12-14 found one saved `OpenAICompatible`/`Hosted` route target with a configured model with a `chat/completions` endpoint path. Authentication, connectivity and inference were not tested, and the real model version was not verified. Do not publish endpoint, credentials or household identifiers. Interactive inference remains unqualified until the retained route is tested for reachability, structured-output capability and all fallback disclosures; daily Agenda needs no model |
| Existing loopback model | Preserve its loopback bind and concurrency. Do not substitute an unreachable loopback URL or agent URL for a supported endpoint, expose it on the LAN, or create a tunnel in this slice |
| Herd compatibility | Existing producer sends and unrelated missions remain unchanged. Household reads and scheduled Agenda operate independently of Herd. |

### Ordered activation by later delivery children

1. Deploy additive schema and code with polling, replies and every publication disabled. Preserve current app authentication, networking, unrelated missions and source data. Runtime deployment/approval is not part of this documentation PR.
2. The operator records the bot's ingress ownership handover: finish/stop Herd's interactive pairing poll for this bot, retain its existing sending configuration, then start only the DomusMind poller. Do not run Herd pairing again while DomusMind owns ingress. A competing-consumer conflict keeps the integration paused; never fight it with aggressive retries.
3. After the existing ordinary-member Herd pairing is complete, the group owner promotes the bot to administrator with only the minimum management status needed for reliable `getChatMember`/membership-event reception. Give no delete, invite, restrict, promote or other optional powers. This deliberately does not follow Herd's ordinary-member-only pairing procedure after promotion. Qualify that existing producer sends still work; if they do not, leave DomusMind paused and restore the old ownership/rights rather than changing Herd blindly.
4. Verify actual mention and membership-event reception on the deployed Bot API. `setMySettings` is known to exist in the supplied evidence, but method availability is not proof of `can_read_all_group_messages` behavior. The selected minimum-admin mode avoids relying on that version-specific setting; no automatic privacy toggle or optimistic fallback is required. Ordinary content is still discarded before storage/inference.
5. Establish the initial checkpoint/time floor without invoking stale queued messages. Each person completes their authenticated numeric binding; the manager attests the complete roster and verifies fresh evidence. The manager then decides, once, what the bot can do in the group. Missing identity, admin capability or continuous membership evidence is a real runtime pause, never bypassed with DB edits or fabricated tokens.
6. Observe the [verified behaviour](../06-runtime-view/telegram-verification.md) on the intended installation: eligible Spanish middle mention, ordinary-text rejection, revocation/outsider pause, restart/uncertainty, producer compatibility and an explicitly enabled test publication. Configure and disclose a reachable supported provider before claiming inferred answers. No label, CI run or product acceptance proves these connected outcomes.

Rollback first pauses jobs/pairing and invalidates queued authority, then stops the DomusMind poller and closes any in-flight sends conservatively. Only after its lease/ownership is released may the operator restore a previous pairing consumer. Keep replay fences; do not replay retained content, delete authorization records to bypass consent, or automatically demote/reconfigure a bot used by unrelated producers. Schema rollback is not required for the additive disabled records.

### Possible future transfer of Telegram ingress

The [Platform Family candidate](https://github.com/juangcarmona/domusmind/pull/427) keeps the single DomusMind poller. The receiver already owns the cursor, membership evidence and epoch used by the grant and occurrence checks in PostgreSQL. Keeping that ownership lets the family use explicit reads and scheduled Agenda through the same bot. The Herd specialist uses an outbound request with a projected result, while DomusMind keeps control of the audience and delivery.

Herd revision `1d1b8310cca68dd94e0d512aa9ef800082585a87` proposes common Telegram intake and managed triggers. That transfer is outside this candidate and needs joint product and architecture approval. If approved, qualify the cutover with a synthetic group and a restored checkpoint first.

1. Agree who owns the numeric bot, cursor, lease and fencing epoch, which events are forwarded and how DomusMind verifies the current actor, roster and authority. Define replay, deduplication and age limits. Agenda consent, scheduled occurrences and delivery journaling remain with DomusMind unless separately approved.
2. Pause intake for the cutover, record the checkpoint, drain or close in-flight work, and end the old lease before enabling the new owner. Revalidate the exact bot, chat and roster in the new epoch. Preserve recorded and uncertain occurrences and discard stale invocation bodies.
3. Demonstrate one effective receiver, revocation during a request, duplicate update handling, old sends without replay and a rollback. Reverse ownership only after the new receiver releases its lease, then revalidate before resuming disclosure. Keep the existing delivery and phone acceptance separate from this exercise.

<!-- pdac:cite id="FR-TELEGRAM-PAIRING" digest="sha256:05f59ee070641d886da38399e14adb41e5b108ab5788f9725e63207b8e552a56" -->
<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:bc757f6fdf8ffe5ba15a383e654c3740511dd4485b5640fffbf61c9d244fb1e1" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba" -->

### Home Assistant reads and confirmed actions

The core's Operation module reads an approved sensor, presence or device state from the Home Assistant connection assigned to that home. The deployment operator provides `Operation:HomeAssistant:Connections:<connection-id>:Endpoint` and `Operation:HomeAssistant:Connections:<connection-id>:TokenFile` for each connection ID before registering it. Use a trusted HTTPS origin and an absolute path to a mounted token file readable only by the core. The token file can be replaced without editing the connection record. The address and token stay in the core's private deployment configuration.

The transport reads one entity with Home Assistant's `GET /api/states/{entity_id}` and reports the state, unit and time supplied by that instance. It refuses redirects. Camera images use a separate delivery path that is pending. Configuration does not review the operation or open the home to members. The existing connection, household and entity checks still apply before the call and before the result is shown. Without a configured mapping the result is unavailable.

The operator picks an unregistered mapping in Administration → Connections and registers it in `/api/operation/homes`. The operator-only list shows mappings with a configured endpoint and a mounted credential file. An optional deployment `Label` provides the name displayed to operators. Otherwise the UI shows a numbered Home Assistant connection. The list returns only the opaque mapping identifier and label. A separately reviewed catalogue preflight calls `GET /api/states` before household enablement to find supported entity IDs. It retains only those IDs, up to 4,096 entries and 4 MiB of response data, and discards states and labels. A failed or incomplete refresh keeps the last catalogue and clears its verification. A successful refresh preserves classification and restrictions and marks missing entities absent. Catalogue discovery never grants state reading.

The operator separately reviews the exact state-read operation and verifies it against a discovered or already known entity. Verification performs a single read against that installation and records the entity identity without storing its state. The connection stays disabled until the operator explicitly enables it. A reported failure during operator verification clears that operation's verification. The operator assigns the connection to one household and the manager opens it after seeing the disclosure. The manager can classify or restrict discovered entities in Settings. Batch classification applies one room and type to selected present and unclassified entities in one home revision. It leaves restricted devices, security devices and existing classifications outside the batch. The catalogue does not import Home Assistant rooms.

A separate operator review enables the household manager to preview Home Assistant areas for an assigned, enabled connection. The core connects to that connection's trusted origin at `wss://<origin>/api/websocket`. A reverse proxy must forward WebSocket upgrades for this path. It reads only the area, device and entity registries under a shared timeout and bounded messages. Entity area takes priority, followed by its device and parent-device associations. The preview only shows existing, present entities awaiting classification and leaves unknown associations unassigned. Previewing stores no registry data. A manager can confirm the suggested rooms for eligible entities whose room is still empty. Saving checks the home revision and reads current associations again. If they differ from the confirmed preview, the manager must review the new mapping. Saving records only the room. A device still needs classification before use. A separate display-name review allows bounded labels alongside entity IDs in the manager preview. The preview prefers the user-set entity name to its registry original name and the user-set device name to the registry name of that exact device. The response carries only those labels, and the room-only save neither stores them nor uses them to match entities.

An operator can check the action services advertised by one configured installation before enabling it. The bounded `GET /api/services` preview returns only exact service keys DomusMind supports, and discards provider fields and metadata. The preview issues no action, stores no result and grants no verification or authorization.

For an independently reviewed and verified action, the core sends one request to Home Assistant's `POST /api/services/{domain}/{service}` after consuming the member's confirmation. The request names only the authorized entity. Power verbs map to the device's light, switch or fan service, open and close to cover services, and lock and unlock to lock services. Each exact service has its own operation review. The previous generic `call-service` grant cannot authorize the HTTP transport. Any uncertain response remains unknown and the command is never repeated. The operator workflows currently verify reads only, so adding a connection does not activate actions.

The discovered-action gateway starts with Home Assistant's native climate entity contract. It combines service selectors with the individual entity's supported features, modes and target-temperature limits. Older climate entities use the installation's temperature unit from Home Assistant's configuration API. Each action names one classified climate entity and carries bounded scalar arguments. The manager reviews the broader action disclosure in DomusMind. An existing home keeps its prior scope until that review. The previous individual operation reviews continue to govern legacy actions. The gateway needs no additional Home Assistant service or integration. The scope excludes scripts, scenes, areas and ambiguous selectors. See [Home Assistant climate entities](https://contributors.home-assistant.io/core/entities/climate/) and the [climate service metadata](https://github.com/home-assistant/core/blob/dev/homeassistant/components/climate/services.yaml).

<!-- pdac:cite id="FR-HOME-ACTIONS" digest="sha256:e51cfc7d9b5d888bebdab8ba9400478c6b3cf8608d75ac9141251a0299c05ffe" -->
<!-- pdac:cite id="BR-CONFIGURED-IS-NOT-AUTHORIZED" digest="sha256:41526ec53a90ed9cfe1da24249f24e8c46a793bc39bb07f6113e62a37402c60a" -->
<!-- pdac:cite id="BR-HOME-ACCESS" digest="sha256:36d19ef339170ad2f6463deb57f98645c8f3508a26eb5c97eb48d8a069711868" -->
<!-- pdac:cite id="FR-HOME-READINGS" digest="sha256:419c7752d5fd89715b2e8d2da6303040fe977962bf2c97edb866ea2f24ce7e21" -->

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

Development uses .NET Aspire through [`DomusMind.AppHost`](../../../src/backend/DomusMind.AppHost/AppHost.cs). Its development-only Keycloak and Vite resources are never used in a self-hosted installation. The separate distribution AppHost generates a Compose file for commit-build releases; consumers run that generated file with Docker Compose. The development AppHost provisions PostgreSQL, the agents host and the development model stub, and, when the selected provider is Ollama, the local model resource. An OpenAI-compatible provider is configured through development AppHost settings and does not start Ollama.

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

## Backup and restore

The backup is scripted in [`deploy/backup/`](../../../deploy/backup/) and uses [restic](https://restic.net): repository contents are encrypted client-side, snapshots are versioned, and the target is any restic repository. The target is an operator input: for the household it is the second home, reached over the private network, with the passphrase held outside both homes. Hostnames, addresses and paths stay in the owner's private infrastructure repository. restic was chosen over a hand-written archive pipeline because it already provides encryption, deduplication, retention and integrity checks, and no new architectural decision is needed.

| Snapshot | Contents |
| --- | --- |
| `core` | `pg_dump` custom-format dumps of `domusmind` and `agents`; the `documents` and `data_protection_keys` volumes as tar archives; a manifest with checksums |
| `ledger` | The `pg_dump` of `removals` on its own, so it can be taken often and restored first |

A full run pauses the application and agents host while it copies the files and volumes, then the databases, then the ledger. External writers must also be paused. With [ADR-0030](../09-architecture-decisions/ADR-0030-store-family-files-on-a-configured-filesystem.md), the core manifest binds the snapshot to a plaintext archive of the entire family root by SHA-256. The operator keeps that archive alongside the repository for the lifetime of the snapshot. Retention keeps 7 daily, 4 weekly and 12 monthly `core` snapshots and the last 96 `ledger` snapshots by default. The agents database is part of the `core` snapshot: it holds every stored skill version, its evaluations and its history, so restoring only the core would let the host seed version 1 again and lose every later version and the rollback history.

**Restore order**, enforced by `restore.sh`:

1. **The ledger.** Before restoring data, the script compares the full records in both histories. It leaves an equal or newer live ledger untouched, installs a newer snapshot that contains the live history, and stops if the histories diverge or cannot be read. A new host receives the separate ledger snapshot. Replacing a newer ledger requires explicit confirmation after the script reports how many records would be lost.
2. **The DomusMind databases.** `domusmind` and `agents` are recreated and restored.
3. **The files.** `documents` and `data_protection_keys` are emptied and restored. With the family overlay, the archive verified before database changes is extracted into the empty marked root.
4. **Start.** The core and the agents host start; the core reconciles every module against the ledger (Knowledge and Documents: a document deleted after the backup is deleted again, its originals are purged and its index source retired) and keeps reads of removable content closed until it has applied the latest record. If the ledger is missing a record at the module's last applied sequence, those reads stay closed ([ADR-0027](../09-architecture-decisions/ADR-0027-keep-removals-in-a-core-wide-ledger.md)). A skill version waiting for a person is checked against the approvals recorded in the core before activation.

Only logical dumps are restored. A cluster-level or point-in-time restore of the PostgreSQL server must not be used, because it would roll the ledger back with the data it protects; the ledger shares the server with the other databases only because the backup keeps it apart and the restore never copies the cluster. The operator runbook is in [`deploy/README.md`](../../../deploy/README.md#backup-and-restore). [`tests/release-smoke/run.sh`](../../../tests/release-smoke/run.sh) proves the flow with synthetic data. The recovery quality requirement still needs a timed restore on another machine and a supervised power-off before the family depends on it.
<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->
<!-- pdac:cite id="QR-PLATFORM-RECOVERY" digest="sha256:71c71b3216c6f51bfeb8a98b26119192a4eb4cd04b648b0ca9f478658ddbc943" -->

## Production identity

[ADR-0013](../09-architecture-decisions/ADR-0013-production-oidc-and-explicit-access-binding.md) defines the production BFF, operator-only initialization, explicit invitations, stable external binding, immediate session invalidation and staged deployment. The in-process MCP issuer remains separate. See the [operator runbook](../../../deploy/README-identity.md).

## Integrated platform proposal — issue #442

The owner selected one DomusMind product/monorepo. Archived [ADR-0024](../09-architecture-decisions/archive/ADR-0024-integrated-platform-and-runtime-boundaries.md) records the proposed boundary transition; [#445](https://github.com/juangcarmona/domusmind/issues/445) owns this section's detailed target view. The [refinement agreement](../../engineering/platform-442-refinement.md) separates selected direction, current evidence and unresolved design. Existing deployed views remain evidence of the preceding runtime, not a completed migration.

## Configured family storage

[ADR-0030](../09-architecture-decisions/ADR-0030-store-family-files-on-a-configured-filesystem.md) places the original files on an operator-configured filesystem. Compose binds the root to the core. The marker must exist on the intended filesystem before the core creates its layout. PostgreSQL, application keys and document access snapshots use internal volumes. Off-host filesystem and database recovery is qualified under [#454](https://github.com/juangcarmona/domusmind/issues/454).
