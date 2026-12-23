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

<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:1896e22e47e89942cdc5b473b01deb9bce3d631d95ce3aacf02b887dcaecec4a" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:792405688b47f382193868dbf1a94e9fae1fdbf976ced6539087968c6bc65334" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:d7255dbf9bc7be54e4a30cebb935eb7c0b8176afefb905d00d9dc55c7e20e944" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:792405688b47f382193868dbf1a94e9fae1fdbf976ced6539087968c6bc65334" -->
<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:1896e22e47e89942cdc5b473b01deb9bce3d631d95ce3aacf02b887dcaecec4a" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:792405688b47f382193868dbf1a94e9fae1fdbf976ced6539087968c6bc65334" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:d7255dbf9bc7be54e4a30cebb935eb7c0b8176afefb905d00d9dc55c7e20e944" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:792405688b47f382193868dbf1a94e9fae1fdbf976ced6539087968c6bc65334" -->
<!-- pdac-drift ids="BR-TELEGRAM-CLOSED-AUDIENCE, FR-TELEGRAM-REPLY, QR-TELEGRAM-PRIVACY" summary="This delivered change follows the earlier Telegram contract; CHG-PLATFORM-CONSOLIDATION changed it, and the drift markers in openspec/specs/telegram/spec.md list the differences" -->
