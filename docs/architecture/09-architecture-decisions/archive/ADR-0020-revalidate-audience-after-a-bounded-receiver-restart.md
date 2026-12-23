---
id: ADR-0020
title: Recover the existing family audience after receiver outages
status: Proposed
date: "2026-12-22"
deciders: []
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0020: Recover the existing family audience after receiver outages

Archived on 23 December 2026 when the ADRs were renumbered. Not carried over: a proposal that was never accepted. Numbers in this file use the old numbering.

## Context

The owner explicitly requires recovery after a household power outage without new group setup or human verification. The previous two-minute recovery window turns technical downtime into permanent authority invalidation. Boot supervision alone cannot fix that application state.

## Decision

Retain the opt-in `Telegram:RecoverVerifiedAudienceAfterRestart` and single database-backed polling lease. A previously verified audience enters dormant `RecoveryPending` on technical interruption, without incrementing its generation or altering consent and schedules. There is no outage-duration expiry. A receiver replacement can resume an interrupted check. Transient transport failures wait for a later successful poll rather than becoming a human pause.

Drain retained membership updates before fresh audience evaluation. Require the exact private destination/bot, bot administration, all previously attested numeric identities and current household access, matching expected member count and fresh continuous polling. Fence completion with current stream ownership and pairing revision/generation. Unknown/changed recipients, revoked authority and competing consumers remain blocked. Preserve existing explicit pause reasons across restarts.

Telegram retains updates for at most 24 hours and may randomize update identifiers after a week without updates. Long recovery therefore establishes the currently authorized audience, not historical continuity. Preserve the cursor normally; reacquire from zero after a week-old stream. The new receive-time floor and durable execution identities discard stale commands and suppress duplicate effects. New-epoch retention closes old interrupted work instead of replaying it.

For the old implementation's exact `receiver_restarted` pause, fresh checks can rebind only immediately preceding active, unexpired authority to the current monotonic generation. Existing scopes and grant revisions are preserved. Only jobs technically paused as `audience_unverified`, with retained activation and matching valid grant, can resume; manager pauses and occurrence fences remain intact. No operator SQL or fabricated human attestation is involved.

## Alternatives

- Retain the two-minute window: fails the owner's outage-recovery requirement.
- Trust persisted roster without live checks: rejected; current recipients must be checked.
- Reset all permissions or rewind generation: rejected; stale work must remain invalid.
- Introduce another receiver/service: unnecessary and risks competing consumers.

## Consequences

Existing family conversation and future schedules can resume without manual setup. Recovery adds live checks and waits without disclosure when infrastructure is unavailable. The external check/send race remains; normal per-operation authorization is still required. Restoring an older database is a separate recovery boundary. No schema or service is added. Disable the option before reverting to conservative receiver behavior.

## References

- [Proposed product change](../../../product/changes/superseded/chg-telegram-receiver-continuity/change.md)
- [Accepted receiver ownership](ADR-0014-own-telegram-polling-and-publications-in-domusmind.md)
- [Telegram update delivery and retention](https://core.telegram.org/bots/api#getting-updates)
- [Telegram update identifiers](https://core.telegram.org/bots/api#update)
