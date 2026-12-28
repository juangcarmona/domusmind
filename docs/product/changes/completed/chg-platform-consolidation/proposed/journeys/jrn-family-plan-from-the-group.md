---
id: JRN-FAMILY-PLAN-FROM-THE-GROUP
type: journey
title: "Plan something for the family from the chat"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
steps:
  - use-case: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - use-case: UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
  - use-case: UC-AGENDA-VIEW-MEMBER-AGENDA
---

## Intended Outcome

One parent organises something for another member, and nobody has to remember it afterwards.

## Entry Conditions

The group is verified, a manager has allowed changes and the household time zone is confirmed.

## Journey Narrative

1. Juan writes "@bot Gema tiene que llevar a Vera al dentista el jueves a las 5".
2. Owl shows the Plan for Thursday at 17:00 with Gema and Vera, and that Gema has a meeting until 17:30. It asks Yes or No.
3. He presses Yes. The Plan appears in the household Agenda and in Gema's and Vera's, in the Day, Week and Month views, and the group tells Gema.
4. He adds "avísanos dos horas antes". He confirms.
5. On Wednesday the dentist calls. Gema writes "@bot pasa el dentista al viernes a la misma hora" and confirms. The reminder moves with it.
6. On Friday at 15:00 the bot publishes the reminder in the family group.

## Variants and Branches

- "A las 8" could be morning or evening: the bot offers both.
- It will not happen: Gema asks to cancel it. The bot asks whether she is sure, and she presses Yes.
- Vera asks to cancel it: the bot says that an adult can do it.

## Completion Conditions

The Agenda shows one Plan with the right people and time, and the family was reminded once.
