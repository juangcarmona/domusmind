---
id: SB-ASSIGNMENT-WEEKDAY-WEEKEND
type: structured-behaviour
title: One prompt can run at different local times on weekdays and weekends
status: draft
illustrates: [UC-MANAGE-RECURRING-AGENT-ASSIGNMENT, BR-RECURRING-AGENT-ASSIGNMENT]
given:
  - A member asks the selected agent for their Agenda at eight on weekdays and later on weekends
  - The proposal asks what time on weekends and queues nothing
  - The member says 10:30 on weekends and chooses Europe/Madrid
when: The member reviews and confirms the schedule
then:
  - The preview and management view show Monday through Friday at 08:00 and Saturday and Sunday at 10:30
  - Eligible weekday and weekend occurrences use the same saved user prompt at their respective times
  - A weekend day does not also run the weekday schedule
uses-terms: [TERM-RECURRING-AGENT-ASSIGNMENT]
---

## Intent

Natural-language timing becomes explicit schedule rules without replacing the member's prompt.

## Boundaries

One or more work triggers can implement the confirmed rules. Each resulting occurrence retains the existing timing and delivery safeguards.
