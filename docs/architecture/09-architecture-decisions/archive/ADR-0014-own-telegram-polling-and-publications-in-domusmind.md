---
id: ADR-0014
title: Own Telegram polling and publications in DomusMind
status: Superseded by ADR-0025
date: "2026-12-14"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0014: Own Telegram polling and publications in DomusMind

Archived on 23 December 2026 when the ADRs were renumbered. Not carried over: superseded by [ADR-0015](../ADR-0015-keep-one-telegram-receiver-and-store-conversations.md) (formerly ADR-0025). Numbers in this file use the old numbering.

> **Superseded on 23 December 2026** by [ADR-0025](../ADR-0015-keep-one-telegram-receiver-and-store-conversations.md), which keeps the single receiver and lets DomusMind store conversations.

## Context

The owner juangcarmona accepted this decision through the architecture supervision delegated in [#391, comment 7682902531](https://github.com/juangcarmona/domusmind/issues/391#issuecomment-7682902531), as recorded in [PR #404 review 6323647037](https://github.com/juangcarmona/domusmind/pull/404#pullrequestreview-6323647037). PR #403 accepted the Telegram product contract; neither PR implements Telegram runtime. This ADR supersedes no existing decision.

The source is a domain-centric modular monolith with hosted calendar workers, EF Core, an internal mediator, scoped MCP tools and configurable assistant adapters. There is no Telegram runtime. Web Chat answering includes earlier ordinary messages and cannot serve as Telegram's history-free entry point.

Owner-supplied operational evidence says Herd currently pairs this bot as an ordinary non-admin member, polls only during interactive pairing and sends producer notifications. Telegram guarantees other-user membership queries only for administrator bots, exposes no complete roster enumeration and does not reliably deliver arbitrary plain mentions in privacy mode. Available `setMySettings` support alone does not establish message-reception capability. These live observations were not independently repeated in this documentation slice.

A read-only operator check of node-home on 2026-12-14 confirmed one saved provider route with one `OpenAICompatible`/`Hosted` target, configured model `GLM 5.2 (Powerful)`, and an endpoint whose path is `chat/completions`. Authentication, connectivity and inference were not tested, and the real model version was not verified. Do not publish the endpoint, credentials or household identifiers; qualify the retained route before relying on it.

## Decision

Use one long-polling owner inside the existing DomusMind API process, with a durable database cursor/lease, and an API-hosted bounded publication/outbox loop. Application slices own consent, complete-audience policy, minimized reads, occurrence identity and delivery outcomes. Infrastructure owns Bot API transport, runtime credential resolution and EF mappings. No framework-dependent integration records enter the domain; no replacement mediator, generic repository or generic scheduler is added.

Use the existing bot, with an explicit operator handover from Herd's interactive polling and minimum-rights administrator status established after its existing pairing. This status supplies the chosen membership-query/reception capability; broad ordinary-message reception is never permission to persist or infer from ordinary text. No webhook or second bot is introduced. Existing Herd producer sends, unrelated missions and restricted MCP grants remain unchanged; DomusMind sends only its own authorized results through a narrow Bot API adapter. The target needs no Herd source/protocol change, so it has no cross-repository implementation dependency.

Use a Telegram-only context boundary with empty history and no staging, below which the existing provider router/adapters may be reused. Group disclosure intersects current sender access, an explicit local integration grant and every recipient's source permissions. Daily Agenda is deterministic; a separately selected inference producer uses the existing disclosed household route, not a new Herd agent API. Missing reachable provider configuration yields unavailable feedback, not an invented model connection.

The [building blocks](../../05-building-block-view/telegram-components.md), [flows](../../06-runtime-view/telegram-flows.md), [deployment cutover](../../07-deployment-view/README.md#proposed-telegram-placement-and-cutover) and [safety/delivery concepts](../../08-crosscutting-concepts/telegram-safety-and-delivery.md) carry the concrete contracts and failure policy.

## Alternatives considered

- **Webhook ingress:** needs a public authenticated receiver and endpoint operations without a requirement for it. Long polling fits the existing single app and outbound-only topology; a webhook could be reconsidered with a new decision if scaling requires it.
- **Herd owns continuous ingress, household jobs and answers:** would require a verified cross-repository protocol, dependent issue and source changes that this repository cannot establish. Current selected-child MCP grants do not authorize group-wide reads or scheduling. Preserve Herd's current role instead.
- **Competing Herd and DomusMind pollers, or a second bot:** rejected because updates need one checkpoint owner and a second bot expands audience/credential/pairing complexity without solving authorization.
- **Ordinary-member bot plus privacy-disabled reception only:** available settings may solve mention delivery but do not guarantee other-user membership checks. Select minimal administration and explicitly reconcile Herd's pairing restriction rather than depending on observed success for one creator.
- **Reuse web Chat answering/history or give the bot a human login:** violates the accepted transient-history and identity/disclosure boundaries. Reuse lower-level provider and authorized read mechanisms only.
- **Direct new model transport or undocumented Herd agent endpoint:** unnecessary for deterministic Agenda and not a substitute for an actual supported protocol, configuration, grants and provider disclosures.

## Consequences

- **Positive:** one monolith deployment and database own Telegram policy and recovery; no new public ingress or Herd code dependency; source privacy and revocation stay close to authoritative reads.
- **Negative:** DomusMind owns a small Bot API adapter and hosted loops. Operator cutover/minimal administration must be qualified. Shared Herd sends can consume bot rate budget. Telegram still cannot make audience verification and delivery atomic.
- **Neutral:** transient-body encryption uses memory-only per-execution keys, so a process restart may lose an unsent result and closes it without regeneration. Unknown sends remain uncertain. This trades guaranteed eventual delivery for bounded retention and duplicate avoidance.
- **Neutral:** the saved provider route is not yet qualified for authentication, connectivity or inference; List privacy enforcement is also outstanding. These remain runtime/source prerequisites, not authorization to disclose or evidence of delivery. All jobs start disabled; tests and live acceptance in later children precede enablement.

## References

- [Accepted Telegram specification](https://github.com/juangcarmona/domusmind/blob/313e1b39/openspec/specs/telegram/spec.md), [proposed test seams](../../06-runtime-view/telegram-verification.md).
- Existing [internal mediator](../ADR-0001-use-an-internal-application-mediator.md), [monolith](../ADR-0004-build-a-domain-centric-modular-monolith.md), [EF Core](../ADR-0007-use-ef-core-directly-without-generic-repositories.md), [events](../ADR-0008-collaborate-across-modules-through-persisted-domain-events.md) and [MCP](../ADR-0011-expose-mcp-through-an-in-process-sdk-endpoint.md) decisions remain unchanged.
- Telegram [getUpdates](https://core.telegram.org/bots/api#getupdates), [getChatMember](https://core.telegram.org/bots/api#getchatmember), [message reception FAQ](https://core.telegram.org/bots/faq#what-messages-will-my-bot-get), [setMySettings](https://core.telegram.org/bots/api#setmysettings), [sendMessage](https://core.telegram.org/bots/api#sendmessage) and [rate limits FAQ](https://core.telegram.org/bots/faq#my-bot-is-hitting-limits-how-do-i-avoid-this).

<!-- pdac:cite id="FR-TELEGRAM-PAIRING" digest="sha256:05f59ee070641d886da38399e14adb41e5b108ab5788f9725e63207b8e552a56" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:a294f22e55a20d7123ebccca3279342b8b4cf8c35bc3307a1389038b1a1b7304" -->
<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:d89273880eade987c12a5f2c08bde042de09c5c1b6a08ab9bf89f199a79af353" -->
