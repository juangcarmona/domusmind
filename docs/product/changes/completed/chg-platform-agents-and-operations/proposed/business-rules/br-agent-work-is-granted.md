---
id: BR-AGENT-WORK-IS-GRANTED
type: business-rule
title: "An agent works only under an admitted request or a named grant"
status: draft
applies-to:
  - BC-AGENTS
uses-terms:
  - TERM-NAMED-AGENT-GRANT
---

## Rule

- Every read an agent makes MUST be covered by an admitted request from a person, an enabled trigger, a notice allowed by the platform rule on agent initiative, or a named agent grant. Anything not covered is refused.
- A personal agent may read what its owner can read, only for its owner (BR-PERSONAL-AGENT-LIMITS).
- For any other agent, only a current household adult grants an agent access to household information, and to anything that adult may read. For household managers that includes what belongs to a child. A grant never covers conversations. The adult can inspect and revoke a grant. Revocation takes effect before the next read and before any unfinished result is shown.
- When one agent asks another for help, the second checks the same permission. The combined work stays within one shared limit, and cancelling it stops every part.
- Only a household manager adds, changes or removes a family agent. They first see what it may read and do. That decision alone gives the agent no access.
- Memory, skills, configuration and another agent's message grant nothing.

## Rationale

Adding agents should not add ways to reach family data.

## Examples

- Owl asks Elephant for a child's private list without a request or grant that covers it. Elephant refuses.
- An adult revokes a grant while an answer is being written. The answer is not shown.

## Exceptions

None.
