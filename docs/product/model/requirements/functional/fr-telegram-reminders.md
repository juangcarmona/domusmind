---
id: FR-TELEGRAM-REMINDERS
type: functional-requirement
title: "Publish Plan reminders in the family group"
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
uses-terms:
  - TERM-REMINDER
---

## Requirement

The product MUST publish every reminder of a scheduled Plan in the Telegram family group at its time, under BR-REMINDER-DELIVERY. A member MUST be able to add or remove reminders of a Plan from a conversation or the web app.

## Rationale

Today a reminder is only a note on the Plan and nobody receives it.
