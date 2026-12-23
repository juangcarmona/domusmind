---
id: UC-TELEGRAM-START-CONVERSATION
type: use-case
title: "Open a conversation with the bot for some of the family"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors:
  - ACT-TELEGRAM-BOT
bounded-context: BC-CHATS
governed-by:
  - BR-TELEGRAM-CONVERSATIONS
  - BR-RECENT-MESSAGES
  - BR-CHAT-MEMBER-ACCESS
uses-terms:
  - TERM-TELEGRAM-CONVERSATION
---

## Goal

Work with DomusMind apart from the family group, alone or with the people the member chooses.

## Trigger

A linked member writes to the bot directly, or creates a private Telegram group and adds it.

## Preconditions

The household uses the bot. Everyone in the conversation is a linked member of it.

## Main Flow

1. The member creates the conversation in Telegram and adds the bot and the people.
2. The bot says what it keeps, who can read it and what each person has to do.
3. Each person presses a button once so that the bot knows who they are.
4. When everyone is known, the bot says that it is ready and which agents take part.
5. The members ask and decide there as in the family group.

## Alternative Flows

- Only one person: the bot is ready as soon as they are known, and needs no mention.
- The members want fewer agents: they choose which ones take part.
- Someone joins later: the bot stops until that person is known.

## Failure Conditions

- Someone is not in the household, or does not identify themselves: the bot stays silent about the household and says that it is waiting.
- Another bot is in the group: the bot does not start.

## Postconditions

The conversation works for exactly the people in it. A manager did not have to set it up, and can see that it exists only if a child takes part.
