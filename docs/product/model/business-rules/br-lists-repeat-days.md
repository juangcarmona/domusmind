---
id: BR-LISTS-REPEAT-DAYS
type: business-rule
title: "A repeated item appears only on its own days"
status: active
uses-terms:
  - TERM-ITEM-REPEAT-RULE
  - TERM-ITEM-TEMPORAL-FIELDS
---

## Rule

- The repeat of a list item starts on its due date. Without a due date, it starts on the day on which the repeat was set, in the household's time zone.
- The item MUST NOT appear in the Agenda through its repeat before that day.
- An item that repeats every month appears on the same day of each month, and one that repeats every year on the same date of each year.
- When a month does not have that day, the item appears on the last day of the month. The next months keep the original day.
- Changing another part of the item does not move its repeat. Setting a different repeat starts it again.
- Every view of the Agenda, and every answer about it, MUST show the same days.

## Rationale

A monthly item that appears every day is noise, and the family stops looking. The owner chose the day on which the repeat was set because it needs no more questions, and the last day of the month because Household Assets already works in this way.

## Examples

- "Pay the rent" is due on 10 March and repeats every month. It appears on 10 March, 10 April and 10 May.
- "Change the water filter" gets a monthly repeat on 29 December, without a due date. It appears on 29 January.
- "Send the invoice" is due on 31 January and repeats every month. It appears on 28 February and on 31 March.
- A yearly item of 29 February appears on 28 February in a year without that day.

## Exceptions

None.
