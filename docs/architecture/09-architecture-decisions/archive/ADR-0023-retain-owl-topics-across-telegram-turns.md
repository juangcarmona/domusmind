---
id: ADR-0023
title: Retain Owl topics across Telegram turns
status: Proposed
date: "2026-12-22"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0023: Retain Owl topics across Telegram turns

Archived on 23 December 2026 when the ADRs were renumbered. Not carried over: a proposal that was never accepted. Numbers in this file use the old numbering.

## Context

A member can alternate between several active shopping lists in the same Telegram group. Agenda questions should neither reset their shopping destination nor name a target for a later write. The existing receiver and domain commands already own authorisation and confirmations.

## Decision

Extend the typed planner boundary in [ADR-0022](ADR-0022-interpret-family-requests-in-herd.md). Herd owns durable topic and purpose context. Owl delegates Agenda to Rooster and Shopping to Squirrel. Their fixed service roles have separate typed capabilities and actual child executions under a shared turn allowance. DomusMind derives the subject from the current verified household, pairing and member binding. It validates explicit names, remembered references and replies against current access before resolving a target. A pending confirmation still belongs to the original member and receiver epoch.

Record an idempotent completion receipt with the owning domain transaction. A lost acknowledgement can retry the same receipt through a new 45-second envelope. The proposal and receipt retain their original ten-minute deadline. When an unacknowledged Shopping selection expires, a fresh implicit action asks for a destination. An explicitly named list or a verified reply can still be resolved against current access. An unconfirmed proposal, a cancellation and a failed command cannot turn into a completion receipt. Read results use DomusMind's current authoritative projection. Context holds references and purpose and conveys no consent.

## Alternatives considered

Keeping the last shopping list for the entire chat would couple unrelated members and tasks. Storing all Telegram messages would widen collection beyond explicit requests and verified replies. A separate receiver would break the established cursor and audience boundary.

## Consequences

The optional versioned route runs behind the existing workload identity. Older planner clients, the daily publication and document paths keep their existing routes. Separate qualification verifies context recovery, live permission checks, replay and the boundary between command completion and Telegram delivery.

## References

- [Family action Product Change](../../../product/changes/superseded/chg-telegram-family-actions/change.md)
- [Telegram receiver ownership](ADR-0014-own-telegram-polling-and-publications-in-domusmind.md)
