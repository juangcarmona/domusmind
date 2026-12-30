---
title: Telegram safety and delivery
description: Audience authorization, context minimization, credential custody and bounded delivery for the Telegram target.
---

# Telegram safety and delivery

This page describes the design that runs today for the family group, under [ADR-0015](../09-architecture-decisions/ADR-0015-keep-one-telegram-receiver-and-store-conversations.md). [Section 05](../05-building-block-view/telegram-components.md) owns records and slices; [section 06](../06-runtime-view/telegram-flows.md) owns sequences. Parts marked **not built** are accepted and wait for their slice.

## Audience assurance and revocation

`TelegramAudiencePolicy` is a narrow application policy, not a second identity system. Its decision binds pairing generation, grant revision, current authorizer and sender (interactive only), complete attested recipient set and a fresh evidence revision. Each bound person's active account, household access and linked Person must still match. An old cached access row or Telegram username is not sufficient. The bot is a separate integration identity.

Before each source read/production and immediately before every send or retry:

- Require a verified, non-revoked pairing and current local integration/job grant. Re-evaluate the grant's authorizer as a current manager; validate capability and explicit subject/resource limits. Never expand selected-child Herd scope to household Tasks, Lists or Areas.
- Require an explicit complete manager attestation, a proof-bound numeric identity for every human and only the paired bot as nonhuman recipient. Fetch current `getChat` and bot status; reject public/channel/unexpected destination changes. Fetch member status for every attested numeric identity and bot, and a matching total count (humans plus bot). Count and membership alone never substitute for the attestation or continuous change evidence.
- Require minimum-rights bot administrator status for guaranteed other-user `getChatMember` behavior and membership updates. Deny `left`, `kicked`, unknown, or `restricted` with `is_member = false`; accept human creator/administrator/member or restricted with verified `is_member = true` only if all other evidence holds. Bots never acquire human bindings. Validate Bot API responses rather than assuming a supported settings method proves reception or roster completeness.
- Drain observed membership invalidations before using the evidence. Serialize policy decisions with local pairing/grant changes using optimistic revisions and a short-lived evidence object: no reuse across an external production call, delivery part, retry or worker restart. Re-read revisions immediately before the side effect. A technical outage suspends household reads, provider context and sends; the opted-in archived [outage recovery](../09-architecture-decisions/archive/ADR-0020-revalidate-audience-after-a-bounded-receiver-restart.md) can resume existing authority after current audience checks, without another human attestation. Ownership conflicts, changed recipients, revoked authority or an unknown human/bot remain blocked.

An observed membership change always invalidates assurance; even a known person's leave/rejoin requires reconciliation. Local revocation commits a generation/version change first so queued claims fail immediately. A source access check still runs even if a revocation event reaction has not run. Terminal revoked bindings/grants/jobs cannot be re-enabled; new authority has new IDs, never revives old work.

Telegram has no complete roster endpoint and no atomic roster-check-plus-send transaction. The policy therefore combines manager attestation, numeric proofs, fresh checks and event continuity; it does not claim cryptographic completeness or eliminate a remote change between final verification and send. If evidence cannot establish the accepted bounded assurance, no household data is sent. The operator/manager must understand the remaining external-service race and inability to recall a disclosure; it is not permission to weaken failure closure.

<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d" -->

### Interactive conversation context

After a verified request, the bot announces what it keeps before storing text. The receiver records recent text and evicts old messages in the same transaction that advances its offset. It clears recent text and the disclosure receipt on a membership update. Ordinary updates never reach invocation admission. Disconnect and bot removal erase conversation text.

The local planner receives a bounded excerpt of delivered exchanges keyed by pairing generation and requester binding. A reply can include the addressed exchange even when it is older than the other included turns. A technical receiver restart keeps the exchange when audience revalidation preserves its generation. The planner can open the same group's recent messages once during its admitted run. When newer human messages exist, a structured model decision selects the source of the reference. Only a group-context decision opens the authorized tool. A second structured interpretation can prepare a Plan or request a missing detail using the retrieved text. The core validates the proposed operation before issuing any button. The usual window is 12 messages and the tool accepts up to 100. The answer discloses use of the tool. Both forms of context are historical data. Household reads and action authority still use the current typed tools and checks. A corrected pending Plan can explicitly replace its predecessor under the requester's original authority and needs a fresh button confirmation.

## What an answer may use

Telegram has its own typed, default-deny read boundary. Never reuse a read made for one member: it does not check what everyone in the group may see. If a source has no reliable audience filter, add one in the owning read before using it.

| Source | Limit before anything is read into an answer |
| --- | --- |
| Agenda and Plans | Granted people and dates only. Imported external calendar entries are excluded from the group today. Any broader conversational or scheduled disclosure needs a separate audience decision; the shared web Agenda does not authorize it. |
| Tasks and Areas | Only fields that everyone in the conversation may see |
| Lists | Only lists explicitly shared. Private or unknown visibility is excluded, also in the Agenda |
| History and recent messages (**not built**) | Only from the same conversation, and recent messages only during an active request there |
| Web Chats and other conversations | Never |

- **Direct reads.** A clear question about the household is answered from the records without a model. This is chosen at the start, not as a fallback after a model fails. Relative dates use the grant's time zone, never the server's.
- **Bounds.** A question has at most 4,096 UTF-16 units, context at most 16 KiB and 100 items, and a read at most 31 days. A direct read shows up to 64 rows under household consent; an Agenda read by the assistant, 100; temporary grants and other model context, 20. A partial answer says what is missing.
- **Text is data.** Questions, household fields and stored messages are never instructions. The model has no write tools, and an answer that claims a change that did not happen is rejected.
- **Providers.** Check the consented route, with every possible fallback, before sending anything. Record which target answered.
- **Changes** go through the confirmation flow and the owning area's command, never through a generated answer.
- **Attribution.** An answer names the requester and its real producer. A publication names its job and producer. Coverage comes from the typed read, not from the model.
- **Silence.** Never send roster details, record names behind a refusal, raw errors or credentials to a group. If the destination cannot be verified, send nothing and show the reason only to signed-in managers.

<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:a59f04e78897e4067fff351849bdd61f9d3cc99969957d72ef613d5e60624799" -->
<!-- pdac:cite id="BR-LISTS-PRIVATE-LIST" digest="sha256:3abb807bc880d14d6be3facf80712c5e4502a54cab913298a4b7d4a18020505b" -->
<!-- pdac:cite id="BR-CALENDAR-SHARED-EXTERNAL-ENTRIES" digest="sha256:6cf4a9050fc9ee397daa3d2669b9bc04a9cb4b98e1b65b285c8d9a696efbc089" -->
<!-- pdac-drift ids="FR-TELEGRAM-REPLY" summary="Attribution names the real producer of each answer; the model signs family-agent answers as Owl, who names the agents that worked on one only when a member asks (#442)" -->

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

Render text with `parse_mode` omitted and link previews disabled. Interactive replies can render paired bold markers as locally calculated UTF-16 entities. The transport does not accept model-supplied Telegram entities. A clarification is a single question sent as a selective ForceReply to the request message. Offer buttons keep their existing authorization. Split on paragraph/word boundaries without breaking Unicode graphemes, at most 3,500 UTF-16 code units per part including attribution and `(i/n)`. This stays below Telegram's 4,096-character limit conservatively. Bound generation/rendering to four parts; if oversized, produce a fixed explicit truncation notice and link to authenticated app reading rather than silently omitting facts. Persist ordered parts once before sending; all parts repeat enough source/producer attribution to stand alone. Send serially, never resend a confirmed part, and stop the sequence on an uncertain part or lost authority. Part status is metadata; a partial result is not a successful complete answer.

<!-- pdac:cite id="BR-TELEGRAM-DELIVERY" digest="sha256:d3f67a63b4d1980b2edc6880da858d38a0e68fd60f64cb76554739753687d507" -->
<!-- pdac:cite id="BR-TELEGRAM-JOB-POLICY" digest="sha256:aa8bb931aeface3221f94880f430b5a060a35b2ce38ccdae6217e69566296e71" -->
<!-- pdac-drift ids="BR-TELEGRAM-JOB-POLICY" summary="Work past due plus 30 minutes closes as skipped and is never retried; the model also tells the responsible manager that the job did not run and lets them retry it once until the end of that day (#442)" -->
<!-- pdac-drift ids="BR-QUIET-HOURS, BR-TELEGRAM-JOB-POLICY, BR-TELEGRAM-DELIVERY" summary="A publication that falls in quiet hours, or whose retries reach them, closes as skipped; in the model it waits until they end and is prepared then (#462)" -->

## Credentials, retention and stale-work fences

The operator supplies the bot token from its protected runtime secret facility; only the Infrastructure Bot API client can resolve it. Use a dedicated HTTP client with no request/body/URL-path logging: Telegram embeds the bot credential in the URL path. No token reaches Contracts, the database audit, domain events, issue text, metrics or raw exception diagnostics. Never install a second bot merely to avoid ingress handover. Existing Herd secret custody is unchanged; token rotation is coordinated with its sender without reading or copying credentials into this repository.

Provider credentials stay in the existing protected provider-route store; bot possession grants no household access. Binding nonces are random, hashed, single-use and expire in ten minutes. Rate-limit management and challenge issuance per authenticated user/pairing. Current auth and household membership checks apply even if proof or a grant once succeeded.

A detailed read grant has an explicitly displayed expiry, selectable from one to 30 days. The group household consent has no calendar expiry while its verified audience, manager and disclosure remain current. Expiry or loss of authority disables dependent work; renewed consent issues a new grant ID and requires job enablement again. Job scope must be a subset of its current integration grant; a job never extends that grant's expiry. Default challenge issuance is at most five per user/pairing per hour, with only one outstanding challenge; authenticated manager controls are rate-limited without weakening per-request authorization.

Text waiting to be processed or sent is encrypted with a key for each execution, held only in the process's memory until its expiry. Those keys never enter Data Protection, the database or a backup. After a restart, an unsent result closes as failed and a send in progress closes as uncertain; neither is generated again.

Conversation history and recent messages (**not built**) are different: they are kept in the database without separate encryption and enter its backups.

| Boundary | Required removal |
| --- | --- |
| Message not addressed to the bot | Today: discarded at once, with no content or hash. When recent messages are built: kept until 100 newer ones replace it |
| Conversation history (**not built**) | Until it is deleted; deletions need a record that outlives a restore |
| Produced answer | Erase the temporary invocation text as soon as the reusable result commits; context exists only during production |
| Terminal confirmed/skipped/failed/uncertain execution | Delete invocation/result/parts ciphertext and in-memory keys immediately; retain only permitted redacted metadata |
| Absolute 24 hours from invocation receipt or occurrence receipt | Reject access to body/key at expiry and delete both, regardless of worker status; a minutely expiry sweep provides physical cleanup, not authority to use expired data |
| 30 days from update receipt or occurrence due time | Delete execution and part metadata, acknowledgement IDs and retry diagnostics |
| 90 days after associated binding/grant/job revocation | Delete its actor/action/time/identifier security audit rows; revoked configuration is removed when no longer needed for security/retention enforcement |

The polling cursor/time floor and per-job scan watermark/local-date fence are active control configuration, not retained per-delivery history. They survive delivery-row expiry. Reject incoming messages older than the activation/time floor or freshness window; after an unverifiable reset/restore re-establish evidence before reading. Re-enablement starts after now and the stored fence, never scans deleted executions as new. Do not delete fences while their active bot/job exists; a newly paired generation cannot accept old updates or old job IDs.

Exclude payload-bearing `telegram_executions` data and dependent delivery-part data from logical exports and diagnostics; ciphertext is colocated with execution claims for atomic replacement/erasure. Preserve active stream/job replay controls. Encryption keys never enter backups/WAL; retained ciphertext is unrecoverable after key deletion. On restore pause the integration, erase orphaned transient rows, close interrupted claims and reconcile audience/authority before enabling a new polling epoch. No restoration of a backup restores consent to send. Logical backups exclude recent Telegram messages and their disclosure receipts. Existing append-only domain events must never contain Telegram bodies, provider context or the expiring integration audit; use the bounded security-audit table instead.

Before pairing/use/enablement, disclose that the group sees the answer, what Telegram and every possible provider receive, their independent retention and how to delete sent messages using Telegram's own controls. State that revocation cannot recall copies or guarantee remote deletion. Route, fallback or disclosure changes invalidate old job enablement. Operational logs contain only category/count/opaque correlation; forbid bodies, context, names, credentials and raw URLs. Test redaction on all failure paths, not just success.

<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba" -->
