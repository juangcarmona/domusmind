# Design

<!-- pdac-scope: cited -->

## Context

Accepted ADR-0014 and canonical sections 05/06/08 select an API-hosted Bot API receiver with no extra service. #395 owns explicit pairing and individual proof. The internal mediator and existing family authorization remain authoritative.

## Decisions

- Acquire/renew a sixty-second database lease, fenced by owner and epoch; renew separately every ten seconds during the twenty-five-second poll. Only the current owner can commit updates.
- Start each new ownership epoch paused, with a new activation floor and bounded queue drain. Old IDs alone are not loss evidence; the reset offset is explicit epoch recovery, and old bodies fail the time floor.
- Subscribe only to original messages and membership controls. Apply all observed batch membership invalidations before any invocation admission, then checkpoint each update transactionally. A webhook or competing receiver closes the worker until operator restart; neither is deleted or challenged in a retry race.
- Ordinary text never reaches the admission policy, source reads or persistent message records. Eligible text requires fresh sender/audience/grant authority. Store a unique bot/update execution with only original-question ciphertext and minimal reply correlation in the checkpoint transaction.
- Keep authenticated-encryption keys only in process memory, bound to execution, purpose and expiry. Recovery destroys orphaned bodies and closes unknown production rather than rerunning it. Active cursor/time floors survive delivery-metadata deletion.
- Explicit read-grant persistence is a safety prerequisite here; the next slice owns authenticated grant issuance, resource/disclosure validation and production. No default grant exists.

## Risks / Trade-offs

Remote membership checks cannot be atomic with Telegram reception or later sends; the accepted bounded assurance still requires fresh checks before every side effect. Losing a key deliberately loses a pending answer. There is no content dump, inference replay or silent webhook takeover for recovery.

## Migration Plan

Generate an additive EF migration against the running isolated PostgreSQL fixture. Integration remains disabled by default; deployment and live human reception are separate later gates.

<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:c9e72642082bbad88916f74729a244a8980181b74d37f34f18af1b0ad3d989cb" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:95e93fa6941b7360e9d9d7232f54cddd44476d10f0768067aaed58b5a406de73" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:95e93fa6941b7360e9d9d7232f54cddd44476d10f0768067aaed58b5a406de73" -->
<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:c9e72642082bbad88916f74729a244a8980181b74d37f34f18af1b0ad3d989cb" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:95e93fa6941b7360e9d9d7232f54cddd44476d10f0768067aaed58b5a406de73" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:95e93fa6941b7360e9d9d7232f54cddd44476d10f0768067aaed58b5a406de73" -->
<!-- pdac-drift ids="BR-TELEGRAM-CLOSED-AUDIENCE, FR-TELEGRAM-REPLY, QR-TELEGRAM-PRIVACY" summary="This delivered change follows the earlier Telegram contract; CHG-PLATFORM-CONSOLIDATION and CHG-PLATFORM-AGENTS-AND-OPERATIONS changed it, and the drift markers in openspec/specs/telegram/spec.md list the differences" -->
