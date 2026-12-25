# Proposal

<!-- pdac-scope: cited -->

## Why

Issue #452 built work triggers with a publication sink whose default reports "no channel", so a published result reached nobody. The owner decided on 25 December 2026 (CHG-OWNER-DECISIONS-TELEGRAM-AND-HOME, then CHG-NOTICES-THREAD-AND-OPERATOR-RESULTS) where the result of an operator-only job goes: to the member who created the trigger, in that member's Notices thread in Chats, written by the agent that ran the job; for now not to Telegram. This change delivers it.

<!-- pdac:cite id="BR-TRIGGER-IS-NOT-PUBLICATION" digest="sha256:d7a4bcf25e48bd66612f2a9be8792ece17af7be6da1280416325ef25bf1eae40" -->

<!-- pdac:cite id="TERM-NOTICES-THREAD" digest="sha256:1531980986198030cbda41959514e90b6f798c9156bd27f997e15ddaf6187030" -->

## What changes

- Chats gets the Notices thread: one per member, created by DomusMind the first time something is published to that member, with the member as its only participant. A notice is an assistant-kind message that names its agent and answers no member message. The "at least two members" rule stays for threads a member creates.
- `IChatPublications` in `DomusMind.Modules.Chats.Contracts` is the only way another module writes a notice. It is idempotent on the delivery key (the thread and message identifiers are derived, so the primary key is the once-only rule). Chats keeps its own tables.
- `IPublicationSink` now carries a `PublicationAudience` (the recipient and the agent name). The default sink fans out to `IPublicationChannel` implementations; the internal chat is the first. A Telegram channel can be added later by registering one, without touching the publication use case.
- The audience of an operator-only job is the member who created the trigger. A later owner or the operator who presses Publish does not change it.
- Chats migration `AddNoticeAgentName` adds nullable `chat_messages.agent_name`.

## Not changed

- Telegram delivery of operator-only results: private Telegram conversations cannot yet be linked to one person (section 11, "Other private Telegram conversations"). The owner decided it waits for that separate task.
- Family and personal-agent publications: a trigger has no family audience and no personal agent yet, so only the operator-only audience exists.
- No web screen for Notices: Chats is a read-only archive on screen and the thread is reachable through the existing Chats API.

## Capabilities

### Modified Capabilities

- `work-triggers`
- `chats`
