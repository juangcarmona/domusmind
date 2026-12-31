---
id: BR-STOPPING-AGENTS
type: business-rule
title: "Any adult can stop the agents at once"
status: draft
applies-to:
  - BC-AGENTS
uses-terms:
  - TERM-FAMILY-AGENT
  - TERM-PERSONAL-AGENT
---

## Rule

- Any adult can stop all agents or one family agent, from any of their conversations or the web app. It takes effect at once and works when models do not.
- A stopped agent finishes nothing, starts nothing, reads nothing and remembers nothing new. A change is either complete or not made.
- The Agenda, lists, reminders and screens keep working.
- Stopping erases nothing. What is remembered can still be seen, corrected and removed.
- Only a household manager can start them again. In each conversation, Owl then says what was left unfinished there, and does none of it until someone asks. A personal agent tells only its owner.
- Stopping all agents includes personal ones, without naming them. They cannot start until a manager starts the agents again. At other times a member can stop and start their own, and managers those of a child.
- When Owl is stopped, no family agent answers. DomusMind still answers about the Agenda and lists.
- The family group is told that the agents were stopped or started, and by whom. An open proposal cannot be accepted while they are stopped.
- When an adult stops all agents, Owl asks whether to stop the platform operator's own agents, which can change machines, as well. They stop only if the adult says yes. The operator starts them again. Scheduled maintenance recipes always stop, without asking (BR-MAINTENANCE-RECIPES).
- This rule covers family and personal agents. The operator controls research agents.

## Rationale

People trust helpers they can stop without an explanation.

## Examples

- Ana writes "Owl, stop everything" while a menu is being prepared. No menu appears. The dentist reminder still arrives.
- Juan starts them again. Owl says that the menu was left unfinished and waits.

## Exceptions

None.
