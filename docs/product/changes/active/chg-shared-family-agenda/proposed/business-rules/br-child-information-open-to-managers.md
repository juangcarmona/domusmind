---
id: BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
type: business-rule
title: "Household managers can read child information subject to calendar disclosure"
status: draft
applies-to:
  - BC-FAMILY
uses-terms:
  - TERM-MANAGER
  - TERM-MEMBER-ROLE
---

## Rule

Household managers can read everything that belongs to a member with the Child role: Plans, private lists, external calendar entries, documents, conversations with the agents, personal agents and what those agents remember. Calendar entries are subject to the same reduced-detail representation for managers as for other household members. Other than that calendar disclosure rule, no setting of the child can prevent this access. The product MUST tell the child, in words a child understands, before their first use, and keep it visible.

This is permission to read. A manager does not write, confirm or undo in the child's name through it, and it does not publish anything: what is private to a child still stays out of the family group and away from other members who are not managers. The current family-group conversation rule shows their external entries to others as busy time (BR-CALENDAR-SHARED-EXTERNAL-ENTRIES). A conversation between adults only is never covered.

It ends when the member no longer has the Child role. It never applies to an adult. Changing an adult's role to Child does not open what that person kept private before, and the product tells them.

## Rationale

The owner decided on 23 December 2026 that minors depend on their parents and that a family product should not help hide things from them. Telling the child keeps it honest.

## Examples

- Luis, a manager, asks in Chats whom his daughter is meeting on Saturday. The agents answer from her Plans.
- A teenager keeps a private gift list. Her parents can open it. Her brother cannot, and the group never shows it.

## Exceptions

Reduced-detail external calendar events are disclosed to managers at the same detail as to other household members, including events shown as Busy while provider privacy is unknown.
