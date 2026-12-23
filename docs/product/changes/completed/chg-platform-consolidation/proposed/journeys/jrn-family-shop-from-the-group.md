---
id: JRN-FAMILY-SHOP-FROM-THE-GROUP
type: journey
title: "Do the family shopping from the group chat"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
steps:
  - use-case: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - use-case: UC-TELEGRAM-ASK
  - use-case: UC-LISTS-OPEN-LIST
---

## Intended Outcome

The family keeps its shopping lists current by writing in the group they already use.

## Entry Conditions

The group is verified and a manager has allowed changes, or a manager makes the first request.

## Journey Narrative

1. Ana writes "@bot añade 2 litros de leche y turrón".
2. The bot adds both to her current list, the milk with the two litres she stated, and says so. The reply offers Undo.
3. She asks what is on today. The bot answers from the household Agenda.
4. In the shop she writes "@bot marca la leche como comprada". Her current list is still the right one, and the milk is marked.
5. Luis opens the list in the web app and sees the same state.

## Variants and Branches

- Christmas and weekly shopping are both open: she names the other list to switch to it.
- Two products match "leche": the bot asks which one before changing anything.
- She made a mistake: one tap on Undo reverses that request.
- She asks which lists exist, or what is left to buy. These are different answers. No lists, nothing left to buy and no access are also told apart.

## Completion Conditions

The list reflects what the family asked for and bought. Each request changed it once.
