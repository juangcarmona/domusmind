---
title: Proposed Telegram building blocks
description: Ownership, application slices and control records for the closed-family Telegram channel.
---

# Proposed Telegram building blocks

> This page describes the delivered or earlier accepted design. The product definition has since changed: see [accepted behaviour that is not built](../11-risks-and-technical-debt/README.md#accepted-behaviour-that-is-not-built).

The pairing of the group, the receiver, the answers, the changes with a confirmation, the daily summary and the reminders are built. [ADR-0015](../09-architecture-decisions/ADR-0015-keep-one-telegram-receiver-and-store-conversations.md) records the ownership decision. The behaviour is in the product model.

## Implemented foundation

`TelegramIntegrationsController` exposes authenticated draft pairing, own challenge/confirmation/revocation, manager roster attestation and redacted status. Focused handlers, direct EF records and four additive control tables implement that boundary. The original-message observer is an internal command, with no public sender-assertion endpoint. Nonce hashes expire in ten minutes; confirmation removes them. A minutely sweep removes expired challenges and revoked identity/audit configuration at the 90-day boundary. No household aggregate or human identity is created by pairing.

The #396 `TelegramStreamStore` now supplies persisted lease/epoch/last-poll continuity. `TelegramIngressWorker` owns the sole long poll and drains observed membership invalidations before admission. A new receiver epoch closes interrupted executions and leaves the authority of the group dormant until `TelegramReceiverRecovery` verifies that the same people are in it. Ordinary text advances only the cursor; eligible original mentions require a current proved sender, audience and household read grant before their ciphertext and reply correlation can commit. Process-local AES-GCM keys deliberately cannot survive a database restore or process restart. `TelegramGroupAssistance` writes the only grant that exists: one decision of a manager for what the household shares, in the household time zone and under the current disclosure revision, without an expiry. Pairing creates neither a grant nor an enabled job. PostgreSQL tests exercise actual migration, conditional consumption, unique bindings, revocation races and cleanup; API tests exercise authentication, trusted-user construction and decimal-string contracts. Connected transport and human acceptance remain later work.

## Answer implementation

`TelegramReadAuthority` resolves the current manager, sender, complete audience, scope and disclosure revision. `TelegramAudienceContext` builds bounded typed projections; Lists use the owning [`SharedListReadVisibility`](../../../src/backend/DomusMind.Modules.Lists/SharedListReadVisibility.cs) contract before materializing headers/items. The explicit `SharedList.Visibility` migration follows the accepted shared-by-default rule and verified existing creation paths; Private and unknown values are excluded. This does not deliver a privacy-changing workflow or decide its unresolved actor/owner rules.

A message to the bot goes to the agents through the core model gateway; the model chooses the tools and `TelegramConversationTools` checks the authority of each one. `/today`, `/tomorrow` and `/lists` read the records without a model. [Section 06](../06-runtime-view/telegram-flows.md#produce-a-response-for-the-verified-conversation) has the sequence. The answer names the model that produced it.

`TelegramAnswerExecution` and `TelegramResultDelivery` persist production/send claims, immutable protected parts and redacted acknowledgements. They share the polling process identity and memory keys; another process never claims its encrypted work. Per-bot/group pacing, per-part fresh authority and zero interactive transport retries bound delivery. Interrupted/ambiguous work closes without replay; terminal completion destroys all bodies/keys. `TelegramPublicationScheduler` claims a durable local slot under the current polling epoch and a job row lock. `TelegramDailyAgendaProducer` uses the same typed Agenda projection without inference or a human binding. Publication retries reuse that immutable result, persist next-attempt times and share three known-rejection retries across all parts.

## Ownership

| Existing layer | Proposed addition and responsibility |
| --- | --- |
| `DomusMind.Api` | Thin `TelegramIntegrationsController` under `api/families/{familyId}/telegram`: authenticated binding, pairing, decision, daily summary and status commands/queries; current user comes from the existing auth boundary |
| `DomusMind.Contracts/Chats/Telegram` | Explicit management requests and redacted responses; numeric Telegram IDs are signed 64-bit values, carried as decimal strings at JavaScript boundaries; no EF/domain types or credentials in responses |
| `Application/Features/Chats/Telegram` | Slices listed below; integration policy and specific record shapes; current household/member authorization, group-safe reads, producer selection and state transitions |
| `Application/Abstractions/Integrations/Telegram` | Narrow `ITelegramBotApi` port for identity, updates, membership/count/destination and send results; typed failure categories, not a generic message bus or repository |
| `Infrastructure/Integrations/Telegram` | Bot API HTTPS adapter; credential acquisition, redacted HTTP handling, entity parsing and bounded transport; no authorization inferred from bot possession |
| `Infrastructure/BackgroundJobs/Telegram` | Hosted polling and publication/delivery loops with scoped dispatch, cancellation, `TimeProvider` and database leases; same hosting pattern as the existing calendar refresh worker, not a generic scheduling platform |
| `Infrastructure/Persistence` | EF configurations and additive migrations for application-owned integration/control records in the existing PostgreSQL database |
| Domain and other modules | No Telegram DTO, SDK, HTTP client, clock framework, generic repository or mediator replacement. Family and source modules retain aggregate ownership; Telegram performs no domain writes |

The worker coordinates separate commands through the existing dispatcher. A handler neither calls another handler nor mutates source aggregates. Source projections reuse existing authorized read operations/explicit mappings with the additional audience filter described in [section 08](../08-crosscutting-concepts/telegram-safety-and-delivery.md). Any future cross-module state reaction uses persisted domain events under ADR-0008; no such state write is needed for this read-only slice.

## Dependency-ordered implementation slices

The responsibilities below belong under `Features/Chats/Telegram`. All of them are built. The names are those of the design; the classes can differ.

| Slice | Inputs and committed outcome | Verification seam |
| --- | --- | --- |
| `BindTelegramIdentity` | Authenticated person's household access, one-use group challenge, observed numeric sender and explicit confirmation; bind/revoke only their own identity | Fake Bot API and PostgreSQL challenge replay/expiry/other-user tests |
| `PairTelegramGroup` | Manager, numeric bot/destination, all individual bindings, full-roster attestation and disclosures; draft/verify/pause/reconcile/revoke pairing | Current manager and complete-audience policy, including mismatching count and lost evidence |
| `TelegramGroupAssistance` | Manager's single decision for the verified group: the kinds of data that the household shares, understanding messages and preparing changes, under the current disclosure revision; save or withdraw | Withdrawal, another manager or a changed disclosure stops every read; private sources and other households are never read |
| `ReceiveTelegramUpdate` | Polling lease epoch plus typed original update; control event or eligible invocation is atomically accepted with checkpoint | Update uniqueness, UTF-16 mention offsets, zero ordinary bodies/reads/inference |
| `ProduceTelegramAnswer` | Durable invocation ID and authority versions; claimed single production with history-free provider request | Spy provider/context boundary; no web Chat handler |
| `SaveTelegramSharedAgenda` | Manager's local hour for the daily summary, IANA zone and quiet hours; needs the current decision; save, stop or resume | Missing decision denied; a change invalidates pending work and keeps the occurrence fence |
| `ClaimTelegramOccurrence` | Enabled job and explicit clock instant; insert unique local slot, advance stale fence and obtain one active job lease | Real PostgreSQL uniqueness and concurrent workers; DST/freshness tests |
| `ProduceTelegramPublication` | Claimed occurrence and current authority; deterministic `DailyAgenda` producer | Fake queries/provider; no source writes; result generated once |
| `DeliverTelegramResult` | Reusable result/part ID and current authority; persist attempt claim before Bot API call, then record acknowledgement or uncertainty | Fault-injected fake transport, retries and restart at every commit boundary |
| `InspectTelegramDelivery` / `ExpireTelegramProcessing` | Manager gets permitted redacted status; worker removes bodies/expired metadata and enforces replay fences | Frozen-clock database inspection at terminal completion and retention deadlines |

Pairing/grant/job management and outbound worker actions each recheck current manager/authorizer status as applicable. A background operation carries its integration/job ID, never `Guid.Empty` as a pretend human or a synthetic session/JWT. A local grant authorizes only the policy-aware projection, not arbitrary dispatch.

## PostgreSQL control records

These are application integration records, not household aggregates or an event-sourced conversation. Access is directly through `IDomusMindDbContext`; EF mappings and atomic claims live in Infrastructure. Unique constraints and optimistic versions enforce concurrent changes, not just in-memory checks.

| Proposed table | Key, data and invariant |
| --- | --- |
| `telegram_streams` | Numeric bot ID unique; next update offset, poll owner/epoch/lease expiry, last successful poll and acceptance-time floor. A database restore, lost stream or ownership conflict invalidates audience assurance |
| `telegram_pairings` | Pairing ID, household, numeric bot/chat, generation, state (`Draft`, `Verified`, `Paused`, `Revoked`), manager and attestation/evidence revision. Partial unique indexes allow only one non-revoked pairing per household and destination; revoked rows cannot reactivate |
| `telegram_identity_bindings` | Binding ID, household/person/auth-user IDs, bot/numeric human ID, version, proof time and revocation. Unique active numeric identity per bot; no bot Member; conflicting bindings fail, never silently move |
| `telegram_binding_challenges` | Hash of random challenge, household/user/pairing IDs, expiry and atomic consumed state; no raw nonce persisted; delete at expiry/completion |
| `telegram_read_grants` | Grant ID, authorizer, pairing generation, kinds of shared data, version, disclosure revision and revocation. One current grant per verified group. Pairing alone creates none |
| `telegram_publication_jobs` | The daily summary of the household: job ID, household/pairing/grant, local hour, IANA zone, quiet hours, config/enablement revisions, disabled/paused/revoked status, active execution lease and scan watermark. Material edit disables; revocation is terminal |
| `telegram_reminders`, `telegram_reminder_scans` | One row for each Plan reminder that came due (Plan, offset and start, state, reason, attempts), kept 400 days, without title or names; and until when the reminders of each household were looked at. Calendar decides when a reminder is due (`IPlanReminderReader`) |
| `telegram_executions` | Opaque execution ID, unique inbound `(bot, update)` or unique `(household, job, local-date, local-time)` occurrence, due/receipt/expiry, authority versions, production/delivery state, process owner, attempt count and redacted category, plus authenticated-encrypted transient payload columns governed below. No plaintext bodies. Config version is metadata, not part of occurrence uniqueness |
| Transient columns on `telegram_executions` | Eligible invocation and immutable result/ordered parts are colocated as ciphertext so claims, payload replacement and terminal erasure commit together. Separate purpose keys live only in process memory; expires at completion or absolute 24 hours. Never stores ordinary messages, conversation turns or provider context. Exclude payload-bearing execution data and dependent part data from logical exports; active replay fences stay in stream/job controls |
| `telegram_delivery_parts` | Execution/part index, total, attempt claim/state, acknowledgement message ID and next-attempt instant. Unique part identity; content only in transient payload; delete transport metadata with execution after 30 days |
| `telegram_security_audit` | Actor/action/time and binding/grant/job identifiers only; delete 90 days after associated revocation, with active configuration retained only while needed. Not the append-only domain `event_log` |

An invocation's receipt metadata includes the original numeric requester binding for attribution only within the permitted active/transient records; the 30-day delivery row retains opaque identity and destination binding, not names/text. Active pairing roster numeric IDs are necessary configuration, not conversation history. Generation, authority and claim updates are transactional with the relevant execution row. Never hold a database transaction open across Telegram or provider HTTP calls.

See [runtime flows](../06-runtime-view/telegram-flows.md) for checkpoints and [delivery concepts](../08-crosscutting-concepts/telegram-safety-and-delivery.md) for retention, stale-work fences and exact failure outcomes.

<!-- pdac:cite id="BC-CHATS" digest="sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625" -->
<!-- pdac:cite id="FR-TELEGRAM-PAIRING" digest="sha256:05f59ee070641d886da38399e14adb41e5b108ab5788f9725e63207b8e552a56" -->
<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:bc757f6fdf8ffe5ba15a383e654c3740511dd4485b5640fffbf61c9d244fb1e1" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba" -->

## Authenticated Settings implementation

The Telegram Settings feature composes existing current-user control APIs. `GetTelegramSetup` exposes protected candidate hints, fresh bot/admin/receiver readiness and the current state of the group; it grants no authority. Individual bindings remain self-confirmed; manager attestation, the decision for the group and the daily summary are separate deliberate operations. The settings destination survives login. Native browser/axe fixtures are explicitly synthetic and do not attest a live group or device receipt.
