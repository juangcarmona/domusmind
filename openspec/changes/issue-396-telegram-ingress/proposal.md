# Proposal

<!-- pdac-scope: cited -->

## Why

The accepted private-group Telegram behavior needs a sole receiver that recognizes explicit mentions and leaves ordinary conversation unrecorded. Pairing alone supplies no polling continuity.

## What Changes

- Add a PostgreSQL-fenced single Bot API long poller, explicit membership subscriptions, persisted cursor/time floor and redacted conflict handling.
- Classify original text using actual mention entities and UTF-16 offsets; discard unsupported and ordinary bodies before source queries or storage.
- Consume identity controls atomically with checkpointing. Admit useful invocations only against current binding, complete audience and an explicit unexpired scoped read grant.
- Protect admitted transient text with process-local authenticated-encryption keys; retain no raw update/history and fail interrupted production closed across restart.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None. Implements the existing [Telegram specification](../../specs/telegram/spec.md).

## Impact

Chats integration application policy, infrastructure polling/EF persistence and bounded retention. Grant management and answer production remain #397; no inference or sending is enabled by this slice alone.

<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:a294f22e55a20d7123ebccca3279342b8b4cf8c35bc3307a1389038b1a1b7304" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:a294f22e55a20d7123ebccca3279342b8b4cf8c35bc3307a1389038b1a1b7304" -->
<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:a294f22e55a20d7123ebccca3279342b8b4cf8c35bc3307a1389038b1a1b7304" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:a294f22e55a20d7123ebccca3279342b8b4cf8c35bc3307a1389038b1a1b7304" -->
<!-- pdac-drift ids="BR-TELEGRAM-CLOSED-AUDIENCE, FR-TELEGRAM-REPLY, QR-TELEGRAM-PRIVACY" summary="This delivered change follows the earlier Telegram contract; CHG-PLATFORM-CONSOLIDATION and CHG-PLATFORM-AGENTS-AND-OPERATIONS changed it, and the drift markers in openspec/specs/telegram/spec.md list the differences" -->
