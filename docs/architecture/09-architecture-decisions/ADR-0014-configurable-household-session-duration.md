---
id: ADR-0014
title: Configurable household session duration
status: Accepted
date: "2026-12-17"
deciders: []
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0014: Configurable household session duration

Renumbered on 23 December 2026; formerly ADR-0016 (`docs/architecture/09-architecture-decisions/ADR-0016-configurable-household-session-duration.md`). Content unchanged.

## Context

The owner rejected both thirty-minute OTP prompts and the proposed twelve-hour session limit during household commissioning and authorized passkey access and session adjustment. [ADR-0013](ADR-0013-production-oidc-and-explicit-access-binding.md) hard-coded a thirty-minute maximum authentication age and session limit. These are deployment policy, separate from household access binding.

## Decision

Supersede only ADR-0013's thirty-minute upper bound: accept `Bff:SessionLifetimeSeconds` between 30 seconds and 30 days, retaining the thirty-minute default. Use that same value for the fixed server-held session and OIDC maximum authentication age. The household operator selects a thirty-day session while configuring verified passkeys at the identity provider. No sliding renewal, provider token storage, household grant, or authentication-assurance bypass is introduced. The operator may enable `Bff:RememberBrowser` and a private `Bff:SessionDirectory` to keep the opaque browser cookie and its encrypted, server-held ticket across restarts. Pending invitation sessions remain five minutes.

## Consequences

A signed-in, unattended browser remains usable longer; logout, access disable and session generation checks retain their current effect. The default in-memory store still invalidates sessions on restart; protected file storage retains fixed-expiry tickets encrypted with the existing Data Protection keys. Passkey enrollment requires the genuine user's device confirmation. Provider flow qualification and family-device acceptance remain separate from application unit tests.
