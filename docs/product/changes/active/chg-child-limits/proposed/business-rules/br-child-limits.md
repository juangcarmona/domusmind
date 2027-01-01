---
id: BR-CHILD-LIMITS
type: business-rule
title: Children can help with shared work and remove only what they created
status: draft
applies-to:
  - BC-LISTS
  - BC-TASKS
  - BC-RESPONSIBILITIES
uses-terms:
  - TERM-MEMBER-ROLE
  - TERM-LIST
  - TERM-LIST-ITEM
  - TERM-TASK
  - TERM-ROUTINE
  - TERM-AREA
---

## Rule

A child MAY create a list, task, routine or Area, add items to an active list, check or uncheck its items and complete a pending task. They can add, check, uncheck and complete work even when someone else created the list, item or task. The usual access and state rules apply.

For a child to delete a list, remove an item, cancel a pending task or delete a routine, they MUST have created the specific entry in question. The server MUST check the acting member against the original creator before making the change, including requests through a conversation. It MUST refuse a mismatch without changing anything.

For each new list, item, task and routine a member creates, the product MUST remember that member separately. Editing, checking or assigning work never changes its creator. When a child creates a task from an Area, the child is its creator even if the form suggests the Area’s Owner as the assignee.

## Rationale

Checking off the bread tells everyone it was bought. Removing it leaves the family with no record that they needed it.

## Examples

- Inez adds pears to a list her brother Leon created. She can remove the pears. Leon can check them off but cannot remove them.
- Leon creates a task for Inez in the Garden Area. Inez can finish it. While it is pending, Leon can cancel it and Inez cannot, even if she owns Garden.
- Inez creates a routine for both children. She can delete it. Leon cannot.

## Exceptions

The treatment of older entries with no known creator and lists with items from several people awaits a decision in CHG-CHILD-LIMITS.
