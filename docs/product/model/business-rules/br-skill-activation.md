---
id: BR-SKILL-ACTIVATION
type: business-rule
title: "Small skill improvements activate themselves; wider ones ask"
status: draft
applies-to:
  - BC-AGENTS
uses-terms:
  - TERM-AGENT-SKILL
---

## Rule

- Every proposed skill version is checked by a verifier that is independent of the agent that proposed it. The verifier runs the skill's named cases and estimates its reach: which agents, people, information and actions a mistake could affect.
- A version has small reach only when it changes how an agent understands or explains something, and everything done with the result can be undone.
- A version with small reach that does no worse than the active one on every named case is activated automatically. The operator is told and can go back with one action.
- Any other version that is valid and passes its cases waits for a person: the platform operator, or a household manager when it affects only the family. A manager can be asked in the family group and answers there. The question describes the change and contains no private information.
- These are never small: anything that changes what an agent may read or do, a limit, how changes are confirmed, what may be said in a conversation or as a notice, what may be sent to a hosted model, anything at home, documents or children's information, the named cases, the verifier or this policy.
- Automatic activation MUST stay off until the owner has seen the verifier's test results and turns it on. Until then, every version waits for a person.
- If a newly activated version gives worse results, the product returns to the earlier one and tells the operator.

## Rationale

On 23 December 2026 the owner said that activation should ideally be automatic, with a check that scores the "blast radius" and asks a person in specific cases. They then accepted this meaning of small. An agent still never judges its own work.

## Examples

- A better way to recognise "leche semi" passes every case and affects only shopping. It is activated, and the operator is told.
- A version that would let Beaver summarise contracts waits for a person, however good its results are.

## Exceptions

None.
