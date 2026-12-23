# Design

<!-- pdac-scope: cited -->

## Context

The accepted pairing requirement is in `openspec/specs/telegram/spec.md`. ADR-0014 and the Telegram building blocks, runtime flows and safety concepts define ownership and fail-closed behavior. This slice does not establish a continuous polling stream.

## Goals / Non-Goals

**Goals:** Implement authorized management, independently proved identities, durable revocation, and the typed control and evidence seams needed for later ingress.

**Non-Goals:** Assistant replies, read grants, jobs, a continuous poller, web administration, or live Telegram acceptance.

## Decisions

- Use the existing authenticated household boundary and internal mediator, rather than inventing a bot principal or allowing a manager to confirm another person.
- Generate 256-bit, ten-minute challenges; persist hashes and consume atomically in PostgreSQL. A trusted typed control path receives original-message observations; a public assertion endpoint would allow forged sender identities.
- Persist pairing generations and binding versions, with database uniqueness for active records. Revocation invalidates prior authority; a later ingress or delivery implementation must recheck it before side effects.
- Require manager attestation, fresh destination and member evidence, and stream continuity together. Count or known-member checks alone are insufficient; absent stream evidence pauses disclosure rather than assuming success.
- Resolve the token only through protected operator configuration in a dedicated transport without URL-path or body logging. Activation defaults off.

## Risks / Trade-offs

- [Unobservable outsider or lost stream] → Pause and require reconciliation; no claim of atomic roster verification and delivery.
- [Concurrent challenge replay or conflicting binding] → Use conditional database changes and uniqueness constraints, verified against PostgreSQL.
- [Missing later poller] → Keep continuity unproven in production until the later ingress slice supplies evidence.

## Migration Plan

Apply an additive migration before enabling management. Roll back by disabling the integration and preserving existing household data; do not silently restore revoked authority.

<!-- pdac:cite id="FR-TELEGRAM-PAIRING" digest="sha256:05f59ee070641d886da38399e14adb41e5b108ab5788f9725e63207b8e552a56" -->

<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56" -->
<!-- pdac-drift ids="BR-TELEGRAM-CLOSED-AUDIENCE" summary="This delivered change follows the earlier Telegram contract; CHG-PLATFORM-CONSOLIDATION changed it, and the drift markers in openspec/specs/telegram/spec.md list the differences" -->
