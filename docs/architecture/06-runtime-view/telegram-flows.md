---
title: Proposed Telegram runtime flows
description: Authorized pairing, mention processing, publication and restart flows for the Telegram target.
---

# Proposed Telegram runtime flows

> This page describes the delivered or earlier accepted design. The product definition has since changed: see [accepted behaviour that is not built](../11-risks-and-technical-debt/README.md#accepted-behaviour-that-is-not-built).

These textual sequences map the [proposed components](../05-building-block-view/telegram-components.md) to runtime actions. They are implementation contracts for subsequent children, not live observations. [Section 08](../08-crosscutting-concepts/telegram-safety-and-delivery.md) owns reusable authorization and delivery policy.

These flows are built. A change of owner of the receiver, a webhook or consumer conflict, a membership change or an unavailable transport pauses disclosure. After an outage the group resumes by itself when the same people are in it.

## Pair and prove a complete audience

1. The authenticated manager creates a draft pairing for the numeric bot and a private basic group or private supergroup. Public usernames, channels, linked discussion destinations and forum-topic routing are rejected in this initial group-only slice. Infrastructure verifies the bot using `getMe` and the destination using `getChat`; user-supplied names are not identity. Before group challenges can be consumed, the operator completes the polling/admin handover in [section 07](../07-deployment-view/README.md#proposed-telegram-placement-and-cutover). Draft/paused pairings can process bounded identity and membership control events, but never household reads or assistant messages.
2. Each human signs in to their own authorized household access and explicitly requests a binding challenge. The application stores only the hash of a 256-bit random nonce, the user/household/pairing and a ten-minute expiry. The person posts `/link@<verified-bot-username> <nonce>` as an original group text message. This is a bounded pairing-control command, not an assistant invocation; no inference or household-data read occurs.
3. The single poller rejects forwarded/anonymous/bot control messages, atomically consumes the challenge with the observed numeric `from.id`, and discards the raw control text. The same signed-in person confirms the observed numeric identity and group in the application before activation. A manager cannot confirm another person's binding. Replays, concurrent consumption, mismatched household, expired nonce and conflicting active identities fail closed. No private bot-chat detour or new Person is created.
4. The manager attests the complete roster of numeric humans, with only the paired bot as the nonhuman participant. All humans must already have active proved household bindings; anyone unable to prove their own authorized access leaves the integration paused. Initial group control processing is not permission to ingest ordinary conversation or invoke the assistant.
5. Before marking verified, the application combines that attestation with fresh `getChat`, `getChatMemberCount`, membership verification of each numeric bound identity and the bot, and continuous membership-event evidence. The expected total is exactly the attested humans plus the one bot. Administrators are not a roster. Missing/contradictory/unsupported checks leave `Paused` and show only a redacted reason to the manager.
6. The manager makes one decision for the group after reviewing group visibility, provider route/disclosures, retention and Telegram deletion instructions. Pairing enables neither reads implicitly nor any job. Personal binding revocation or loss of household access invalidates the pairing's evidence and queued authority immediately.

## Dedicated private topics

[ADR-0031](../09-architecture-decisions/ADR-0031-connect-personal-google-accounts.md)
describes the private channel for [personal Gmail review](../../product/model/requirements/functional/fr-personal-gmail-review.md).
The Telegram adapter reads `has_topics_enabled` from the configured bot. Its private-topic
parser requires an original human text message in a one-to-one bot chat, the same numeric
chat and sender identity, and a positive thread identifier. The private sender includes
the thread and the original message in the request, protects the content, and checks
the acknowledged chat and thread. The receiver currently leaves private-topic intake
disabled.

The remaining binding and delivery flow is:

1. Verify the signed-in adult and their selected, confirmed personal agent. Prove control
   of the one-to-one Telegram chat and record the bot, chat, thread, sender, adult member,
   DomusMind account and agent. Use the thread returned for the verified destination.
2. Use the existing fenced receiver. Match the current binding before accepting a
   message and submit the same local-only personal work used by web Chats. Deduplicate
   by the bot and update identifier before advancing the receiver cursor. Unbound
   chats and topics have no personal tool access.
3. Recheck the binding and adult/agent authority on the work lease, before Gmail
   reads return, and immediately before claiming delivery. Use the captured chat,
   thread and message identifiers for the reply. A revoked binding invalidates
   queued delivery. An uncertain Telegram acknowledgement consumes that send claim.
4. Qualify topic creation, text ingress and same-topic delivery with the selected bot.
   Exercise revocation, attempts from another account, and a missing thread with
   synthetic content before opening access to Gmail.

## Poll, reject, checkpoint

1. `TelegramIngressWorker` obtains the sole database lease for the numeric bot, with a fencing epoch. It verifies there is no configured webhook; it reports a conflict rather than silently deleting a webhook or using `drop_pending_updates`. An HTTP 409 competing-consumer response pauses ingestion and disclosure, not a retry race against another consumer.
2. Use `getUpdates` with a 25-second long-poll timeout and explicit `allowed_updates`: `message`, `my_chat_member`, `chat_member`, `callback_query`. Keep one request outstanding. Renew a 60-second lease every 10 seconds; lost ownership cancels polling and prevents stale-epoch commits. Telegram bot administrator status is required for the selected membership/reception boundary. A failed capability check never silently falls back to privacy-mode assumptions.
3. Process updates in numeric order. Membership, bot removal, destination migration and control messages go to their bounded control handlers. For assistant text, require the paired numeric group, an original message from a human account and bot-addressed Telegram metadata. Accept a matching mention or text mention, a recognized bot command, or a reply to the requester's recorded bot message in the same pairing and receiver epoch. Respect Telegram's UTF-16 offsets. Do not copy quoted messages, captions or media into the request.
4. Discard ordinary/ineligible message bodies in memory before persistence, household queries, inference, telemetry or history. Advancing a shared bot cursor is allowed; storing an ordinary-message row or its content/hash/embedding is not. Pending pairing-control nonces follow their separate bounded path.
5. For an eligible invocation, check the current bound sender and audience before accepting work. Insert its unique `(bot, update_id)` execution and protected eligible text together with the cursor advance in one database transaction. A crash before commit allows redelivery without a second committed execution; after commit the same update is a no-op. Acknowledge the batch to Telegram only by polling with the next committed offset. A raw update dump is never a recovery mechanism.
6. Checkpoint every safely handled update, including rejection, before moving on. An invalid transport envelope produces a redacted fault and pauses the stream if safe acknowledgement is impossible; it does not log the envelope. At initial handover discard stale queued messages as data, while applying relevant control invalidations. Only messages created after activation and within the interactive 30-minute eligibility window can execute.

Telegram may reset update numbering after a long idle period; do not infer missing updates solely from non-contiguous integers or lower IDs. After extended downtime, restore, an unprovable cursor reset, lost membership evidence or change of polling owner, pause and reconcile before disclosure. Establish a new authenticated polling epoch and time floor without replaying old message bodies. A bot API outage never grants stale audience evidence.

## Produce a response for the verified conversation

1. The receiver admits the original message by its envelope, binding and current grant. Ordinary text is retained verbatim in the existing protected transient body. Slash commands and callback tokens are wire controls. Bot mentions prove invocation and do not supply intent.
2. The worker claims the execution and rechecks the verified group. With explicit inference consent, the core enqueues a Telegram conversation work item. The queue holds the current scope and an opaque reference. In memory, the core gives Agents Host the original message, the requester, the local clock and weekday, time zone and household language.
3. AgentRunner uses ToolSet and the same core model gateway as other agent work. The core provides a local route and the tools admitted under the group grant. The language model chooses a tool and its typed arguments. The root and its delegations share a 25-second deadline, 16 tool calls and the group disclosure scope.
4. The core resolves the current actor, roster and authority on every call. Agenda, lists, tasks, areas and assets read through the shared projection. Inventory requires the active inventory grant for the same verified group in addition to inference consent. The delivery check retains the inventory grant and its revision. Document tools read from the group document scope. Home tools resolve classified entities through Operation. Recall returns shared facts only. Each tool returns bounded output and records the evidence the core needs to recheck before sending.
5. The core prepares at most one action from validated tool arguments. It applies a shopping change at once, unless a detail comes from the recent messages of the group or the group has not accepted these actions yet. For any other action it displays the specific change and an actor-bound confirmation button. The owning module rechecks the original conversation grant and current action authority before applying the confirmed change. The bot uses the resulting operation status to report what happened.
6. The explicit direct reads are `/today`, `/tomorrow` and `/lists`. They use the same permissions without a model. If the group has no inference consent or the agent or model is unavailable, the bot explains the limitation and offers the permitted direct-read buttons.
   A shopping change records which products it touched and the time of their last change. The requester's Undo locks the list, compares those times and reverts the whole request, or changes nothing and says who changed a product. It survives a restart of the receiver, because it needs no text kept in memory. The database keeps a removed product for a day, or until Undo uses it, so that it comes back as it was.
7. The result uses the existing outbox. The receiver rechecks the grant, audience and captured evidence immediately before sending. It discards transient inputs and results under the delivery policy.

One decision of a manager covers reading what the household shares, understanding messages and preparing changes. `TelegramGroupAssistance` writes the read grant and the family action consent together and keeps the daily summary under the new revision. It has no expiry. A change of model, group or manager makes it stale, and the screen asks again.

Under the household consent, `read_agenda` gives the assistant the same rows as the direct day, for up to 31 days: plans, tasks, routines, list items, notes, meals and connected calendars. Connected calendars are busy time with the name of the person. When the requester asks about their own day, the tool returns only their calendars, with the details that they share with the household. The scheduled publication leaves connected calendars out.

<!-- pdac:cite id="BR-DIRECT-READS-WITHOUT-AGENTS" digest="sha256:916f9dbf2e903d77dec5ef2886272f04166bde59cd82ceb8c716b65e622fb3d7" -->

## Publish a local occurrence

1. A manager with the current decision for the group chooses the hour of the daily summary, in the time zone of the household. Quiet hours are one setting of the household. The producer is deterministic `DailyAgenda`: it reads the local day through the group-safe Agenda projection and renders it without a model. The summary changes nothing in the household.
2. The publication loop wakes every 30 seconds using injected `TimeProvider`; queries due jobs and atomically claims one execution per household/job. It computes the local slot with the chosen zone's rules, uses the first instant of a fold once, records a nonexistent time as skipped, and never substitutes server-local time. An occurrence that falls in the quiet hours of the household waits until they end, and then tells the day on which it is sent. If a newer occurrence is due by then, only that one runs.
3. The durable key is `(household, stable job ID, scheduled local date, local time)`, independent of config version, UTC offset or process attempt. Persist the UTC due instant and config revision as evidence, not identity. An edit does not manufacture a new key for the same local slot. A conservative per-job local-date fence prevents old-day replay after timezone or schedule edits; re-enable considers only slots strictly after enablement and the persisted fence.
4. Insert/claim the occurrence and advance its scan watermark transactionally before production. An atomic job lease and unique key permit one active execution. An elapsed lease does not authorize rerunning unknown production. On restart, mark old unfinished work according to its claim evidence, skip anything more than 30 minutes overdue, counted from the end of quiet hours for one that waited, advance past stale intervals in bounded batches, and never flood a backlog. At exactly 30 minutes the slot is still within the product window; no later attempt may exceed it.
5. Recheck job enabled revision, current authorizer/grant, audience, destination and route disclosures before source reads/production. Produce once, persist immutable result/attribution, then send through the delivery flow. Each part and retry rechecks all current authority plus freshness and quiet hours. If quiet hours start before any part was sent, `TelegramExecutionFinalizer.WaitOrSkipAsync` discards the result and opens the occurrence again. A changed group, schedule, time zone or disclosure invalidates old pending work; saving again cannot restore it.

A household has one daily summary. Saving it takes the same stream and job locks as the scheduler and refuses while a delivery is active. A new hour or time zone keeps the latest consumed civil date, including an uncertain delivery, so that one day is never published twice; when the time zone changes, `TelegramAgendaOccurrences` converts the recorded occurrences to the new zone first and returns a conflict when they cannot establish a date. Withdrawing the decision or disconnecting the group stops the summary.

`TelegramSummaryNotices` tells the manager who turned the summary on, in their notices in Chats and outside quiet hours, that it did not run or that the system stopped it, with the cause when it is known. `RetryTelegramSummary` opens a missed occurrence again under the same identity, once and until the end of the day on which it had to be sent. The scheduler makes every check again. The attempts have 30 minutes from the request, and quiet hours end them. An uncertain or partial summary is never retried.

## Deliver and recover

`DeliverTelegramResult` claims each part transactionally before any external send. The [delivery table](../08-crosscutting-concepts/telegram-safety-and-delivery.md#delivery-outcomes-and-retries) defines known rejection versus uncertain acceptance. A crash with a persisted `Sending` claim and no durable acknowledgement becomes uncertain, even if a send might not actually have started. This conservative loss is deliberate: Bot API `sendMessage` has no client idempotency key.

`migrate_to_chat_id` in a message or Bot API error is control evidence only: pause the old pairing, invalidate its generation and unsent parts, and retain no content in terminal work. Never follow it as an automatic redirect. The manager must explicitly pair the new private supergroup, reconcile the full roster and grants, then explicitly re-enable jobs; old results are not retargeted. A new bot token is accepted only if `getMe` proves the same numeric bot; a different bot requires a new pairing.

<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:a59f04e78897e4067fff351849bdd61f9d3cc99969957d72ef613d5e60624799" -->
<!-- pdac:cite id="BR-TELEGRAM-JOB-POLICY" digest="sha256:aa8bb931aeface3221f94880f430b5a060a35b2ce38ccdae6217e69566296e71" -->
<!-- pdac:cite id="BR-TELEGRAM-DELIVERY" digest="sha256:feeb3dfe68814badca8f6c90e6ef74a3c48e8b941f20b49d7ab4f2bfb62d143c" -->

## Power and network recovery

Recovery is always on, as `SB-TELEGRAM-RESUMES-AFTER-OUTAGE` requires. A technical outage leaves existing authority dormant while the new sole receiver drains retained events and checks the current authorized audience. Long downtime and transient transport errors do not demand another human attestation. A manual pause, a revocation or a changed audience stays blocked. Schedules retain occurrence fences; old uncertain deliveries and commands never replay. The archived [ADR-0020](../09-architecture-decisions/archive/ADR-0020-revalidate-audience-after-a-bounded-receiver-restart.md) records the original reasoning.

## Confirming discovered home actions

The agent discovers capability descriptors for exact permitted climate entities and stages one offer with up to two explicit operations. The core records the connection revision, the discovered constraints and the effective parameters. A single Telegram button claims the offer for its requester in the same conversation. Operation rechecks the group's authority, the connection and each target before dispatch. It reads each device's resulting state independently and preserves unknown outcomes without repeating a send.

### Recurring shared Agenda

A group manager can ask the family's named Owl to publish the shared Agenda on selected days. The agent offers a typed proposal with the original instructions, local schedule, sources, group and recipients. Core persists the proposal disabled. The Telegram confirmation is bound to the requester and the original message. It enables the trigger only if the approved audience is still current.

Platform Triggers owns the recurring occurrence and daily delivery claim. At runtime the group projection includes shared Agenda entries and authorized availability by person. The canonical Agenda is assembled by core. The local model can select a fixed joke from the assignment instructions. If the model fails or returns unsupported output, the canonical Agenda still goes out. The Telegram publication channel checks current audience, source, quiet hours and local day immediately before sending. A changed audience pauses the assignment when evaluated. An uncertain delivery consumes the occurrence claim.
