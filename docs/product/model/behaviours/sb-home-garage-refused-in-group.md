---
id: SB-HOME-GARAGE-REFUSED-IN-GROUP
type: structured-behaviour
title: "The garage cannot be opened from the group"
status: draft
illustrates:
  - UC-CONTROL-HOME-DEVICE
  - BR-HOME-ACCESS
given:
  - Ana is an adult member of the verified group
when: Ana asks the bot in the group to open the garage
then:
  - The garage does not move
  - The bot says that an adult can do it from Chats
uses-terms:
  - TERM-SECURITY-DEVICE
---

## Intent

Keep access to the home behind a signed-in session.

## Boundaries

She can make the same request in Chats and confirm it there.
