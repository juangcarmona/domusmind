---
title: Context and Scope
arc42-section: "03"
description: DomusMind's system boundary, its communication partners, the external interfaces that cross the boundary and the channels they use.
---

# Context and Scope

The system under description is the **DomusMind application**: the API and the web
app it serves, with its own database. The **public site** is a separate static system
in the same repository; it shares no data or runtime with the application and is
shown only to make that separation explicit.

## Business Context

```mermaid
flowchart LR
    member["Household member"]
    manager["Household manager"]
    visitor["Public site visitor"]
    outlook["Microsoft Outlook<br/>(via Microsoft Graph)"]

    subgraph app["DomusMind application"]
        core["Household state:<br/>people, areas, plans, tasks,<br/>lists, meals, Agenda"]
    end

    site["DomusMind public site<br/>(static content)"]

    member -- "plans, tasks, list items, meals;<br/>reads Agenda" --> core
    manager -- "household roster, access,<br/>settings" --> core
    member -- "grants delegated calendar access" --> outlook
    outlook -- "member's calendar entries<br/>(read-only)" --> core
    visitor -- "reads product information" --> site
```

| Partner | Exchanges with DomusMind |
| --- | --- |
| Household member | Records and reads shared household state; may connect a personal Outlook calendar whose entries appear only in their own Agenda scope. |
| Household manager | Everything a member does, plus the household roster, member access and household settings. |
| Microsoft Outlook | Supplies a member's calendar entries through delegated access. DomusMind only reads; nothing flows back. |
| Public site visitor | Reads static product information on the public site. No exchange with the application; outbound links go to the GitHub repository. |

The two human partners and Outlook are the product's actors:

<!-- pdac:cite id="ACT-HOUSEHOLD-MEMBER" digest="sha256:18173726b69715b42a2c09ddd0c09876f486d1abefd93c3131e2cb0d6c4df860" -->
<!-- pdac:cite id="ACT-HOUSEHOLD-MANAGER" digest="sha256:12dacff31d93a8b994bddadabce84831a7ba4c8bf06eb8a15710b673cd66349b" -->
<!-- pdac:cite id="ACT-MICROSOFT-OUTLOOK" digest="sha256:5f796b186efb4d164fd71462cce88157e4857e7e602f35acffee972881c33f54" -->

The product model also names a calendar sync scheduler actor. Architecturally it is
not a partner but a hosted background worker **inside** the boundary; it appears as an
outbound call to Microsoft Graph below.

<!-- pdac:cite id="ACT-CALENDAR-SYNC-SCHEDULER" digest="sha256:af7e16c4a05a0b76bf10ec69cc19e11e7b47c9dbf5c40adf437a3e842f5f1ef8" -->

The public site visitor has no product-model actor; the site's content is governed by
[`docs/design/public-site.md`](../design/public-site.md).

The currently accepted product scope includes no email, push notification, voice,
home-automation or additional calendar-provider integration. The applied MCP Product
Change now adds a remote assistant boundary for a deliberately selected set of
semantic household capabilities. The implementation provides the in-process
transport, authorization boundary, and the first configuration-gated catalog
described below; catalog growth and client interoperability remain separate gates.

<!-- pdac:cite id="CON-PRODUCT-CURRENT-SCOPE" digest="sha256:dd3281f32dbc5b36618fc57d7cfb31e7fc36d89963250aabb97446a39e4b3a66" -->
<!-- pdac:cite id="UC-MCP-USE-HOUSEHOLD-CAPABILITIES" digest="sha256:983919d8a73292e6157665b53b4c61b75fd22a252c3de969f85cf4f8f14ffccb" -->
<!-- pdac:cite id="FR-MCP-EXPOSE-HOUSEHOLD-CAPABILITIES" digest="sha256:4144d2db3a380895c326cfe48c4c564e3c0907f54b55b54a9662851e6f781419" -->
<!-- pdac:cite id="QR-MCP-AUTHORIZATION-AND-PRIVACY" digest="sha256:e501a4b762adffa8e9f433e0985699fb4be337682aa503ba15ea2667ba8bfd54" -->

## Technical Context

```mermaid
flowchart LR
    browser["Browser<br/>(desktop or mobile)"]
    operator["Self-hosting operator"]
    msid["Microsoft identity platform<br/>login.microsoftonline.com"]
    msgraph["Microsoft Graph<br/>graph.microsoft.com"]
    calendarClient["External calendar client"]
    mcpClient["External MCP client"]
    ghcr["Container registry<br/>(GHCR)"]
    swa["Azure Static Web Apps"]

    subgraph app["DomusMind application container"]
        web["Web app (SPA files)"]
        api["REST API"]
        mcp["MCP endpoint /mcp"]
        worker["Calendar refresh worker"]
    end
    db[("PostgreSQL")]

    browser -- "HTTPS: SPA assets" --> web
    browser -- "HTTPS JSON /api,<br/>JWT bearer" --> api
    calendarClient -- "HTTPS GET, private ICS URL" --> api
    mcpClient -- "MCP Streamable HTTP" --> mcp
    mcp --> api
    browser -- "OAuth authorize redirect" --> msid
    api -- "auth-code exchange,<br/>token refresh (MSAL)" --> msid
    api -- "HTTPS REST, delegated token" --> msgraph
    worker -- "HTTPS REST, delegated token" --> msgraph
    api --- db
    worker --- db
    operator -- "pulls image" --> ghcr
    operator -- "environment variables,<br/>first-run setup" --> app
    browser -- "HTTPS: static pages" --> swa
```

The browser is the client of the household-facing SPA. The same API process also
maps the SDK-owned MCP protocol endpoint for external clients; the first catalog is
configuration-gated and uses existing application queries and commands. The SPA and API share an origin, so the web app
calls the API with relative `/api` paths. PostgreSQL is part of the deployment
rather than an external partner; its topology belongs to the
[deployment view](07-deployment-view.md). The MCP boundary is recorded in
[ADR-0011](../adr/0011-expose-mcp-through-an-in-process-sdk-endpoint.md).
<!-- pdac:cite id="FR-MCP-EXPOSE-HOUSEHOLD-CAPABILITIES" digest="sha256:4144d2db3a380895c326cfe48c4c564e3c0907f54b55b54a9662851e6f781419" -->

| Interface | Partner | Channel and protocol | Direction | Evidence |
| --- | --- | --- | --- | --- |
| Web app delivery | Browser | HTTP(S), static files with SPA fallback | Out | [`Program.cs`](../../src/backend/DomusMind.Api/Program.cs) |
| Household API | Browser (web app) | REST over HTTP(S), JSON, JWT bearer access token with refresh token; OpenAPI at `/swagger` | In / out | [`Controllers/`](../../src/backend/DomusMind.Api/Controllers/), [conventions](08-crosscutting-concepts.md) |
| MCP protocol | External MCP client, coding agent, or IDE integration | Remote Streamable HTTP at `/mcp`; protected-resource and authorization-server discovery; present Origin must be allowlisted; capability tools are enabled only with MCP OAuth and explicit capability flags | In / out | [MCP endpoint mapping](../../src/backend/DomusMind.Mcp/DependencyInjection/DomusMindMcpEndpointRouteBuilderExtensions.cs), [MCP tools](../../src/backend/DomusMind.Mcp/Tools), [OAuth controller](../../src/backend/DomusMind.Api/Controllers/McpOAuthController.cs), [ADR-0011](../adr/0011-expose-mcp-through-an-in-process-sdk-endpoint.md), [ADR-0012](../adr/0012-protect-mcp-with-in-process-openiddict.md) |
| First-run setup | Operator via browser | Setup endpoints used by the setup wizard; optional bootstrap admin from environment for headless installs | In | [`deploy/.env.example`](../../deploy/.env.example) |
| Configuration | Operator | Environment variables: database connection, JWT signing settings, Microsoft app registration, bootstrap admin | In | [`deploy/docker-compose.yml`](../../deploy/docker-compose.yml) |
| Outlook authorization | Microsoft identity platform | OAuth 2.0 authorization code flow; the API builds the authorize URL, the browser is redirected, the API redeems the code through MSAL and keeps the token cache server-side (encryption depends on configuration, see [section 11](11-risks-and-technical-debt.md)) | Out | [`Integrations/Calendar/Microsoft/`](../../src/backend/DomusMind.Infrastructure/Integrations/Calendar/Microsoft/) |
| Calendar ingestion | Microsoft Graph v1.0 | HTTPS REST: calendar list and `calendarView` delta queries with the delegated `Calendars.Read` scope; pull only, manual or scheduled | Out (read) | [ADR-0003](../adr/0003-use-delegated-graph-auth-for-outlook-calendar-ingestion.md) |
| Calendar subscription feed | External calendar client | HTTPS GET using a private subscription URL; read-only ICS response, no household sign-in | In (read) | [`CalendarSubscriptionsController.cs`](../../src/backend/DomusMind.Api/Controllers/CalendarSubscriptionsController.cs) |
<!-- pdac:cite id="ACT-EXTERNAL-CALENDAR-CLIENT" digest="sha256:b9169f1b4d986570cd4d5997733f53ddb2b71531189c787f57edcaf74c113a67" -->
| Image distribution | Container registry | OCI image pulled by the operator | Out of band | [`docker-edge.yml`](../../.github/workflows/docker-edge.yml) |
| Public site | Browser | Static HTML on Azure Static Web Apps; no call to the application | Out | [`src/web/public/`](../../src/web/public/) |
| Email, push, messaging | none | Not implemented | — | No sender in `src/backend` |

## Input and Output Channel Mapping

| Business exchange | Technical channel |
| --- | --- |
| Members and managers record and read household state | Household API, called by the web app in the browser |
| Household and member administration | Household API (manager-authorized endpoints) |
| Member grants Outlook access | Outlook authorization: browser redirect to the Microsoft identity platform, code redeemed by the API |
| Outlook entries reach the member's Agenda | Calendar ingestion from Microsoft Graph, triggered by the member through the API or by the refresh worker; served back through the Household API |
| First household and administrator are created | First-run setup (wizard or bootstrap admin) |
| Visitor reads product information | Public site on Azure Static Web Apps |

Boundary risks (token custody for Outlook connections, the Microsoft app-registration
dependency, transport security in front of the container) are assessed in
[section 11](11-risks-and-technical-debt.md).
