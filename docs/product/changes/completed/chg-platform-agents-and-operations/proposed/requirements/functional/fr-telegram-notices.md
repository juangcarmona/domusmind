---
id: FR-TELEGRAM-NOTICES
type: functional-requirement
title: "Let agents speak first in the family group"
status: draft
derived-from:
  - UC-TELEGRAM-GIVE-NOTICE
  - BR-AGENT-INITIATIVE
verification:
  - scenario-ref: SB-NOTICE-PROPOSES
  - scenario: "A notice would use a child's private list; it is not given."
  - scenario: "A fact is known only from recent messages; no notice is given."
  - scenario: "An adult silences meal notices; they stop and the others continue."
  - scenario: "A child presses Yes on a proposal about the shopping that was not addressed to them; nothing changes."
  - scenario: "On an afternoon before an excursion with nothing prepared, Owl says so once and proposes what is missing."
  - scenario: "On Sunday, Owl says that on Thursday nobody can collect the children."
  - scenario: "The daily limit is reached; no further notice is published that day."
uses-terms:
  - TERM-FAMILY-ACTION-OFFER
---

## Requirement

Agents MUST be able to publish useful notices and proposals in the family group without being asked, under BR-AGENT-INITIATIVE. Owl MUST give each notice and say where the information comes from. The product MUST let adults silence a kind of notice and managers stop all of them.

## Rationale

Help that comes only when someone remembers to ask still depends on one person remembering.
