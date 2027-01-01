---
id: CHG-PRIVATE-LISTS
type: product-change
title: Keep personal lists private across every surface
status: approved
base-revision: '1fff156676706b00546346b32446ed6e48c9ca05'
operations:
  add:
    - SB-LISTS-EXISTING-STAY-SHARED
    - SB-LISTS-PRIVATE-AT-CREATION
    - SB-LISTS-SHARED-BY-DEFAULT
    - SB-LISTS-CREATOR-PRIVACY-ROUNDTRIP
    - SB-LISTS-PRIVATE-DIRECT-AND-LINKED-READS
    - SB-LISTS-PRIVATE-WRITES
    - SB-LISTS-PRIVATE-AGENDA
    - SB-LISTS-PRIVATE-CHILD-MANAGER
    - SB-LISTS-PRIVATE-CONVERSATIONS
    - SB-LISTS-PRIVACY-CHANGED-PENDING-WORK
  modify:
    - BR-LISTS-PRIVATE-LIST
    - UC-LISTS-CREATE-LIST
    - UC-LISTS-MAKE-LIST-PRIVATE
    - BR-LISTS-HOUSEHOLD-SCOPED
    - BR-AGENDA-LIST-ITEMS-HOUSEHOLD-ROW
    - BR-LISTS-AGENDA-PROJECTION
    - FR-LISTS-AGENDA-PROJECTION
    - UC-LISTS-SEE-ITEMS-IN-AGENDA
    - FR-LISTS-BROWSE-LISTS
    - FR-LISTS-OPEN-LIST
    - FR-LISTS-PLAN-LIST-CUE
    - FR-LISTS-PRIVATE-LIST
  remove: []
---

## Problem

Private lists are promised but their creator controls and Agenda placement remain unresolved in the model. The household-row rule puts every projected item into shared space. Unqualified browsing, detail and linked-list requirements can disclose private names and counts. Issue #621 requires the same boundary for writes and conversations.

## Intended Product Outcome

BR-LISTS-PRIVATE-LIST owns decision D7: each person can make their own lists private and share them again; dated items appear only in their Agenda. Existing manager read access to child information remains in its owning rule. Web, Agenda, Telegram and agents use that single audience boundary, including direct access, linked lookups and writes.

## Rationale

The owner decided D7 on 1 January 2027 in issue #621 and resolved questions 11 and 12 that morning: existing lists stay shared, and privacy may be chosen at creation or later. A privacy switch is misleading if a shared Plan, an identifier, an assistant or an unchecked write still reaches the list. Governing sources read for this proposal: AGENTS.md, docs/README.md, the assigned handover decision, issue #621, and the analyze-product-change skill and its references.

## Affected Product Areas

- Lists: creator-controlled visibility at creation or later, browsing, direct detail and linked-list cues. UC-LISTS-CREATE-LIST previously required every new list to be visible to everyone; its proposed flow now delegates the audience to BR-LISTS-PRIVATE-LIST.
- Agenda: private scope eligibility before placement and counting, retaining existing temporal projection semantics.
- Telegram and agents: current authorization before reads, writes and disclosure; no new channel or agent capability.
- Unaffected after reading: BR-CHILD-INFORMATION-OPEN-TO-MANAGERS, BR-TELEGRAM-CLOSED-AUDIENCE, BR-AGENT-WORK-IS-GRANTED and BR-MEMORY-IS-NOT-AUTHORITY already govern these exceptions and boundaries. BR-LISTS-ARCHIVED-READ-ONLY continues to govern archived changes.

## Open Questions

None.

## Product Acceptance

- The structured behaviours referenced by FR-LISTS-PRIVATE-LIST cover default sharing, the visibility round trip, direct and linked reads, writes, Agenda, child-manager access, conversations and pending work.
- Only the creator controls privacy; manager child-read access neither changes visibility nor authorizes writing as the child.
- All modified artifacts refer to the owning privacy rule rather than define separate audience policies.

## Out of Scope

Code, database design, API design, implementation tests, approval, application of the overlay, merge and deployment. Child action limits from D4 and reminder delivery changes from D6 remain separate. No per-item audience, selective sharing, ownership transfer or new notification channel is introduced.
