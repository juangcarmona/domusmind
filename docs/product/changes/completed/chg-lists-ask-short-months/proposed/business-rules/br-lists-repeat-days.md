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
- When a day does not come in every month or year, such as 31, the product MUST ask the person whether to use the last day of the month or only that day. With the first answer, the item appears on the last day of each month. With the second, it does not appear when the day does not come. The product MUST NOT decide it by itself.
- A new repeat is not saved until the person answers. An item that already repeated keeps the last day of the shorter months until a person answers.
- Changing another part of the item does not move its repeat. Setting a different repeat starts it again.
- Every view of the Agenda, and every answer about it, MUST show the same days.

## Rationale

A monthly item that appears every day is noise, and the family stops looking. The owner chose the day on which the repeat was set because it needs no more questions. The owner decided on 29 December 2026 that the product asks about the short months, as it does for routines, because moving an item without asking is a risk.

## Examples

- "Pay the rent" is due on 10 March and repeats every month. It appears on 10 March, 10 April and 10 May.
- "Change the water filter" gets a monthly repeat on 29 December, without a due date. It appears on 29 January.
- "Send the invoice" is due on 31 January and repeats on the last day of the month. It appears on 28 February and on 31 March.
- "Count the stock" is due on 31 January and repeats only on day 31. It appears on 31 March, and not in February.
- A yearly item of 29 February appears on 28 February in a year without that day, or not at all, as the person answered.

## Exceptions

None.
