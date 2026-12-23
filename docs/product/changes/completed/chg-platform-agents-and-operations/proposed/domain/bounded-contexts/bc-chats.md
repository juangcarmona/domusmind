---
id: BC-CHATS
type: bounded-context
title: "Conversations with DomusMind (Chats)"
status: active
---

## Responsibility

Chats owns conversations with DomusMind and its agents, in Telegram and in the web app, and what the bot says first: reminders, notices and publications. All conversations use the same rules for answers and changes, unless an accepted rule limits something to one place.

## Language

The **family group** is the one Telegram conversation that a manager pairs for the whole family. Members can have other **Telegram conversations** with the bot. A **thread** is a member's private conversation in the web app. There is one bot, DomusMind, and Owl speaks for all the family agents. A personal agent speaks only to its owner.

A **request** starts with a real mention of the bot, or with any message when only one person is in the conversation. A small reversible change is applied at once with **Undo**; any other change becomes a **family action offer** that the member confirms with one button. The **family action policy** is a manager's consent to named kinds of change. The **current list** is the shopping list a member last used in that conversation.

**History** is what members asked and what DomusMind answered. **Recent messages** are the last 100 messages of a Telegram conversation, which an agent may open when it lacks context.

## Boundaries

- Chats owns the request, the offer and the member's decision. The area that owns the record validates, applies and keeps the change.
- Each conversation is separate. An answer uses only what everyone in it may read, and nothing from one conversation reaches another, except remembered facts, as BR-REMEMBERED-FACTS allows.
- Every person in a Telegram conversation must be a known, linked member of the household. The bot is a separate integration identity, never an invented Member. An unknown person or changed destination pauses answers, changes and messages.
- A person decides only their own request, or a proposal that an agent made to them. An adult may also give a standing permission. Reminders, notices and publications never change household records.
- Quiet hours apply to whatever DomusMind starts, not to its answers.
- Retention follows BR-CHAT-MEMBER-ACCESS, BR-RECENT-MESSAGES and QR-TELEGRAM-PRIVACY; delivery follows BR-TELEGRAM-DELIVERY.
- Chats is not messaging between people or personal note-taking.

## External Relationships

- Household and Members supplies household membership, identity and quiet hours.
- Calendar says when reminders are due. Chats publishes them.
- Lists and Calendar apply the changes members ask for, under their own rules.
- Other household contexts provide information, subject to what everyone in the conversation may read.
- Knowledge and memory keeps remembered facts and says whom each one is for.
- Specialist agents interpret requests, compose answers and propose. They hold no household authority.
- The configured Assistant Provider Target route supplies language capabilities and receives only authorized context.
