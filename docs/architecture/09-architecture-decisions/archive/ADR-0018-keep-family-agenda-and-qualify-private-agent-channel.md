---
id: ADR-0018
title: Keep family Agenda delivery and qualify a private Shepherd channel
status: Proposed
date: "2026-12-21"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0018: Keep family Agenda delivery and qualify a private Shepherd channel

Archived on 23 December 2026 when the ADRs were renumbered. Not carried over: a proposal that was never accepted. Numbers in this file use the old numbering.

## Status and scope

This proposed decision records a separate private Shepherd experiment. Its second bot and selected-child grant belong to that experiment. The [Platform Family candidate](https://github.com/juangcarmona/domusmind/pull/427) follows accepted [ADR-0014](ADR-0014-own-telegram-polling-and-publications-in-domusmind.md) for reception. A verified family group consents once to the shared Agenda, lists and basic inventory, including future eligible entries. Publication remains an independent schedule for Agenda. Explicit questions use the family bot, with an [optional Herd specialist](https://github.com/juangcarmona/domusmind/blob/313e1b39/docs/integrations/herd-family-specialist-candidate.md) under separate consent.

The shared group candidate and specialist were exercised with synthetic household and Telegram inputs. [The later ingress transfer proposal](../../07-deployment-view/README.md#possible-future-transfer-of-telegram-ingress) remains open for review. Private reading and revocation under #387 retain their own acceptance.

**Note, 23 December 2026.** `CHG-PLATFORM-CONSOLIDATION` defines one DomusMind bot for every conversation and retires Inbox. It no longer supports the second bot or the Inbox approval proposed here. [#445](https://github.com/juangcarmona/domusmind/issues/445) must replace or withdraw this proposal.

## Context

ADR-0014 assigns reception and publication of the existing family bot to DomusMind. The original request for this proposal put scheduled family Agenda first and a private agent conversation second. Herd's local commit 1d1b831 explores a common Telegram entry point, authorized adapters and managed triggers. That proposal includes group flows which need permissions and product behavior beyond the current family contract.

## Decision

Propose retaining the existing DomusMind poller, calculation of Daily Agenda, group attestation, publication job and outbox for the first family pilot. Verify closed audience, duplicate handling, stop and recovery in a test group before enabling household delivery. Telegram membership operations and sends are separate. If the required audience evidence is unavailable, keep family data delivery paused.

In the proposed private pilot, enroll a separate private bot with Herd as its only receiver. Admit an explicit original request from an invited person. Link the numeric Telegram identity and private chat to DomusMind access through short-lived one-use proof in an authenticated session. Use private TLS and a distinct service identity and audience. DomusMind independently resolves the binding, intersects active membership, integration scope and delegated person/operation grant, and returns a minimized read-only agenda projection. An invocation may use Shepherd under Herd's exact execution grants and an approved local profile. Neither credentials nor broader callable tools enter the model. Recheck the binding and disclosure before each send, and erase transient content. Keep scope by environment, bot, actor, destination and operation.

Start with the selected-child authorization in #387 for one invited adult and one day in the authoritative household time zone. Qualify that grant independently of Telegram. Web consent and current bot/chat delivery authorization both apply. Qualify revocation and prevent reuse of previously authorized content across requests. A naked member ID, operator identity or selected-child token cannot stand for Telegram audience authority. Record a scoped delivery outcome with request correlation and an explicit uncertain state. Phone receipt and owner acceptance are separate checks. Any household action goes through existing authenticated capture and approval. The birthday-to-Inbox draft from Herd's branch needs a later DomusMind Product Change with explicit data, participant/date validation, idempotency and consent.

## Alternatives considered

- Move the family receiver to Herd now. This adds cross-product transport, audience revalidation and cursor migration to the first pilot.
- Route the private conversation through the family group bot. This further couples release, permissions and incident recovery between the two experiments.
- Give Telegram users the Herd operator console or use a durable Pack thread. Those existing capabilities have a separate authority and retention model.
- A separate messaging service could help after multiple approved channels have stable shared contracts and measured maintenance cost.

## Consequences

- Daily household Agenda has no Herd, Yaker or model dependency. Private Shepherd assistance can fail independently with an explicit unavailable outcome.
- If the proposed private pilot is approved, it adds a separate bot identity with its own single receiver. Rollback pauses and revokes the private bot without losing the family group's cursor.
- A future handover of the family bot needs joint acceptance, one cutover of checkpoint ownership, invalidated pending permissions, deduplication and a tested rollback. The current accepted ADR remains in effect.

## References

- [Existing family bot decision](ADR-0014-own-telegram-polling-and-publications-in-domusmind.md)
- [Private Shepherd Product Change](../../../product/changes/superseded/chg-telegram-private-shepherd/change.md)
- [Herd candidate contract](../../../integrations/herd-private-agenda-candidate.md)
- [Telegram Bot API](https://core.telegram.org/bots/api)

<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:a294f22e55a20d7123ebccca3279342b8b4cf8c35bc3307a1389038b1a1b7304" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba" -->
<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:d89273880eade987c12a5f2c08bde042de09c5c1b6a08ab9bf89f199a79af353" -->
