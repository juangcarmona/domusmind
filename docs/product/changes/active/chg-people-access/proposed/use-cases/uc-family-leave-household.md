---
id: UC-FAMILY-LEAVE-HOUSEHOLD
type: use-case
title: Leave the household
status: active
primary-actor: ACT-HOUSEHOLD-MANAGER
supporting-actors: []
bounded-context: BC-FAMILY
governed-by:
  - BR-FAMILY-MANAGERS-ADMINISTER
  - BR-FAMILY-KEEPS-A-MANAGER
  - BR-FAMILY-OWNS-HOUSEHOLD-STRUCTURE
uses-terms:
  - TERM-MEMBER
  - TERM-MEMBER-ACCESS
---

## Goal

End a departing person's access while keeping the family's records intact.

## Trigger

A person leaves the household.

## Preconditions

The person has active access. A manager records the departure under BR-FAMILY-MANAGERS-ADMINISTER.

## Main Flow

1. The manager identifies the departing person.
2. DomusMind ends their access, including open sessions, as in UC-FAMILY-DISABLE-MEMBER-ACCESS.
3. DomusMind keeps the person's record, all household and personal information and the person's name in history.

## Alternative Flows

A departing manager first resigns under UC-FAMILY-UPDATE-MEMBER-DETAILS.

## Failure Conditions

A request that would take away another manager's access or leave the household without a manager who can enter is refused.

## Postconditions

Existing privacy rules still decide who can read each item. Departure grants nobody new access to private material.
