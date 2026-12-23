# Proposal

<!-- pdac-scope: cited -->

## Why

The accepted Telegram product contract needs concrete transport and authorization ownership before the next implementation child can proceed. Existing web Chat history and the selected-child Herd grant do not authorize a group-visible answer.

## What Changes

- Document the proposed Telegram target in canonical ArcShape context, building-block, runtime, deployment and crosscutting sections, separately from current code.
- Assign one continuous polling owner, explicit pairing and grants, durable occurrence and delivery records, and restart/failure closure inside the existing monolith.
- Preserve Herd notification sends and MCP restrictions without requiring Herd source changes or a new agent protocol.
- Record the transport/ownership decision in ADR-0014 under section 09; retain all other ADR statuses and legacy ADR locations.
- Define implementation slices and verification seams, including a history-free provider boundary, complete audience checks, retention, DST and uncertain multipart delivery.

## Capabilities

### New Capabilities

None. This is architecture documentation, not a new behavior contract.

### Modified Capabilities

None. `openspec/specs/telegram/spec.md` already defines the accepted behavior, including all scenarios. The change opts out of delta specifications with `skip_specs: true`; it does not weaken or duplicate those requirements.

## Impact

Documentation and planning only. No runtime, credentials, bot settings, grants, schedules, deployment or household records change. The target uses existing `Application`, `Infrastructure`, `Contracts`, `Api`, PostgreSQL and the internal mediator. Later children implement and qualify it; this PR does not attest live Telegram, Herd or provider interoperability.

<!-- pdac:cite id="FR-TELEGRAM-PAIRING" digest="sha256:05f59ee070641d886da38399e14adb41e5b108ab5788f9725e63207b8e552a56" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:a294f22e55a20d7123ebccca3279342b8b4cf8c35bc3307a1389038b1a1b7304" -->
<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:d89273880eade987c12a5f2c08bde042de09c5c1b6a08ab9bf89f199a79af353" -->
<!-- pdac-drift ids="FR-TELEGRAM-REPLY, FR-TELEGRAM-PUBLICATION" summary="This delivered change follows the earlier Telegram contract; CHG-PLATFORM-CONSOLIDATION and CHG-PLATFORM-AGENTS-AND-OPERATIONS changed it, and the drift markers in openspec/specs/telegram/spec.md list the differences" -->
