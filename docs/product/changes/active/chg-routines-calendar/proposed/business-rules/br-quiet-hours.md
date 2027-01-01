---
id: BR-QUIET-HOURS
type: business-rule
title: "DomusMind starts no message in quiet hours unless someone asked for it"
status: draft
applies-to:
  - BC-CHATS
  - BC-FAMILY
uses-terms:
  - TERM-QUIET-HOURS
---

## Rule

- Quiet hours are one setting for the household, in its time zone. They are 22:00 to 08:00 until a manager changes them, in Settings or by asking an agent and confirming.
- During quiet hours DomusMind starts no reminder, notice or publication, and tells nobody that a Plan of theirs changed. It still answers.
- What happens to a message that falls in quiet hours depends on its kind:
  - A notice, or telling someone that a Plan of theirs changed, waits until they end.
  - A publication waits until they end and is prepared then (BR-TELEGRAM-JOB-POLICY).
  - A reminder waits until they end. If that would be too late for the activity, it is sent just before they start (BR-REMINDER-DELIVERY).
- An adult may ask for an exception for one occasion, by naming it and confirming once. The exception ends with that occasion.
- An agent MUST NOT make or propose its own exception.

## Rationale

The owner asked for quiet hours to be a DomusMind setting that an agent can change and make exceptions to, such as a call at 06:00 on the day of a trip. Until now each publication had its own.

The owner prefers a message that arrives in the morning to one that is lost. The only message sent early is a reminder that would be useless in the morning.

## Examples

- "Owl, aunque mañana sea hora tranquila, avísanos a las 6, que nos vamos de viaje." Owl shows the exception and Leo confirms.
- At 23:00 Mira moves a Plan of Leo's. The family group is told after 08:00.
- A manager moves the start of quiet hours to 21:00. The summary scheduled for 21:30 is sent at 08:00, with the information of that moment.

## Exceptions

None.
