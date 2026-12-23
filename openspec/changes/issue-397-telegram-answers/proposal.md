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

<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:1896e22e47e89942cdc5b473b01deb9bce3d631d95ce3aacf02b887dcaecec4a" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:792405688b47f382193868dbf1a94e9fae1fdbf976ced6539087968c6bc65334" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:d7255dbf9bc7be54e4a30cebb935eb7c0b8176afefb905d00d9dc55c7e20e944" -->
<!-- pdac:cite id="BR-LISTS-PRIVATE-LIST" digest="sha256:3abb807bc880d14d6be3facf80712c5e4502a54cab913298a4b7d4a18020505b" -->
<!-- pdac-drift ids="BR-TELEGRAM-CLOSED-AUDIENCE, FR-TELEGRAM-REPLY, QR-TELEGRAM-PRIVACY, BR-LISTS-PRIVATE-LIST" summary="This delivered change follows the earlier Telegram contract; CHG-PLATFORM-CONSOLIDATION changed it, and the drift markers in openspec/specs/telegram/spec.md list the differences" -->
