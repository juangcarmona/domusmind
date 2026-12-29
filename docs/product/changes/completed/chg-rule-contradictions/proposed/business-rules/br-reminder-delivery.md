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
- When someone sets a reminder that falls in quiet hours, the product says so, and says when it will be sent. It asks an adult whether to send it at its own time anyway, and offers a child another time. This question answers the person's own request; it is not an agent proposing an exception.
- Unless an adult chose its own time, a reminder that falls in quiet hours is sent when they end. If its Plan starts before they end, or within the hour after, it is sent just before they start instead (BR-QUIET-HOURS).
- Each reminder is published once. If it could not be sent on time, it is sent late, and says so, only while the Plan has not started.
- For now all reminders go to the family group, also when the Plan was created in another conversation.

## Rationale

A reminder that tells nobody is only a note. The owner chose the family group for all of them for now, and expects to improve this later. The owner would rather see a reminder first thing in the morning than miss it. One for a Plan that starts early would arrive too late to help, so it goes the evening before.

## Examples

- "Recordatorio: mañana a las 17:00, dentista. Vera y Gema."
- The Plan for a trip starts at 07:00 and its reminder falls at 06:00. The bot asks, Juan says yes, and it is sent at 06:00.
- The dentist is at 10:00 and the reminder falls at 07:00. It is sent at 08:00.
- A train leaves at 07:30 and the reminder falls at 06:30. Nobody asked for that hour, so it is sent just before 22:00 the evening before.

## Exceptions

None.
