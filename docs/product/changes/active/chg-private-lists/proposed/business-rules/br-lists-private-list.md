---
id: BR-LISTS-PRIVATE-LIST
type: business-rule
title: "A list can optionally be private to one person"
status: active
applies-to:
  - BC-LISTS
uses-terms:
  - TERM-LIST
  - TERM-LIST-ITEM
  - TERM-AGENDA
provenance:
  source: "docs/_legacy/00_product/surfaces/lists.md (Purpose: shared by default, optionally private); interview: product owner decision Q-0027 (E-0158)"
  confidence: "medium"
  recovered-from: "interview"
---

## Rule

Lists are shared with the household by default. Existing lists remain shared when private lists become available. Each person may choose a private list at creation or make a list they created private later, and share it with the household again. Only that person controls this visibility choice. Making a list private changes its audience, not its household ownership or its items. Existing lifecycle and action permissions still apply.

Privacy applies to the whole list and its items on every read and write, checked on the server against the current person and visibility. It covers browsing active and archived lists, direct detail access, lookup through a linked Plan or Area, names, counts, cues, Agenda entries, web updates, Telegram answers and notices, and agent reads and actions. Knowing an identifier or being able to open the linked Plan or Area gives no list access. A person without access receives no private list content or metadata and cannot change the list or its items, including timing, checks, order, archive, restore, deletion or visibility.

Items of a private list that qualify for Agenda projection appear only in its creator's Member Agenda, never in Household scope, another person's Agenda or household counts. Privacy changes govern subsequent reads, writes and disclosures, including pending agent answers and notices; earlier shared copies cannot be recalled. Sharing again restores the ordinary shared-list audience and Agenda placement.

Agents follow BR-AGENT-WORK-IS-GRANTED and BR-MEMORY-IS-NOT-AUTHORITY. Telegram follows BR-TELEGRAM-CLOSED-AUDIENCE: a requester's private access never permits disclosure to other recipients. Privacy grants no agent capability or delivery channel.

## Rationale

A family can keep most lists together while each person keeps personal notes without accidental disclosure through another screen or an assistant.

## Examples

- Mira makes her gift list private. Noel cannot open it through its old link, see its count on a linked Plan, or change an item using its identifier.
- Mira shares that same list again; it becomes visible under the ordinary shared-list rules.

## Exceptions

BR-CHILD-INFORMATION-OPEN-TO-MANAGERS governs manager access to a child's private list, the explanation to the child and the end of that access. That read permission does not allow writing as the child or sharing with the family group. A manager may inspect the child's list; its dated items still belong only in the child's Member Agenda.
