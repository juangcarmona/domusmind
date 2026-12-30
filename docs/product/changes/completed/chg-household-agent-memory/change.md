---
id: CHG-HOUSEHOLD-AGENT-MEMORY
type: product-change
title: Scope household agent memory and require adult decisions
status: applied
base-revision: '6a76d977'
operations:
  add:
    - SB-HOUSEHOLD-MEMORY-ISOLATED
    - SB-CHILD-CANNOT-DECIDE-HOUSEHOLD-MEMORY
  modify:
    - BR-MEMORY-IS-NOT-AUTHORITY
  remove: []
unaffected:
  - id: BC-KNOWLEDGE
    cause: BR-MEMORY-IS-NOT-AUTHORITY
    relationship: applies-to
    digest: sha256:72ba2943d0c6b0c2d330972ffcae175e55ecc56a55ae2e4a6677f482dc319af3
    cause-digest: sha256:5869c18d99852353861dcbd51d9dde56f80dc7438f982737b989b26c851a7f99
    reason: "Knowledge retains ownership of agent memory."
  - id: FR-AGENT-MEMORY
    cause: BR-MEMORY-IS-NOT-AUTHORITY
    relationship: derived-from
    digest: sha256:93148217f100bfb09e936cd2d4f4282840805045e50f981dee295dd4f0b4caba
    cause-digest: sha256:5869c18d99852353861dcbd51d9dde56f80dc7438f982737b989b26c851a7f99
    reason: "The requirement already delegates access policy to the rule on every read."
  - id: UC-CONTINUE-AGENT-WORK
    cause: BR-MEMORY-IS-NOT-AUTHORITY
    relationship: governed-by
    digest: sha256:c4be8a37f14a678ee37e5d046a9303b8a85880710d8240915ebcea017d604402
    cause-digest: sha256:5869c18d99852353861dcbd51d9dde56f80dc7438f982737b989b26c851a7f99
    reason: "The workflow is unchanged and remains governed by the updated rule."
  - id: UC-MANAGE-REMEMBERED-FACTS
    cause: BR-MEMORY-IS-NOT-AUTHORITY
    relationship: governed-by
    digest: sha256:e1a0af6ec141b213cabb6c2c96b05e2b31f4875dfc6ebe7a104272f5f4eef3b2
    cause-digest: sha256:5869c18d99852353861dcbd51d9dde56f80dc7438f982737b989b26c851a7f99
    reason: "Authority for remembered facts remains governed by BR-REMEMBERED-FACTS."
---

## Problem

The household audience currently has no household identity. A member of another household can list shared entries and act on them. The current acceptance policy allows any identified member.

## Intended Product Outcome

Every household agent-memory entry belongs to a specific household. Access requires both current membership of that household and permission under the entry's audience. Only adults of that household may accept an exact version of a decision or result shared with the household, or withdraw an entry shared with it.

Remembered facts keep the distinct rules of BR-REMEMBERED-FACTS. A child may still correct or remove an eligible fact about them.

## Rationale

Household membership determines the boundary. The entry's audience can narrow it further. Accepting a proposal or withdrawing shared working memory requires an adult's decision.

## Affected Product Areas

- BC-KNOWLEDGE owns the household-bound agent memory.
- FR-AGENT-MEMORY and UC-CONTINUE-AGENT-WORK inherit the household boundary and decision authority through the revised rule.
- UC-MANAGE-REMEMBERED-FACTS keeps its existing authority under BR-REMEMBERED-FACTS.

## Open Questions

- For later review, distinguish who may read an entry from what it is about. A personal preference can be about a dwelling, and a household fact can be about a member. Neither relationship expands the audience.
- For a later change, system-wide recall could be limited to explicitly published system knowledge with no household content. The publisher, reader audience and lifecycle need a decision before it can be introduced.

## Product Acceptance

- A member of another household gets no shared entries from this household and cannot open or withdraw one by ID.
- A child with read access to a shared proposal is refused when accepting or withdrawing it.
- A same-household adult with access can accept the exact current version or withdraw an entry shared with the household.
- Membership or an applicable grant withdrawn before the next operation prevents that operation.

## Out of Scope

Remembered-fact capture and search, system-wide memory, dwelling-level visibility rules, changes to private note authority, and new handoff functionality.
