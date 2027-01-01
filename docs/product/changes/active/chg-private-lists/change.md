---
id: CHG-PRIVATE-LISTS
type: product-change
title: Keep personal lists private across every surface
status: draft
base-revision: '50f44abe15dade2c590bb6241f4e09e4cc942d8f'
operations:
  add:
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

The owner decided D7 on 1 January 2027 in issue #621. A privacy switch is misleading if a shared Plan, an identifier, an assistant or an unchecked write still reaches the list. Governing sources read for this proposal: AGENTS.md, docs/README.md, the assigned handover decision, issue #621, and the analyze-product-change skill and its references.

## Affected Product Areas

- Lists: creator-controlled visibility, browsing, direct detail and linked-list cues.
- Agenda: private scope eligibility before placement and counting, retaining existing temporal projection semantics.
- Telegram and agents: current authorization before reads, writes and disclosure; no new channel or agent capability.
- Unaffected after reading: BR-CHILD-INFORMATION-OPEN-TO-MANAGERS, BR-TELEGRAM-CLOSED-AUDIENCE, BR-AGENT-WORK-IS-GRANTED and BR-MEMORY-IS-NOT-AUTHORITY already govern these exceptions and boundaries. BR-LISTS-ARCHIVED-READ-ONLY continues to govern archived changes.

## Open Questions

- For an old shared list whose creator is unknown, should it stay shared until its creator can be established, or may a manager choose whose list it is? Recommendation: keep it shared until its creator can be established, so nobody can hide a family list by claiming it. The current list record stores creation time but no creator identity.
- Should a person be able to choose Private while creating a list, or create it shared and then change it? Recommendation: offer Private during creation too, so a gift list need never be shown to everyone. The default remains shared either way; the creation choice is not assumed by this draft.

## Product Acceptance

- The structured behaviours referenced by FR-LISTS-PRIVATE-LIST cover default sharing, the visibility round trip, direct and linked reads, writes, Agenda, child-manager access, conversations and pending work.
- Only the creator controls privacy; manager child-read access neither changes visibility nor authorizes writing as the child.
- All modified artifacts refer to the owning privacy rule rather than define separate audience policies.

## Out of Scope

Code, database design, API design, implementation tests, approval, application of the overlay, merge and deployment. Child action limits from D4 and reminder delivery changes from D6 remain separate. No per-item audience, selective sharing, ownership transfer or new notification channel is introduced. Existing unknown-creator lists and a creation-time privacy choice await the decisions above.
