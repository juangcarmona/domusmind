# Design

<!-- pdac-scope: cited -->

## Context

See [proposal.md](proposal.md) for motivation and the accepted [Telegram specification](../../specs/telegram/spec.md) for behavior. PR #403 and source revision `87b6bdf1f357fbfd9a4dff638bb56cca4bf0e288` are host-supplied provenance. The source has no Telegram adapter. Web `AnswerAssistantQuestionHandler` loads twelve previous messages; Telegram must not use that handler. Herd's current interactive pairing-only polling and ordinary-member restriction are owner-supplied operational evidence, not locally tested behavior.

## Goals / Non-Goals

**Goals:** make the next application slices implementable without guessing transport, consent, data ownership or recovery. Keep framework-dependent delivery/control records out of the domain. Separate current source evidence, accepted product rules and proposed architecture.

**Non-goals:** deliver a bot, change web Chat behavior, add a generic scheduler/repository/mediator, activate a provider, modify Herd, deploy, or accept an ADR on the owner's behalf.

## Decisions

1. Propose long polling in the existing DomusMind API process, with one persisted polling lease/checkpoint per numeric bot. It needs no public webhook endpoint. A bounded Bot API adapter sends only DomusMind-authorized results through the same bot; existing Herd sends remain untouched. Operational handover stops Herd interactive polling for this bot. No second bot or Herd scheduler is introduced.
2. Keep pairing, per-person numeric bindings, explicit integration grants, jobs, occurrences, transient outbox and redacted audit/control records in PostgreSQL through EF Core. Application owns policy; Infrastructure owns transport, worker loops, leases, encryption and storage mapping. Existing mediator and explicit Contracts remain unchanged.
3. Use a manager-confirmed complete roster plus individual authenticated bindings, fresh destination/count/membership checks and uninterrupted membership evidence. Choose minimum-rights bot administration for guaranteed other-user membership checks and reception, not a count-only or privacy-mode assumption. Handover happens after existing Herd pairing; further Herd pairing is not supported while DomusMind owns ingress. Missing capability/evidence pauses disclosure.
4. Reuse the household provider route and adapters only below a new Telegram context boundary: no conversation turns, no staging, group-safe typed reads, bounded original question and provider attribution. No direct Bastion transport or unverified Herd agent API is selected. An absent reachable, disclosed provider returns honest unavailable feedback; deterministic Daily Agenda does not need inference.
5. Use durable local occurrence keys independent of config version, monotonic stale-work fences and a transient multipart outbox. Generation and send claims commit before their external effects. Unknown generation is not replayed; ambiguous send is uncertain. Terminal work deletes bodies. Existing append-only domain events never receive Telegram content or expiring integration audit payloads.

The detailed contracts belong in the corresponding canonical architecture sections rather than a second plan-only specification.

## Risks / Trade-offs

- Bot API cannot enumerate a complete roster or make authorization atomic with delivery → combine manager attestation and fresh bounded evidence, pause on gaps, and disclose residual external-service race/retention limits.
- Shared bot has unrelated Herd sends outside DomusMind's outbox → preserve them without claiming a global rate or privacy guarantee; honor Telegram rate-limit responses conservatively.
- The saved provider route has not been qualified for authentication, connectivity or inference → do not claim live inference; test and disclose the retained route before inference acceptance.
- Polling handover and minimal admin rights need operator acceptance in a later runtime slice → no live changes in this PR; record a reversible cutover and acceptance cases.

## Migration Plan

This documentation requires no database migration. Later runtime work uses additive control tables, disabled defaults, explicit operator polling handover, per-person proof and manager enablement. Rollback pauses the integration, invalidates pending work and stops polling before any previous consumer resumes. It preserves replay fences and does not restore authority or replay content.

## Verification

Validate the accepted model, active overlays, generated integrations, OpenSpec, architecture links/citations, diagrams and Markdown. Run all supplied policy checks, retain terminal command receipts, and compare the finished architecture against every Telegram requirement and structured behaviour. Build the ArcShape reader as review evidence. Runtime scenarios are a handoff test plan, not executed product tests in this architecture-only change.

<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56" -->
<!-- pdac:cite id="BR-TELEGRAM-JOB-POLICY" digest="sha256:e46cac42fd8d700ab1ab8c3981e5cddab3c02babf995978f71f66213768232e4" -->
<!-- pdac:cite id="BR-TELEGRAM-DELIVERY" digest="sha256:cb8badd2dc86a2bd46c3ae3b7a51bf861f7cac7264fce8824f9edf5fa1934c9d" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba" -->
<!-- pdac-drift ids="BR-TELEGRAM-CLOSED-AUDIENCE, BR-TELEGRAM-JOB-POLICY, BR-TELEGRAM-DELIVERY, QR-TELEGRAM-PRIVACY" summary="This delivered change follows the earlier Telegram contract; CHG-PLATFORM-CONSOLIDATION and CHG-PLATFORM-AGENTS-AND-OPERATIONS changed it, and the drift markers in openspec/specs/telegram/spec.md list the differences" -->
