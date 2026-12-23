---
id: BR-REMINDER-DELIVERY
type: business-rule
title: "The bot publishes reminders in the family group"
status: draft
applies-to:
  - BC-CHATS
  - BC-CALENDAR
uses-terms:
  - TERM-REMINDER
  - TERM-QUIET-HOURS
  - TERM-TELEGRAM-FAMILY-GROUP
---

## Rule

- At the time of each Plan reminder, the bot MUST publish it in the family group with the Plan, when it starts and who takes part.
- A reminder follows its Plan: if the Plan moves, so does the reminder. A cancelled Plan has none.
- When someone sets a reminder that falls in quiet hours, the product says so. It asks an adult whether to send it at that time anyway, and offers a child another time. This question answers the person's own request; it is not an agent proposing an exception. A reminder that later falls in quiet hours for any other reason is sent just before they start.
- Each reminder is published once. If it could not be sent on time, it is sent late, and says so, only while the Plan has not started.
- For now all reminders go to the family group, also when the Plan was created in another conversation.

## Rationale

A reminder that tells nobody is only a note. The owner chose the family group for all of them for now, and expects to improve this later.

## Examples

- "Recordatorio: mañana a las 17:00, dentista. Vera y Gema."
- The Plan for a trip starts at 07:00 and its reminder falls at 06:00. The bot asks, Juan says yes, and it is sent at 06:00.

## Exceptions

None.
