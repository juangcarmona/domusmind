---
id: TERM-NOTICES-THREAD
type: domain-term
title: Notices thread
status: draft
defined-in: BC-CHATS
synonyms: []
uses-terms:
  - TERM-CHAT-THREAD
  - TERM-ASSISTANT-RESPONSE
  - TERM-WORK-TRIGGER
---

## Definition

The one private Chat thread that DomusMind keeps for each household member, where the agent that ran a job writes a result that a person chose to publish and that is meant only for that member.

## Distinguish From

- A thread the member starts: nobody asked a question here, and the member does not need to write for a result to appear.
- The Telegram family group: results meant for the whole family go there, not here.
- A household timeline: that is a projection of dated records, not a thread.

## Usage

DomusMind creates it by itself the first time something is published to the member, so nobody sets it up. Only that member can read it (BR-CHAT-MEMBER-ACCESS). A result in it names the agent that ran the job. The result of an operator-only job goes to the Notices thread of the member who created the trigger.
