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

<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:cd117a6242ad1a1c679070396eb8caa114765cb54786ffeae0681212f8f0d64c" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:ce06f74ab85e07fd4d579e98cdba1e79c91bd5f58ddea665b2217622547cae3b" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:8de73508423e3872f1d1d09e585e5057b1e90ce9acf1a53fd953d4c7837150a4" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:ce06f74ab85e07fd4d579e98cdba1e79c91bd5f58ddea665b2217622547cae3b" -->
<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:cd117a6242ad1a1c679070396eb8caa114765cb54786ffeae0681212f8f0d64c" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:ce06f74ab85e07fd4d579e98cdba1e79c91bd5f58ddea665b2217622547cae3b" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:8de73508423e3872f1d1d09e585e5057b1e90ce9acf1a53fd953d4c7837150a4" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:ce06f74ab85e07fd4d579e98cdba1e79c91bd5f58ddea665b2217622547cae3b" -->
