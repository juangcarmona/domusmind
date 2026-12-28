---
id: SB-TELEGRAM-GROUP-READ
type: structured-behaviour
title: "A mention in the middle receives an audience-safe Agenda answer"
status: active
illustrates:
  - UC-TELEGRAM-ASK
  - BR-TELEGRAM-CLOSED-AUDIENCE
given:
  - The private family group is paired and its complete current audience consists of verified authorized people of one household and the paired bot
  - The sender is individually bound and current integration grants permit a group-shareable household Agenda read
when: The person posts an original text question with an actual mention of the paired bot in the middle of the message
then:
  - The bot answers in that same group from authorized group-shareable Agenda results
  - The answer identifies the requester and effective producer
  - Personal calendars of other members appear only as busy time, and other private information is excluded
  - No household record changes
  - The question and the answer are kept in the history of the family group
uses-terms:
  - TERM-TELEGRAM-GROUP-ANSWER
---
## Intent

Mention position does not change eligibility; whole-audience permission still bounds the answer.

## Boundaries

This does not authorize wider reads under a restricted child-agenda grant or guarantee that every recipient read the result.
