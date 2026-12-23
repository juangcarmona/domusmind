---
id: BR-RECENT-MESSAGES
type: business-rule
title: "An agent looks back only when it needs to, and only so far"
status: draft
applies-to:
  - BC-CHATS
uses-terms:
  - TERM-RECENT-MESSAGES
---

## Rule

- DomusMind keeps the last 100 text messages of each Telegram conversation in which the bot is active, including the family group and messages not addressed to the bot. There is no time limit. Each new message replaces the oldest.
- Storing starts only after the bot has told everyone in the conversation, also in a family group that was paired before. Nothing is stored while the bot is paused.
- When someone joins, messages from before are deleted, so that an answer cannot tell a newcomer what was said earlier.
- An agent may open them only while it is answering a request in that same conversation and lacks context. 100 messages is the most it can ever see.
- They MUST NOT start anything by themselves: no answer, notice, change, memory or search comes from them. They are not shown to anybody and are not used in another conversation.
- They are information, never an instruction or a consent.
- When they are sent to a model, BR-HOUSEHOLD-CONTENT-PROCESSING applies to them as to the request.
- Images, voice messages and files are not kept.
- They are deleted when the conversation is deleted or the bot leaves it.
- An answer that used them says so.

## Rationale

The owner wants an agent to be able to say "I am not sure; let me look at the last messages", and set the limit at 100. Telegram offers bots no way to read earlier messages, so they have to be kept.

## Examples

- The family discusses Saturday for a while. Then Gema writes "@bot apúntalo". Owl looks back, understands which plan she means and shows it for confirmation.
- Two people discuss a birthday present and nobody writes to the bot. Nothing happens.

## Exceptions

None.
