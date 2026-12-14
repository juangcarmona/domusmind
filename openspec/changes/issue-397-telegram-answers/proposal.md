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

<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:cd117a6242ad1a1c679070396eb8caa114765cb54786ffeae0681212f8f0d64c" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:ce06f74ab85e07fd4d579e98cdba1e79c91bd5f58ddea665b2217622547cae3b" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:8de73508423e3872f1d1d09e585e5057b1e90ce9acf1a53fd953d4c7837150a4" -->
<!-- pdac:cite id="BR-LISTS-PRIVATE-LIST" digest="sha256:27f8133a3b62fe78be068c439804784048af6cb561af6fc59443a1170b51b904" -->
