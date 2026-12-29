---
id: CHG-LISTS-BROWSE-ARCHIVE
type: product-change
title: Say how a household finds and reads its archived lists
status: draft
base-revision: 'c8016efc'
operations:
  add:
    - SB-LISTS-BROWSE-ARCHIVED
    - SB-LISTS-ARCHIVED-OPEN
  modify:
    - UC-LISTS-BROWSE-LISTS
    - FR-LISTS-BROWSE-LISTS
  remove: []
---

## Problem

The model says that a household can restore an archived list, and that archived lists are not shown by default. It does not say how a person finds an archived list. SB-LISTS-BROWSE-EXCLUDES-ARCHIVED leaves it open whether archived lists can be listed on request.

The web app now lets people archive and restore lists (#620). It needed an answer, so the product does something that the model does not describe.

## Intended Product Outcome

A person can ask for the archived lists of the household, open one and read it. An open archived list says that it is archived and offers no change to its items.

## Rationale

Restoring is of no use when the list cannot be found. The accepted rules on archiving and restoring stay the same.

## Affected Product Areas

Lists.

## Open Questions

- Do dated items of an archived list appear in the Agenda? BR-LISTS-AGENDA-PROJECTION does not name archiving among the reasons for an item to leave the Agenda. Today the Agenda of the app shows them, and the readers for shared household answers leave them out.
- Does a Plan still show the cue of its list when that list is archived? Today it does not: the cue disappears when the list is archived, although the link to the Plan stays, and it returns when the list is restored. BR-LISTS-ARCHIVE-STATE says that archiving does not affect the linked Plan, and does not name the cue.
- Can an archived list be renamed, or change its kind, colour or plan link? BR-LISTS-ARCHIVED-READ-ONLY records this as a gap. The web app does not offer it; the API accepts it.
- SB-LISTS-BROWSE-EXCLUDES-ARCHIVED notes that listing archived lists on request is not settled. Should this change remove that note?

## Product Acceptance

- The model says that a person can ask for the archived lists.
- A test can cite one example for finding an archived list and one for opening it.

## Out of Scope

- The rules on archiving, restoring and deleting.
- Tests and code.
