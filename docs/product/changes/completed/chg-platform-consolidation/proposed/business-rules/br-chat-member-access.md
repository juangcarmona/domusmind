---
id: BR-CHAT-MEMBER-ACCESS
type: business-rule
title: "A conversation is read only by the people in it"
status: active
uses-terms:
  - TERM-CHAT-THREAD
  - TERM-CHAT-MESSAGE
---

## Rule

**Who can read a conversation**

- A thread in Chats belongs to one member. Nobody can be added to it. Only that member can write in it.
- The history of a Telegram conversation can be read in Chats by the members who are in it, from the moment they joined. Nobody can write in it from there.
- Nobody else can read a conversation, including household managers, with one exception: household managers can read a conversation in which a member with the Child role takes part, from the moment that child joined (BR-CHILD-INFORMATION-OPEN-TO-MANAGERS). The product MUST tell everyone in it at that moment, before anything more is kept, and keep it visible. A manager reads only; they cannot write, act or undo in someone's name.
- A member who loses access to the household can no longer read any of its conversations.

**How long it is kept**

- History is what members asked DomusMind and what it answered. It is kept until it is deleted.
- An adult in the conversation can delete it. If only children are in it, a household manager can. A child cannot delete one.
- Deleting removes the history and the recent messages from DomusMind. Plans, lists and other records made from it stay. Telegram's own copy is not affected, and the product says so.

Earlier shared web threads and Inbox records MUST NOT be shown on any interface or used by any agent.

## Rationale

People need to know who can read what they ask. The owner wants conversations to be kept, and wants children's to be open to their parents.

## Examples

- Ana continues in Chats a conversation she started last week. Luis, a manager, cannot see that it exists.
- Two brothers, both children, have a group with the bot. The bot told them that their parents can read what they ask it.
- Gema deletes the couple's conversation. The Plans they made there stay in the Agenda.

## Exceptions

None.
