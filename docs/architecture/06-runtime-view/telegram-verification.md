---
title: Telegram architecture verification and implementation seams
description: Product-derived scenario coverage, source evidence and the tests required from later Telegram implementation slices.
---

# Telegram architecture verification and implementation seams

> This page describes the delivered or earlier accepted design. The product definition has since changed: see [accepted behaviour that is not built](../11-risks-and-technical-debt/README.md#accepted-behaviour-that-is-not-built).

## Scope and evidence meaning

This matrix reviews the architecture against the accepted PDaC `v1alpha2` baseline and [Telegram specification](../../../openspec/specs/telegram/spec.md). ProductShape 0.26.0 owns model/citation validation; OpenSpec 1.16.0 and ArcShape 0.4.0 own their installed checks. PR #403/source revision `87b6bdf1f357fbfd9a4dff638bb56cca4bf0e288` are host-supplied provenance, not independently authenticated execution evidence.

This #394 delivery changes documentation only. Product runtime tests below are **required future tests, not implemented or executed here**. Their proposed IDs are handoff labels, not claims that test methods exist. Current-stage checks exercise documentation structure, accepted-model/overlay validity, citations, links and diagram freshness. Exact commands, terminal exit statuses, review results and generated reader evidence belong in the PR's Actions artifacts. Those checks cannot prove Bot API interoperability or security behavior in a running installation.

## Structured behaviours and full conjunctive outcomes

| Accepted behaviour and meaning | Owning implementation seam and proposed test | Level and required observations |
| --- | --- | --- |
| `SB-TELEGRAM-GROUP-READ`: authorized original middle mention → same-group audience-safe Agenda answer, requester/producer attribution, no personal external entries, no writes/history | `ReceiveTelegramUpdate`, `ProduceTelegramAnswer`; `TG-GROUP-READ` in future `tests/backend/DomusMind.Application.Tests/Features/Chats/Telegram/` | Handler/context tests with query/provider spies; API-to-fake-Bot-API integration for emoji UTF-16 offsets and Spanish middle mention; live same-group acceptance later |
| `SB-TELEGRAM-ORDINARY-MESSAGE`: ordinary text → zero model/read/history/content/answer | Ingress classifier and provider boundary; `TG-ORDINARY-DROP` in future `DomusMind.Infrastructure.Tests/Telegram/` | Feed ordinary, reply-only, other-bot mention, edited, forwarded, anonymous, media, quote and wrong-destination updates; assert zero source queries, provider calls, outbox bodies and output sends; inspect redacted diagnostics |
| `SB-TELEGRAM-OUTSIDER-PAUSE`: outsider membership event → pause replies, scheduled sends and retries; manager reconciliation reason | `PairTelegramGroup`, audience policy and every production/send gate; `TG-AUDIENCE-PAUSE` in future application/API Telegram tests | Inject outsider/unexpected bot/missing event/count mismatch/403 membership query/lost poll lease; assert denial before reading and before each queued part/retry; authenticated manager reason contains no content |
| `SB-TELEGRAM-DAILY-AGENDA`: explicit 09:00 Europe/Madrid slot → one durable execution, scoped read once, authority recheck, job attribution, zero writes | `ConfigureTelegramPublication`, occurrence claim and deterministic producer; `TG-DAILY-AGENDA` in future application/infrastructure Telegram tests | Frozen-clock unit tests plus real PostgreSQL parallel claims; fake read/send boundaries; separate live explicit-enable acceptance |
| `SB-TELEGRAM-UNCERTAIN-DELIVERY`: possible acceptance → uncertain, no automatic resend/inference/action, bodies erased, redacted manager status | Delivery adapter/claims and expiry; `TG-SEND-UNCERTAIN` in future infrastructure/API Telegram tests | Fault injection after request write and before ack commit, including process restart; assert one producer and no subsequent send, key/body erasure, manager-visible uncertainty within 30 days |
| `SB-TELEGRAM-ACTION-TO-INBOX`: explicit Plan request → authenticated Inbox instruction, zero automatic copy/staging/Plan change, normal review still required | History-free answer boundary; `TG-ACTION-TO-INBOX` in future application Telegram tests | Spy Chat/Inbox/event/domain writes and malicious provider proposal; all remain zero. Browser management/content review later verifies the instruction has no prefilled Telegram body |

<!-- pdac:cite id="SB-TELEGRAM-GROUP-READ" digest="sha256:0af9f082160a532a6f9c009584f1c877b08cb84d97d823ec6eb5e4c2bd628b4a" -->
<!-- pdac:cite id="SB-TELEGRAM-ORDINARY-MESSAGE" digest="sha256:9d1541cecda8115f30022ac911281e6b00b12c4cee8422fed4248dca937ad20c" -->
<!-- pdac:cite id="SB-TELEGRAM-OUTSIDER-PAUSE" digest="sha256:eec2c3d5f5eb9f2d1ff06e37075d24128733fd55a73a7abbf21c0b01e53eaf17" -->
<!-- pdac:cite id="SB-TELEGRAM-DAILY-AGENDA" digest="sha256:f985f8adff463c6801b5881dfc527552f58ee4bbd300d0ee74762576608ff96c" -->
<!-- pdac:cite id="SB-TELEGRAM-UNCERTAIN-DELIVERY" digest="sha256:84c3ca12b313cfc67e23dd63e33d522081ed978912eddd554545bfa2fd8fb183" -->
<!-- pdac:cite id="SB-TELEGRAM-ACTION-TO-INBOX" digest="sha256:0e597f4ff74f248446f30da58e00fedb23b5ee573c6b1ccf6e367b2464a148b8" -->

The provider-generated citation digest, not a copied SB title, binds scenario meaning. Later implementation receipts must name actual test IDs/paths, run/source/model revisions, exact command and outcome; use ProductShape's supported `pdac-verification-evidence/v1alpha1` external-evidence format for those results. Architecture checks do not masquerade as executed SB behavior evidence.

## Additional contract boundaries

| Contract scenarios | Required test seam and evidence |
| --- | --- |
| Pairing does not create Person, read grant or enabled job; wrong household, username-only identity, replayed/expired challenge, manager confirming another person are denied | `TG-BINDING` application/API tests with authenticated separate people and real PostgreSQL atomic challenge consumption; no credential borrowing |
| Unknown audience, removed bot, admin capability lost, destination migration, grant expiry/revocation block all old work | `TG-AUTHORITY` policy tests and delivery integration; no automatic `migrate_to_chat_id` redirect; explicit new pairing and enablement required |
| Requester private read is not disclosure; selected-child grant cannot read Tasks/Lists/Areas | `TG-SOURCE-INTERSECTION` source query/context tests, no private titles/metadata in provider request or output; List-derived reads disabled while visibility is unprovable |
| No timezone inferred, quiet hours 22:00–08:00, optional daily 09:00 selection, material edit disables | `TG-JOB-CONSENT` handler tests and later authenticated management browser journey with content acceptance |
| Fold once at first instant, gap skipped, exactly 30-minute boundary, stale restart skipped, pause/re-enable and timezone edits do not replay | `TG-LOCAL-SLOTS` TimeProvider tests over Europe/Madrid spring/fall dates, overnight quiet hours, persistent fence and database uniqueness |
| One active execution, duplicate updates and restarted production never regenerate | `TG-CLAIM-RECOVERY` real PostgreSQL competing workers plus crashes before/after cursor/production/result/attempt commits; in-memory EF is insufficient for uniqueness/transactions |
| Known publication 429 rejection reuses result; three retries total, backoff/retry_after/freshness limits; interactive budget zero; 5xx/timeout is not assumed safe | `TG-RETRY-CLASSIFICATION` fake HTTP and frozen-clock tests; verify global retry budget across parts, no borrowed interactive timezone and zero producer re-entry |
| Unicode splitting, fixed attribution, confirmed/unknown/failed/paused partial output | `TG-PARTS` Unicode and plain-text renderer tests plus fault-injected ordered sends; never resend an acknowledged part or claim complete success for partial delivery |
| Completion/24-hour/30-day/90-day retention, redaction, restore without keys, no replay after metadata deletion | `TG-RETENTION` clock/DB/key-lifecycle tests; inspect both success and failure stores/logs; expired metadata absent and active fences still reject stale work |
| Provider unavailable, fallback disclosure, injection/change acknowledgement, source coverage/truncation | `TG-PROVIDER-BOUNDARY` provider spies/structured fake replies; empty history, no write tools, fixed safe errors, effective target attribution and consent-revision checks |
| Single polling handover, minimum admin reception, Herd sends survive, no public model exposure | Connected operator acceptance on intended runtime, separate from CI; retain redacted results without tokens, household content or live endpoint details |

<!-- pdac:cite id="FR-TELEGRAM-PAIRING" digest="sha256:05f59ee070641d886da38399e14adb41e5b108ab5788f9725e63207b8e552a56" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:95e93fa6941b7360e9d9d7232f54cddd44476d10f0768067aaed58b5a406de73" -->
<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:bc757f6fdf8ffe5ba15a383e654c3740511dd4485b5640fffbf61c9d244fb1e1" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba" -->

## Lifecycle applicability and remaining gaps

There is no accepted Telegram domain lifecycle artifact. Proposed pairing/claim/delivery state names are integration control states, not invented product lifecycle transitions. The six Telegram SB artifacts contain no `covers-transition` edges; do not manufacture them.

`LC-INBOX-PROPOSAL` is an unchanged neighbour: `PENDING → EXECUTING` only through authorized `APPROVE`, then `APPLIED` through `APPLY`, `REJECTED` through `REJECT`, or `PENDING` through `RECOVER-UNAPPLIED-FAILURE`. Applied/rejected are terminal. Telegram creates no proposal and triggers none of these transitions. `TG-ACTION-TO-INBOX` must prove forbidden Telegram approval/execution and unchanged terminal proposals; accepted Inbox transition tests remain owned by Inbox. Tasks/Plans/Lists lifecycles are likewise not advanced by a read-only publication.

<!-- pdac:cite id="LC-INBOX-PROPOSAL" digest="sha256:f80facee31e7c368cfc880494c1775b6a204ad77750288ef32805b3163719d4e" -->

Known delivery prerequisites are explicit source List privacy enforcement, a reachable disclosed provider for inference, real per-person consent and operator-qualified polling/admin handover. They are not missing architecture decisions or permission to claim runtime delivery. Any later change to accepted audience/retention/scheduling intent requires a Product Change, not an implementation workaround.

## Pairing foundation implementation evidence

The #395 source now contains executable PostgreSQL/wire tests in [`TelegramPairingPostgreSqlTests.cs`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramPairingPostgreSqlTests.cs) and [`TelegramBotApiTests.cs`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramBotApiTests.cs), plus HTTP boundary tests in [`TelegramIntegrationsControllerTests.cs`](../../../tests/backend/DomusMind.Api.Tests/Controllers/TelegramIntegrationsControllerTests.cs). They cover individual proof, competing consumption, access revocation during remote checks, outsider/admin/stream changes, credential-safe failures, numeric contracts and retention. They do not prove a running poller, a live household grant, an assistant response or a received publication.

## Ingress implementation evidence

The #396 source adds [`TelegramIngressPrivacyTests.cs`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramIngressPrivacyTests.cs), [`TelegramIngressPostgreSqlTests.cs`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramIngressPostgreSqlTests.cs) and [`TelegramReceiverConflictTests.cs`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramReceiverConflictTests.cs). These exercise UTF-16 middle mentions, excluded original-message forms, ordinary-message query/storage exclusion, real concurrent PostgreSQL ownership fences, transactional control proof/cursor commits, duplicate invocation suppression, membership invalidation ordering, grant/sender rejection, process-local ciphertext including PostgreSQL timestamp precision, recovery/retention and actual worker shutdown on webhook/consumer conflicts. The fake-wire tests also assert the exact long-poll subscriptions and absence of destructive queue options. These checks do not prove a live human mention, inferred response, scheduled publication or device receipt.

## Authorized-answer implementation evidence

The #397 source adds real PostgreSQL read/production/delivery scenarios in [`TelegramReadAnswerPostgreSqlTests.cs`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramReadAnswerPostgreSqlTests.cs), [`TelegramAnswerReliabilityTests.cs`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramAnswerReliabilityTests.cs) and [`TelegramReadGrantPostgreSqlTests.cs`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramReadGrantPostgreSqlTests.cs). Synthetic fixtures include valid shared sources, persisted private/unknown Lists, an owner-only external entry and a separate household. These tests cover positive four-capability Spanish answers, omission before provider projection, empty history/no writes, scope/disclosures, effective fallback, current revocation around inference/send, competing claims, partial/uncertain outcomes and retention. [`AssistantStructuredRequestTests.cs`](../../../tests/backend/DomusMind.Infrastructure.Tests/Chats/AssistantStructuredRequestTests.cs) exercises the actual outgoing adapter request against a schema-rejecting fake provider; its original malformed request failed and the minimal root-schema fix passed. None of these synthetic receipts proves node-home provider availability or a live family-device receipt.

## Publication implementation evidence

The #398 source adds [`TelegramPublicationTimingTests.cs`](../../../tests/backend/DomusMind.Application.Tests/Chats/TelegramPublicationTimingTests.cs) and [`TelegramPublicationPostgreSqlTests.cs`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramPublicationPostgreSqlTests.cs). They exercise explicit enablement, DST gap/fold rules, quiet/freshness boundaries, concurrent slot claims, group-safe DailyAgenda reads, configuration invalidation, one retry budget across parts, permanent uncertainty and independent occurrence fences after metadata expiry. The authenticated jobs controller is covered by the existing HTTP authentication matrix. These are source/fixture receipts; they do not prove a live configured job, actual Telegram acceptance or device receipt.

## Final qualification seams

[`TelegramTemporalQualificationTests.cs`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramTemporalQualificationTests.cs) reproduces and guards the explicit Tasks period boundary on real PostgreSQL. The typed date range excludes undated Tasks before projection. A general pending read retains them.

Publication PostgreSQL cases additionally cover quiet hours after production, process loss with produced versus unacknowledged sends and active-job audit retention independent of revoked pairing/grant cleanup. [`AssistantHttpLoggingTests.cs`](../../../tests/backend/DomusMind.Infrastructure.Tests/Chats/AssistantHttpLoggingTests.cs) resolves the real named provider clients and checks transport-failure redaction against an enabled logging control. These fixtures remain distinct from live family/device acceptance in #401.

## Agents Host conversation evidence

[`TelegramPlanningEndToEndTests.cs`](../../../tests/backend/DomusMind.Agents.Host.Tests/TelegramPlanningEndToEndTests.cs) sends the original Telegram message to a scripted model through the real Agents Host and core. It verifies shared fact scope, withdrawal before delivery, consent revocation before confirmation and the actor-bound action button. [`NativeFamilyAgentAdmissionTests.cs`](../../../tests/backend/DomusMind.Api.Tests/Platform/NativeFamilyAgentAdmissionTests.cs) exercises typed argument validation, forbidden calls and the call budget.
