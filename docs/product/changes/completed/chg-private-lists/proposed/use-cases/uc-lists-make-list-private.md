---
id: UC-LISTS-MAKE-LIST-PRIVATE
type: use-case
title: "Keep a list private to one person"
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors: []
bounded-context: BC-LISTS
governed-by:
  - BR-LISTS-PRIVATE-LIST
  - BR-LISTS-HOUSEHOLD-SCOPED
  - BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
uses-terms:
  - TERM-LIST
provenance:
  source: "docs/_legacy/00_product/surfaces/lists.md (Purpose: shared by default, optionally private); interview: product owner decision Q-0027 (E-0158)"
  confidence: "medium"
  recovered-from: "interview"
---

## Goal

Keep a personal list private, and share it again when desired.

## Trigger

A person wants to create a private list or change the audience of a list they created.

## Preconditions

The person has current household access. For an existing list, they created it and its lifecycle permits the requested change.

## Main Flow

1. In the web list detail, the person chooses to make their own list private.
2. The product checks the request under BR-LISTS-PRIVATE-LIST.
3. The web shows the list as private and applies its current audience across all surfaces.

## Alternative Flows

- During list creation, the person chooses Private. The product creates the list with that audience from the start under BR-LISTS-PRIVATE-LIST, without first sharing it.
- The creator chooses to share their private list again. The same authorization check applies and the web shows it as shared.
- The creator is a child: the product explains manager read access under BR-CHILD-INFORMATION-OPEN-TO-MANAGERS.

## Failure Conditions

The person did not create the list, lacks current access, or its lifecycle forbids the change: the product refuses without changing the list.

## Postconditions

The same list and items remain, with the selected audience governed by BR-LISTS-PRIVATE-LIST.
