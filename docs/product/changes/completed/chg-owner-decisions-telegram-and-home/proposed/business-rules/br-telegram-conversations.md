---
id: BR-TELEGRAM-CONVERSATIONS
type: business-rule
title: "Each Telegram conversation has its own people and its own limits"
status: draft
applies-to:
  - BC-CHATS
uses-terms:
  - TERM-TELEGRAM-CONVERSATION
  - TERM-TELEGRAM-FAMILY-GROUP
---

## Rule

- Any linked member may open a Telegram conversation with the bot or add it to a private group. The bot does nothing there until every person has shown that they are a linked member of that same household and the number of people matches. It explains this without giving household information.
- When it joins, the bot MUST say what DomusMind keeps, who can read it and that Telegram keeps its own copy. If a child takes part, it MUST also say that household managers can read the history.
- An answer may use only what every person in the conversation may read. That includes a member's own personal calendars when that member asks there about their own day (BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY). What was asked, answered or recently said in one conversation MUST NOT be used or mentioned in another. Facts that the family group told an agent to remember are for the whole family and may be used in any of them. What a member said alone follows them only to their other conversations alone with DomusMind (BR-REMEMBERED-FACTS).
- Changes follow the same rules as in the family group. A Plan or list changed from a private conversation is still visible where it always is, and the bot says so when it creates a Plan from one.
- The bot understands and answers in the household's primary language, the household setting that managers keep in Settings. It does not depend on fixed phrases in one language: the same request is understood however a member words it in that language.
- The members choose which family agents take part. All of them do unless they choose otherwise.
- If anyone joins or leaves, or an unknown person or another bot appears, the bot stops until it has checked everyone again.
- Reminders, notices and publications go to the family group, not to other conversations. A personal agent writes only to its owner, in private.
- A security device can be used only from the web app, whatever the conversation.

## Rationale

On 23 December 2026 the owner asked for conversations with the bot for only the parents, or two brothers, that work like the family group but only for the people in them. On 25 December 2026 the owner decided that answers in Telegram, home questions included, work in the household's language.

## Examples

- Juan and Gema ask in their own conversation what a contract says that only they may read. The bot answers there. In the family group it would not mention it.
- A cousin is added to the brothers' group. The bot stops answering.

## Exceptions

The family group keeps its own pairing by a manager (BR-TELEGRAM-CLOSED-AUDIENCE).
