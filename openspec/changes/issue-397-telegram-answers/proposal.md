# Proposal

<!-- pdac-scope: cited -->

## Why

The accepted Telegram channel needs useful authorized Spanish answers, explicit expiring read permissions and honest producer attribution. Ingress alone cannot answer, and the saved inference provider is currently unavailable.

## What Changes

- Add manager-issued capability/resource-limited grants with explicit IANA read timezone, 1–30-day expiry, provider/Telegram retention disclosures and terminal revocation.
- Build typed group-safe Agenda, Tasks, Lists and Areas projections. Add explicit owning-source List visibility, backfilled Shared from the accepted default and verified creation semantics; exclude Private/unknown before projection.
- Select direct typed reads up front for clear supported questions. Use the existing history-free assistant route only when inference is explicitly authorized, with route-fingerprint enforcement before provider dispatch and effective attribution.
- Correct the existing malformed assistant strict schema through an actual outgoing-wire RED/GREEN regression.
- Produce once, persist immutable protected results and claim each plain-text send durably. Bound Unicode parts and close ambiguous delivery without automatic interactive retry.
- Keep action requests as authenticated Inbox capture instructions, with no automatic copying, staging or domain writes.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

No product requirement changes. Implements the existing [Telegram specification](../../specs/telegram/spec.md) and expands its direct-read verification scenario under the existing read/attribution requirements.

## Impact

Chats application slices, integration controls/contracts, existing assistant schema/router, a minimal Lists visibility guard and additive EF migration. Settings UI is #399; proactive job production/retry policy is #398. No private-list workflow, new Herd API, borrowed human session or saved-route replacement is introduced.

<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:c9e72642082bbad88916f74729a244a8980181b74d37f34f18af1b0ad3d989cb" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:95e93fa6941b7360e9d9d7232f54cddd44476d10f0768067aaed58b5a406de73" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba" -->
<!-- pdac:cite id="BR-LISTS-PRIVATE-LIST" digest="sha256:3abb807bc880d14d6be3facf80712c5e4502a54cab913298a4b7d4a18020505b" -->
<!-- pdac-drift ids="BR-TELEGRAM-CLOSED-AUDIENCE, FR-TELEGRAM-REPLY, QR-TELEGRAM-PRIVACY, BR-LISTS-PRIVATE-LIST" summary="This delivered change follows the earlier Telegram contract; CHG-PLATFORM-CONSOLIDATION and CHG-PLATFORM-AGENTS-AND-OPERATIONS changed it, and the drift markers in openspec/specs/telegram/spec.md list the differences" -->
