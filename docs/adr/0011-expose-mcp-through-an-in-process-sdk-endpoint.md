---
name: expose-mcp-through-an-in-process-sdk-endpoint
description: Expose remote AI integrations through the official MCP SDK inside the existing API host.
status: Accepted
date: 2026-10-20
deciders:
  - Product owner
tags:
  - integration
  - mcp
---

# ADR-0011: Expose MCP through an in-process SDK endpoint

## Context

DomusMind's business-facing HTTP API is REST, with controllers as its transport adapters under [ADR-0005](0005-expose-a-rest-api-through-aspnet-core-controllers.md). Remote AI clients need an interoperable MCP interface, which is a distinct protocol and is not a REST API. The accepted MCP architecture assessment selected hosting inside the existing `DomusMind.Api` process; its deployment decision avoids introducing another service. Authentication and household authorization remain a separate prerequisite before any household capability is exposed.

## Decision

We will host MCP Streamable HTTP through the official .NET MCP SDK at `/mcp` inside the existing `DomusMind.Api` process. Business REST routes remain ASP.NET Core controllers under ADR-0005. The MCP adapter remains a thin protocol boundary and does not access persistence or define domain behavior. Household tools are configuration-gated and may be registered only when the separate OAuth, capability and application-authorization gates pass. Configure the SDK with its current initialization-handshake compatibility path for clients that need session state; the endpoint remains part of the API process and shares its deployment lifecycle.

## Consequences

- **Positive:** MCP clients use a standards-based endpoint without adding a deployable component or changing the established REST/controller convention.
- **Negative:** MCP shares the API process, release and operational lifecycle; protocol middleware and route behavior must be tested alongside the SPA fallback.
- **Neutral:** The `/mcp` endpoint is not useful for household work unless OAuth/OIDC resource protection, capability flags and household authorization are enabled. Current protocol clients can use the SDK's stateless path; its initialization-handshake compatibility path uses session state and needs session affinity when horizontally scaled. Host and forwarded-host validation remain distinct from Origin validation.

## Alternatives considered

- **Expose MCP as REST controller actions or hand-written Minimal APIs:** rejected because these would imitate rather than implement the MCP protocol; the SDK owns protocol endpoint behavior.
- **Run a separate MCP deployment:** rejected because the accepted host assessment selected in-process hosting and no deployment constraint justifies an additional service.

## References

- Related: [ADR-0005](0005-expose-a-rest-api-through-aspnet-core-controllers.md), [architecture assessment #226 and merged PR #267](https://github.com/juangcarmona/domusmind/pull/267), [MCP adapter plan #227](../delivery/plans/issue-227-dotnet-mcp-adapter-foundation.md).
- Implementation: [`DomusMind.Mcp`](../../src/backend/DomusMind.Mcp), [API endpoint composition](../../src/backend/DomusMind.Api/Mcp/ApiEndpointRouteBuilderExtensions.cs).
- Specification: [MCP Streamable HTTP transport](https://modelcontextprotocol.io/specification/2026-07-28/basic/transports#streamable-http), [official .NET SDK](https://github.com/modelcontextprotocol/csharp-sdk).
