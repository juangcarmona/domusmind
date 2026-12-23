# Proposal

<!-- pdac-scope: cited -->

## Why

The accepted Telegram contract requires a verified, closed household audience before household data can be disclosed. The accepted architecture defines the pairing boundary, but the application does not yet implement it.

## What Changes

- Add authenticated management of draft group pairings and self-confirmed numeric identity bindings, with revocation and redacted health.
- Store only challenge hashes and consume proofs atomically; accept group observations through a typed internal seam, not a public sender-assertion endpoint.
- Combine manager roster attestation with current membership and stream evidence, failing closed when evidence is missing or changes.
- Keep pairing independent of read grants, jobs, continuous polling and production sends.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None. The existing [telegram specification](../../specs/telegram/spec.md) already specifies this behavior; this change implements its pairing requirement without modifying it.

## Impact

Application, Contracts, API, Infrastructure and additive PostgreSQL persistence are affected. Future ingress and delivery work must reevaluate current pairing and binding revisions; this slice does not enable them.

<!-- pdac:cite id="FR-TELEGRAM-PAIRING" digest="sha256:05f59ee070641d886da38399e14adb41e5b108ab5788f9725e63207b8e552a56" -->

<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56" -->
<!-- pdac-drift ids="BR-TELEGRAM-CLOSED-AUDIENCE" summary="This delivered change follows the earlier Telegram contract; CHG-PLATFORM-CONSOLIDATION changed it, and the drift markers in openspec/specs/telegram/spec.md list the differences" -->
