---
id: FR-TELEGRAM-REMINDERS
type: functional-requirement
title: "Publish Plan and routine reminders in the family group"
status: draft
derived-from:
  - UC-TELEGRAM-REMIND
  - BR-REMINDER-DELIVERY
verification:
  - scenario-ref: SB-REMINDER-PUBLISHED
  - scenario: "A Plan moves one hour; its reminder moves too."
  - scenario: "A Plan is cancelled; no reminder is published."
  - scenario: "Someone sets a reminder for 06:00; the bot asks whether to send it in quiet hours, and it does so only after Yes."
  - scenario: "DomusMind was down at the reminder time and returns before the Plan starts; the reminder is sent once and says that it is late."
  - scenario: "The Plan was created in the parents' conversation; the reminder appears in the family group."
  - scenario: "A reminder falls at 07:00 for a Plan at 10:00; it is sent at 08:00, when quiet hours end, and does not say that it is late."
  - scenario: "A reminder falls at 07:00 for a Plan at 08:30; it is sent just before quiet hours start the evening before."
  - scenario: "A lesson starts at 10:00. Its 07:00 reminder reaches the family group at 08:00 when quiet hours end."
  - scenario: "Leo sets a 07:00 reminder for an untimed routine with quiet hours from 22:00 to 08:00. It is sent just before 22:00 the previous evening."
uses-terms:
  - TERM-REMINDER
---

## Requirement

The product MUST publish every reminder of a scheduled Plan or routine occurrence in the Telegram family group at its time, under BR-REMINDER-DELIVERY. A member MUST be able to add or remove reminders of a Plan from a conversation or the web app.

## Rationale

A reminder helps the family only if it reaches them in time.
