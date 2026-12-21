---
id: ADR-0020
title: Revalidate audience after a bounded receiver restart
status: Proposed
date: "2026-12-21"
deciders: []
---

# ADR-0020: Revalidate audience after a bounded receiver restart

## Context

The current receiver changes epoch and pauses group bindings at process replacement. The owner asks to preserve an enabled Agenda occurrence while making the platform usable. A process ID cannot safely be reused across replacement because leases exclude competing pollers. Consent and technical audience evidence have different lifetimes.

## Decision

Propose an operator opt-in `Telegram:RecoverVerifiedAudienceAfterRestart`, disabled by default. Only an old healthy continuous stream with its confirmed cursor and a poll at most120 seconds old can enter recovery. Acquiring a fresh epoch preserves that cursor and resets the message time floor. Previously verified bindings for the old epoch enter `RecoveryPending`; generation, human attestation, grants, schedules and occurrence fences do not change.

The new receiver drains a poll batch with fewer than 100 updates before complete live roster evaluation. Membership invalidations are processed first. Recovery requires live closed destination, correct bot administrator, all attested bindings and current household access, exact expected member count, and continuous new-epoch evidence. A stream-row lock and pairing revision/generation compare-and-set fence the result. Only technical evidence renews. All other outcomes pause or remain denied. Recovery expires120 seconds after acquisition. Scheduler defers within this bounded state without consuming an occurrence; other scheduling rules apply after recovery.

Existing execution retention closes old-epoch work and erases protected transient bodies. It never resumes uncertain delivery. Normal per-read/per-send authorization remains required.

## Alternatives considered

- Persist a process identity: rejected because two processes could share ownership and poll concurrently.
- Copy epoch or grant state operationally: rejected because it supplies no new audience evidence.
- Always require human pairing again: safe default retained when recovery is disabled or evidence is insufficient, but unnecessarily interrupts bounded unchanged restarts.
- Unbounded automatic recovery: rejected because stale cursor and membership evidence cannot establish continuity.

## Consequences

- Positive: routine bounded replacement can preserve existing consent and future occurrences without new setup.
- Negative: adds a transient integration state, additional live API calls and an explicitly bounded recovery window.
- Neutral: production activation requires connected qualification; development tests do not establish phone receipt. No new schema or service is required. Rollback disables the option and retains the conservative restart behavior.

## References

- [Proposed product change](../../product/changes/active/chg-telegram-receiver-continuity/change.md)
- [Accepted receiver ownership decision](ADR-0014-own-telegram-polling-and-publications-in-domusmind.md)
