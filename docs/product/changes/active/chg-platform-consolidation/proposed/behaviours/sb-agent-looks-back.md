---
id: SB-AGENT-LOOKS-BACK
type: structured-behaviour
title: "Owl looks back to understand 'apúntalo'"
status: draft
illustrates:
  - UC-TELEGRAM-ASK
  - BR-RECENT-MESSAGES
given:
  - The family has just agreed in the group to have lunch with the grandparents on Saturday at 14:00
  - Nobody had written to the bot
when: Gema writes "@bot apúntalo"
then:
  - Owl opens the recent messages of that group
  - It shows a Plan for Saturday at 14:00 and says that it used the recent messages
  - Nothing is created until Gema confirms
uses-terms:
  - TERM-RECENT-MESSAGES
---

## Intent

Save people from repeating what they have just said.

## Boundaries

Owl cannot see more than the last 100 messages.
