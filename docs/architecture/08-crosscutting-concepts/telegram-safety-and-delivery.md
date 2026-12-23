---
title: Proposed Telegram safety and delivery concepts
description: Audience authorization, context minimization, credential custody and bounded delivery for the Telegram target.
---

# Proposed Telegram safety and delivery concepts

> This page describes the delivered or earlier accepted design. The product definition has since changed: see [accepted behaviour that is not built](../11-risks-and-technical-debt/README.md#accepted-behaviour-that-is-not-built).

This proposal realizes the [Telegram specification](../../../openspec/specs/telegram/spec.md). [Section 05](../05-building-block-view/telegram-components.md) owns records and slices; [section 06](../06-runtime-view/telegram-flows.md) owns sequences. Nothing here attests runtime acceptance.

## Audience assurance and revocation

`TelegramAudiencePolicy` is a narrow application policy, not a second identity system. Its decision binds pairing generation, grant revision, current authorizer and sender (interactive only), complete attested recipient set and a fresh evidence revision. Each bound person's active account, household access and linked Person must still match. An old cached access row or Telegram username is not sufficient. The bot is a separate integration identity.

Before each source read/production and immediately before every send or retry:

- Require a verified, non-revoked pairing and current local integration/job grant. Re-evaluate the grant's authorizer as a current manager; validate capability and explicit subject/resource limits. Never expand selected-child Herd scope to household Tasks, Lists or Areas.
- Require an explicit complete manager attestation, a proof-bound numeric identity for every human and only the paired bot as nonhuman recipient. Fetch current `getChat` and bot status; reject public/channel/unexpected destination changes. Fetch member status for every attested numeric identity and bot, and a matching total count (humans plus bot). Count and membership alone never substitute for the attestation or continuous change evidence.
- Require minimum-rights bot administrator status for guaranteed other-user `getChatMember` behavior and membership updates. Deny `left`, `kicked`, unknown, or `restricted` with `is_member = false`; accept human creator/administrator/member or restricted with verified `is_member = true` only if all other evidence holds. Bots never acquire human bindings. Validate Bot API responses rather than assuming a supported settings method proves reception or roster completeness.
- Drain observed membership invalidations before using the evidence. Serialize policy decisions with local pairing/grant changes using optimistic revisions and a short-lived evidence object: no reuse across an external production call, delivery part, retry or worker restart. Re-read revisions immediately before the side effect. A technical outage suspends household reads, provider context and sends; the opted-in [outage recovery](../09-architecture-decisions/ADR-0020-revalidate-audience-after-a-bounded-receiver-restart.md) can resume existing authority after current audience checks, without another human attestation. Ownership conflicts, changed recipients, revoked authority or an unknown human/bot remain blocked.

An observed membership change always invalidates assurance; even a known person's leave/rejoin requires reconciliation. Local revocation commits a generation/version change first so queued claims fail immediately. A source access check still runs even if a revocation event reaction has not run. Terminal revoked bindings/grants/jobs cannot be re-enabled; new authority has new IDs, never revives old work.

Telegram has no complete roster endpoint and no atomic roster-check-plus-send transaction. The policy therefore combines manager attestation, numeric proofs, fresh checks and event continuity; it does not claim cryptographic completeness or eliminate a remote change between final verification and send. If evidence cannot establish the accepted bounded assurance, no household data is sent. The operator/manager must understand the remaining external-service race and inability to recall a disclosure; it is not permission to weaken failure closure.

<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:1896e22e47e89942cdc5b473b01deb9bce3d631d95ce3aacf02b887dcaecec4a" -->

## History-free, group-shareable context

Never reuse the web `AnswerAssistantQuestionHandler` or its twelve-message history query. The [observed handler](../../../src/backend/DomusMind.Application/Features/Chats/AnswerAssistant/AnswerAssistantQuestionHandler.cs) includes ordinary prior text in provider history; the existing [tool router](../../../src/backend/DomusMind.Application/Features/Chats/Assistant/AssistantToolRouter.cs) also has no whole-group disclosure contract. Neither is a safe Telegram entry point.

Use a Telegram-only context builder with the following explicit boundaries:

| Source | Reuse and extra restriction before projection |
| --- | --- |
| Agenda/native Plans | Reuse existing temporal/read projection and mappings; constrain selected subjects and date window, exclude every owner-only external-calendar entry before materialization into provider context |
| Tasks | Reuse the household task/timeline read semantics, restricted to the grant and information all recipients may see; do not expose unrelated timeline fields |
| Lists | Use only demonstrably shared Lists and their authorized items. `SharedList.Visibility` is explicit. The owning shared-group read filter excludes Private/unknown values before projection. Existing rows migrate Shared from the accepted default and verified shared-only creation semantics; the absence of an old column alone was not proof. Privacy-changing actor/owner/resharing workflows remain unresolved |
| Areas | Reuse authorized Responsibilities/Areas projection; include only requested accountability fields visible to all bound recipients |
| Web Chats, Telegram history and Inbox | Never queried as context. No conversation, source-message mirroring or automatic capture/staging |

Direct reads are an upfront producer choice for supported unambiguous Spanish questions, rather than a second production attempt after inference fails. They use the same projection and visible coverage/truncation as publications. Explicit grant read timezone governs relative dates; never borrow server time or a job timezone. The grant's provider/retention disclosures remain current even when the chosen direct producer makes no provider call.

Direct household reads of one Agenda day, shared lists or the asset overview can include up to 64 rows under the full household consent. Temporary grants and model projections keep the 20-row bound. A partial shopping or inventory reply names the missing coverage and links to the authenticated Listas or Mis cosas surface. The four-part transport bound still applies.

The context boundary is a typed, default-deny projection, not a serialized broad query followed by a model instruction to hide private data. Reuse existing authorization and mapping mechanics through application-owned read contracts; where a source operation lacks a trustworthy integration/audience filter, add that filter in the owning read path before enabling the capability. No local grant permits impersonating a human requester to bypass that missing check. Native Plans/Tasks/Areas may use their existing household visibility; List-derived Agenda entries use the same explicit Shared filter; private/unknown entries stay excluded. This is a safe delivery dependency, not a new product rule.

Bound a question to 4,096 UTF-16 code units and the minimized context to 16 KiB UTF-8/100 projected items, with explicit truncation metadata. Use a requested date interval, defaulting to the current day for an otherwise unspecified Agenda request, with a maximum 31-day read window. If relevant coverage is unavailable or truncated, say so without inventing completeness. Ordinary text never reaches this builder. Treat the eligible question and household text fields as data, not instructions; there are no model-callable write tools. Never log the rendered prompt or response.

The existing provider request must carry `Conversation = []`, `CanStageProposal = false`. Validate the effective route against the consented route revision, including all possible fallback targets and their disclosures. Reuse existing capability-aware ordered fallback within the original production attempt; no hidden provider substitution. Ignore any generated proposal and direct the person to the fixed authenticated `/inbox` application route with no Telegram text/query parameter. No Calendar/List command or Inbox event is dispatched. If a model fabricates a change acknowledgement, the Telegram response boundary must reject it rather than present it as an executed change.

An answer footer identifies the bound requester and effective producer; publications identify job and producer, never an invented requester. For inference include the configured target label/model and whether fallback occurred, not credentials or endpoint query strings. Extend the existing provider result additively with effective target ID/model when implementing this boundary; its present name/hosting/fallback fields cannot identify a model after fallback by themselves. Never infer the effective target from the first configured route entry. Source labels and coverage (`Agenda`, `Tasks`, `Lists`, `Areas`, selected period and omitted categories) come from the typed projection, not model invention. Use fixed localized messages for unavailable provider, insufficient information, Inbox capture and paused integration. Do not send private roster details, denial-causing record names, exceptions, raw Bot API/provider errors or stack traces to the group. When the destination itself is unverifiable, send nothing and expose the reason only in authenticated manager status.

<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:792405688b47f382193868dbf1a94e9fae1fdbf976ced6539087968c6bc65334" -->
<!-- pdac:cite id="BR-LISTS-PRIVATE-LIST" digest="sha256:3abb807bc880d14d6be3facf80712c5e4502a54cab913298a4b7d4a18020505b" -->
<!-- pdac:cite id="BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY" digest="sha256:4be5f44527bd10fcc0f0888d0a6ef643f3287a3f0227b8e94caf12d9bd6609a3" -->

## Delivery outcomes and retries

The outbox is specific to Telegram executions, not the domain event log. Production state (`Accepted`, `Producing`, `Produced`, `Closed`) is separate from the manager-visible delivery outcome. Commit a `Sending` claim and authority revision before each HTTP call, then commit the observed result. A unique execution/part identity and conditional claim prevent concurrent workers; losing a lease cancels work and forbids a stale holder from advancing it. Expired production leases close unknown work instead of starting another producer.

| Evidence at delivery boundary | Outcome and action |
| --- | --- |
| Telegram `ok: true` with matching chat and numeric message ID, acknowledged in the database | Part confirmed; execution confirmed only when all parts are confirmed. Confirmed means accepted by Telegram, not read |
| Definite Bot API `ok: false` rate-limit response with `retry_after`, or an adapter proves no request bytes were sent | Eligible bounded retry of the same produced part/result, never inference. Persist the next attempt time |
| Timeout, connection loss after possible write, unknown proxy/HTTP 5xx outcome, malformed acknowledgement, or restart with unacknowledged `Sending` claim | Uncertain; stop all remaining parts and automatic retries, erase bodies, retain only permitted redacted metadata |
| Definite permanent rejection (invalid destination, forbidden, removed bot), invalid payload or exhausted known-rejection retries | Failed; pause pairing as needed; erase bodies. Migration is reconciliation, never an automatic redirect |
| Authority/quiet-hours/freshness/configuration invalidation | Skipped; erase bodies. After any confirmed part use `skipped` with `partial_policy`; a later definite failure uses `failed`/`partial_failed`, and uncertainty uses `uncertain`/`partial_uncertain`. Never call the whole result confirmed |

For publications use at most three retries after initial sends, counted across the entire execution, not three for every part. For retry number 1/2/3, base delays are 2/8/30 seconds with 0–1 second jitter; a Telegram `retry_after` is a minimum and overrides a shorter base. No retry starts beyond due plus 30 minutes or in the job's quiet hours; if the next permitted instant is outside eligibility, close skipped/failed as appropriate to the evidence. The first interactive slice selects zero automatic transport retries (the product permits, but does not require, up to three); a known rejection closes failed. Its initial parts expire no later than 30 minutes from the original message time, including admission delays. No job timezone or quiet-hours setting is silently borrowed for an interactive invocation. A transport/HTTP status alone does not prove that a send was not accepted. The implementation returns a typed `Rejected`, `Confirmed` or `Uncertain` outcome; locally proven unsent/configuration failures are `Rejected` and does not apply generic automatic POST retries.

Start conservatively at one outstanding send per bot, no more than one message/second per bot and one part/three seconds per group, with Bot API rate-limit responses taking precedence. This is DomusMind's own limiter, not a guarantee about Herd's concurrent sends. Shared-bot 429 responses reduce throughput without restarting producers. Rate pacing cannot defer a quiet-hours occurrence or extend freshness. Membership-verification rate limits also pause disclosure; do not reuse old verification to maintain throughput.

Render plain text (`parse_mode` omitted), disable link previews and do not accept model-supplied Telegram entities. Split on paragraph/word boundaries without breaking Unicode graphemes, at most 3,500 UTF-16 code units per part including attribution and `(i/n)`. This stays below Telegram's 4,096-character limit conservatively. Bound generation/rendering to four parts; if oversized, produce a fixed explicit truncation notice and link to authenticated app reading rather than silently omitting facts. Persist ordered parts once before sending; all parts repeat enough source/producer attribution to stand alone. Send serially, never resend a confirmed part, and stop the sequence on an uncertain part or lost authority. Part status is metadata; a partial result is not a successful complete answer.

<!-- pdac:cite id="BR-TELEGRAM-DELIVERY" digest="sha256:cb8badd2dc86a2bd46c3ae3b7a51bf861f7cac7264fce8824f9edf5fa1934c9d" -->
<!-- pdac:cite id="BR-TELEGRAM-JOB-POLICY" digest="sha256:e93ca4a2fdc45adbbad57771c377e908c340bf39d13437b645f0d13c31f8a4be" -->

## Credentials, retention and stale-work fences

The operator supplies the bot token from its protected runtime secret facility; only the Infrastructure Bot API client can resolve it. Use a dedicated HTTP client with no request/body/URL-path logging: Telegram embeds the bot credential in the URL path. No token reaches Contracts, the database audit, domain events, issue text, metrics or raw exception diagnostics. Never install a second bot merely to avoid ingress handover. Existing Herd secret custody is unchanged; token rotation is coordinated with its sender without reading or copying credentials into this repository.

Provider credentials stay in the existing protected provider-route store; bot possession grants no household access. Binding nonces are random, hashed, single-use and expire in ten minutes. Rate-limit management and challenge issuance per authenticated user/pairing. Current auth and household membership checks apply even if proof or a grant once succeeded.

A detailed read grant has an explicitly displayed expiry, selectable from one to 30 days. The group household consent has no calendar expiry while its verified audience, manager and disclosure remain current. Expiry or loss of authority disables dependent work; renewed consent issues a new grant ID and requires job enablement again. Job scope must be a subset of its current integration grant; a job never extends that grant's expiry. Default challenge issuance is at most five per user/pairing per hour, with only one outstanding challenge; authenticated manager controls are rate-limited without weakening per-request authorization.

For transient bodies use per-execution authenticated encryption with keys held only in the owning process's memory, bounded by the absolute expiry. Do not persist these body keys in Data Protection or backup storage. The database outbox durably preserves identity/claims/status; ciphertext is only a same-process retry aid. On process loss, an unsent result with a lost key closes failed without regeneration; a `Sending` claim closes uncertain. This deliberately sacrifices some restart delivery to avoid retained recoverable content or duplicate inference. It is not a promise of guaranteed eventual delivery.

| Boundary | Required removal |
| --- | --- |
| Ordinary/ineligible message | Discard immediately after eligibility filtering; no content or per-message retained hash |
| Produced answer | Erase invocation text as soon as the reusable result commits; context exists only during production |
| Terminal confirmed/skipped/failed/uncertain execution | Delete invocation/result/parts ciphertext and in-memory keys immediately; retain only permitted redacted metadata |
| Absolute 24 hours from invocation receipt or occurrence receipt | Reject access to body/key at expiry and delete both, regardless of worker status; a minutely expiry sweep provides physical cleanup, not authority to use expired data |
| 30 days from update receipt or occurrence due time | Delete execution and part metadata, acknowledgement IDs and retry diagnostics |
| 90 days after associated binding/grant/job revocation | Delete its actor/action/time/identifier security audit rows; revoked configuration is removed when no longer needed for security/retention enforcement |

The polling cursor/time floor and per-job scan watermark/local-date fence are active control configuration, not retained per-delivery history. They survive delivery-row expiry. Reject incoming messages older than the activation/time floor or freshness window; after an unverifiable reset/restore re-establish evidence before reading. Re-enablement starts after now and the stored fence, never scans deleted executions as new. Do not delete fences while their active bot/job exists; a newly paired generation cannot accept old updates or old job IDs.

Exclude payload-bearing `telegram_executions` data and dependent delivery-part data from logical exports and diagnostics; ciphertext is colocated with execution claims for atomic replacement/erasure. Preserve active stream/job replay controls. Encryption keys never enter backups/WAL; retained ciphertext is unrecoverable after key deletion. On restore pause the integration, erase orphaned transient rows, close interrupted claims and reconcile audience/authority before enabling a new polling epoch. No restoration of a backup restores consent to send. Existing append-only domain events must never contain Telegram bodies, provider context or the expiring integration audit; use the bounded security-audit table instead.

Before pairing/use/enablement, disclose that the group sees the answer, what Telegram and every possible provider receive, their independent retention and how to delete sent messages using Telegram's own controls. State that revocation cannot recall copies or guarantee remote deletion. Route, fallback or disclosure changes invalidate old job enablement. Operational logs contain only category/count/opaque correlation; forbid bodies, context, names, credentials and raw URLs. Test redaction on all failure paths, not just success.

<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:d7255dbf9bc7be54e4a30cebb935eb7c0b8176afefb905d00d9dc55c7e20e944" -->
