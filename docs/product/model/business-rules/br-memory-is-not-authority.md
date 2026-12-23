---
id: BR-MEMORY-IS-NOT-AUTHORITY
type: business-rule
title: "Memory informs work and authorizes nothing"
status: draft
applies-to:
  - BC-KNOWLEDGE
uses-terms:
  - TERM-AGENT-MEMORY
  - TERM-REMEMBERED-FACT
---

## Rule

- Agent memory, the working notes of agents, is private to its owner unless it is deliberately shared. Every entry MUST have an owner, type, source, audience and end date.
- Remembered facts follow BR-REMEMBERED-FACTS for who sees them and how long they last. They authorize nothing either.
- When memory or a remembered fact and a current household record disagree, the record is right. If the information a memory came from is corrected or removed, that memory MUST NOT be used until it is checked again.
- A handoff is complete or it is refused. It lists the exact entries it needs. If one expired, was withdrawn or cannot be read by the recipient, the product says the handoff is incomplete.
- Receiving a handoff neither approves its proposals nor performs its pending work.
- An accepted decision or result is an exact version accepted by a person with that authority. Editing it creates a new proposal.

## Rationale

Memory lets work continue. Treating it as truth or permission would let old or false text act on the household.

## Examples

- A note says that swimming is on Mondays. The Agenda says Tuesdays. The answer uses Tuesday, and the note is flagged.

## Exceptions

None.
