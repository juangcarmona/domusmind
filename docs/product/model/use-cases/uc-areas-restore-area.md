---
id: UC-AREAS-RESTORE-AREA
type: use-case
title: "Restore an archived Area"
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors: []
bounded-context: BC-RESPONSIBILITIES
governed-by:
  - BR-AREAS-ANY-MEMBER-MANAGES
  - BR-AREAS-ARCHIVED-READ-ONLY
  - BR-AREAS-ARCHIVED-LEAVES-WORK
uses-terms:
  - TERM-AREA
---

## Goal

Use again an Area that was put away, without setting it up again.

## Trigger

A person opens an archived Area and restores it.

## Preconditions

The Area is archived. Any Household Member may do this.

## Main Flow

1. The person applies the archived filter and opens the Area.
2. The person restores it.
3. The product shows it among the active Areas, with its name, colour, Owner and Support.

## Alternative Flows

None.

## Failure Conditions

- The Area is not archived: the restore is refused.

## Postconditions

The Area is active. The work that it had before does not come back to it.
