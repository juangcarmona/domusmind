---
id: FR-REMEMBERED-FACTS
type: functional-requirement
title: "Remember, show, correct and forget what members say"
status: draft
derived-from:
  - UC-MANAGE-REMEMBERED-FACTS
  - BR-REMEMBERED-FACTS
verification:
  - scenario: "Juan says in the family group that Juanito does not like fish; Ana asks for a menu a month later and it has no fish."
  - scenario: "Juan tells Owl in private about a present; no answer, notice or screen of another member shows it."
  - scenario: "Two members talk about a diet without addressing the bot; nothing is remembered."
  - scenario: "A member mentions an illness; nothing is remembered until they say yes."
  - scenario: "A member dictates a password; it is not remembered, and Owl says so."
  - scenario: "Juanito corrects a fact about himself; it changes and shows that he did it. He cannot change one about his sister."
  - scenario: "A fact is removed and an older backup is restored; it is not used again."
  - scenario: "A child tells an agent something in private; a manager can see it, a brother cannot."
uses-terms:
  - TERM-REMEMBERED-FACT
---

## Requirement

DomusMind MUST remember useful facts that members tell its agents, under BR-REMEMBERED-FACTS, and let members see, correct and remove them by talking and on a screen. The screen MUST work without agents or models.

## Rationale

Repeating things to a helper is work too.
