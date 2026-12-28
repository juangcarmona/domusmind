---
id: ADR-0022
title: Interpret family requests in Herd and execute them in DomusMind
status: Proposed
date: "2026-12-22"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0022: Interpret family requests in Herd and execute them in DomusMind

Archived on 23 December 2026 when the ADRs were renumbered. Not carried over: a proposal that was never accepted. Numbers in this file use the old numbering.

## Context

The verified family bot delivers Agenda and answers scoped reads. DomusMind already resolves Telegram identity and audience, controls group disclosure and runs household commands. Herd already validates typed agent plans and coordinates specialists. The existing MCP confirmed write supports adding an item to an existing list under a delegated OAuth identity. It has no named-list creation, Plan creation or Telegram identity binding.

## Decision

Keep the current receiver under [ADR-0014](ADR-0014-own-telegram-polling-and-publications-in-domusmind.md). Propose a typed planner boundary where Herd interprets an admitted request and DomusMind validates the proposal, resolves the actor, applies the confirmation policy and dispatches a normal command. Bind the trusted turn ID at the service boundary. The model emits only a supported intent and its arguments, or a bounded clarification. It chooses no identity, grant or tool endpoint.

Use `shopping.create` with `name` and `agenda.create` with `title`, ISO civil `date` and explicit 24-hour `time` as the first logical intent types. The Agenda target is the current actor. Route direct shared reads to DomusMind, document evidence through the existing Yaker and Herd boundaries, and specialist tools through Herd under separate authority. A proposal and its confirmed command have independent admission checks. Persist the command and consumption receipt atomically. Use the existing outbox to disclose the result under the current verified audience.

## Alternatives considered

- Give the model delegated write credentials. This would let the planner select the actor and action path independently of channel authority.
- Extend the Telegram parser for each natural request. This cannot reliably handle misspellings, ambiguity or follow-up turns.
- Move Telegram reception before adding typed actions. This would couple the user-facing slice to a separate cursor and authority migration.

## Consequences

- The candidate consumes the shared planner envelope on the existing dedicated family mTLS runtime. Local tests use a synthetic HTTPS provider. Joint qualification with the authorized Herd build and local model remains open.
- Only a confirmed prompt can admit a short clock reply from the same bound actor. DomusMind continues the original message with the chosen time and retains a separate command confirmation and receipt.
- The result and delivery outcome remain distinct after an uncertain send. Consent changes can suppress a reply and do not undo a committed domain change.
- A future receiver transfer needs an independently reviewed migration preserving the active cursor, binding and publication history with a single polling owner.

## References

- [Family action Product Change](../../../product/changes/superseded/chg-telegram-family-actions/change.md)
- [Contextual review Product Change](../../../product/changes/superseded/chg-contextual-review-and-conversations/change.md)
- [Document evidence boundary](ADR-0021-compose-answers-from-authorized-document-evidence.md)
