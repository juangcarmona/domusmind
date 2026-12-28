# Plan: named Herd agent with selected-child agenda access

## Outcome

An authenticated household adult grants a named Herd integration read-only access to selected children’s agenda. DomusMind enforces this capability independently for every request and supports inspection, expiry, rotation, and revocation without creating a family member or sharing a human login.

## Accepted product direction

- Identity is delegated through the authorizing adult’s OAuth session.
- The adult names the integration and selects one or more child members.
- Initial capability is only agenda reads for selected children. Writes and broad household reads are excluded.
- Each grant is separately revocable; revocation blocks the next request. The grant expires within the configured maximum refresh-token lifetime (30 days by default).

## Implementation boundaries

- `DomusMind.Api` consent and authorization listing/revocation.
- `DomusMind.Infrastructure` OpenIddict client/scope registration and authorization records.
- `DomusMind.Mcp` scope gate and selected-member agenda projection.
- Calendar `GetMemberAgenda` handler must prove the member belongs to the requested family, including for non-MCP callers.
- No Herd agent orchestration, secrets, deployment configuration, database service change, or operational activation.

## Acceptance evidence

- Only a current household adult can grant or refresh the access.
- A Herd token is bound to the exact MCP audience and `mcp.agenda.read`; `mcp.read`, `mcp.write`, unselected members, wrong-family members, expired grants, and revoked credentials fail closed.
- The response contains only selected child names and their native/imported calendar event title, date/time, all-day state, and status.
- Broader read tools and every write tool reject the Herd grant.
- The adult can inspect each named grant’s household, selected members, scope, creation and expiration, and revoke it.
- No credentials, raw household messages, or event payloads are added to audit logs.
- A Herd connector interoperability run remains an explicit dependency; source tests do not establish adoption by a live Herd worker.

## Coordinated activation and official time zone

The owner approved the narrow read-only pilot and Europe/Madrid on 2026-12-13.
The approved product contract establishes manager-controlled household settings
as the zone authority. This does not certify that the actual household field is
configured. The single [coordinated activation ledger](issue-387-coordinated-activation.md)
owns both repositories' remaining implementation, review, deployment, transport,
consent, real read and revocation evidence. Issue #387 remains open.

## Validation

- `dotnet build DomusMind.slnx --configuration Release --no-restore -m:1 /nodeReuse:false /p:UseSharedCompilation=false` — passed.
- `dotnet test DomusMind.slnx -m:1 /nodeReuse:false /p:UseSharedCompilation=false` — passed: 901 passed, 7 PostgreSQL integration tests skipped by their existing configuration.
- Product Change validation — 0 errors, 4 low-confidence provenance warnings.
- ProductShape validation — 0 errors, 59 existing draft-provenance warnings.
- Architecture citations — 81 current; OpenSpec citations — 816 current, no stale or unresolved citations.
- `git diff --check` — passed.
- Hosted CI, a live Herd connector interoperability run, merge, deployment, and worker adoption have not been performed.
