---
id: ADR-0015
title: Keep one Telegram receiver and store conversations in DomusMind
status: Accepted
date: "2026-12-23"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0015: Keep one Telegram receiver and store conversations in DomusMind

Renumbered on 23 December 2026; formerly ADR-0025 (`docs/architecture/09-architecture-decisions/ADR-0025-keep-one-telegram-receiver-and-store-conversations.md`). Content unchanged.

Accepted by the owner on 23 December 2026 in [#464](https://github.com/juangcarmona/domusmind/pull/464). Supersedes archived [ADR-0014](archive/ADR-0014-own-telegram-polling-and-publications-in-domusmind.md).

## Context

Archived ADR-0014 predates the Telegram code and assumes one family group that only reads. On 23 December 2026 the owner approved household changes, other private conversations, kept history and the last 100 messages, and called archived ADR-0014 oversized and open to revision.

- **Still right, and built:** one receiver, checks on who is present, and no blind repetition of an uncertain send.
- **Already out of date:** read-only use, because the group creates lists and Plans after a confirmation; and no change in Herd, which now interprets family requests (archived [ADR-0022](archive/ADR-0022-interpret-family-requests-in-herd.md)).
- **Contradicts the accepted product:** an empty history.

## Decision

1. **One bot, one receiver.** DomusMind keeps the only Telegram receiver, inside its API process, with one stored position and lease.
2. **DomusMind decides; agents interpret.** DomusMind checks who asks and who is present before it reads, sends or changes anything. Agents receive only what one request needs. Changes use the normal commands of the area that owns the record, and a repeated message or tap has no second effect.
3. **Each conversation has its own people and checks.** One of them is the family group.
4. **DomusMind's database stores conversations.** History and recent messages are separate stores beside the other Telegram records. They are neither web Chats threads nor agent memory. Saving a message, removing the oldest and advancing the receiver's position are one transaction.
5. **Text waiting to be processed or sent stays temporary,** with its current short life and in-memory keys.

The product rules cited below own the limits, deletion and who can read.

## Alternatives considered

- **Keep no conversations.** Rejected by the owner. Telegram gives bots no way to read earlier messages.
- **Move reception or history to Herd.** The agents would hold private family text, and the bot would stop when they stop.
- **Reuse web Chats threads.** Each belongs to one member who writes in it. A Telegram conversation has several people and is read-only on the web.
- **Encrypt kept text with its own key.** It adds a key to manage and restore. #445 can decide it with document storage (B7).

## Consequences

- **Whoever can open the database or a backup can read the stored text.** That includes adults' private conversations and messages not addressed to the bot. The rule that managers cannot read an adult's conversation holds in the product, not against whoever runs the server.
- **A deleted conversation leaves the database at once, but each backup only when that backup expires.** The product must say so, and deletions need a record that outlives a restore. After any restore, recent messages are cleared before the bot answers.
- The database allows one group per household, and the receiver accepts only groups. Other conversations need a migration.
- Telegram guarantees member checks only when the bot is an administrator. Members must grant that in each new group; a conversation with one person does not need it.
- The first five slices of #440 need no stored conversation, so this record does not hold them up.

## References

- [Delivery and safety details](../08-crosscutting-concepts/telegram-safety-and-delivery.md)
- [Recovery after outages](archive/ADR-0020-revalidate-audience-after-a-bounded-receiver-restart.md) (archived ADR-0020), which stays compatible. Its operator option must become the normal behaviour, as the product now requires
- [Topics across turns](archive/ADR-0023-retain-owl-topics-across-telegram-turns.md) (archived ADR-0023), which still applies to topics as references. This record replaces its reason for not storing messages
- Telegram [getChatMember](https://core.telegram.org/bots/api#getchatmember) and [getUpdates](https://core.telegram.org/bots/api#getupdates)

<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56" -->
<!-- pdac:cite id="BR-TELEGRAM-CONVERSATIONS" digest="sha256:cc56bf450e1e43e6239b902091e3cf0ade20e9c14f66db0cb279cc594614cce5" -->
<!-- pdac:cite id="BR-RECENT-MESSAGES" digest="sha256:f39f0ea656865a66efd543d6918947fb7c9cd7de22940ab781cdc20184688ef7" -->
<!-- pdac:cite id="BR-CHAT-MEMBER-ACCESS" digest="sha256:df8c2e1717f2b8bfff34d56dd17fd6457390a5a94149635661183c6d2103cfae" -->
<!-- pdac:cite id="BR-TELEGRAM-DELIVERY" digest="sha256:cb8badd2dc86a2bd46c3ae3b7a51bf861f7cac7264fce8824f9edf5fa1934c9d" -->
<!-- pdac:cite id="BR-FAMILY-ACTION-CONFIRMATION" digest="sha256:e6bcf273fe53807fd6ab97358768b94204e2045b77a54464127459a7b64d1f1b" -->
