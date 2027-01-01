---
id: UC-FAMILY-LEAVE-HOUSEHOLD
type: use-case
title: Leave the household
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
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

A person asks to leave the household.

## Preconditions

The person has active access and is requesting their own departure.

## Main Flow

1. The person asks to leave.
2. DomusMind presents three successive confirmations. Each explains the loss of household access and the preservation of the account, all information and the person's name in history.
3. The person confirms each one in turn. Only after the third confirmation does access become Disabled, including existing sessions.
4. DomusMind keeps the person's record, all household and personal information and the person's name in history.

## Alternative Flows

A departing manager first resigns under UC-FAMILY-UPDATE-MEMBER-DETAILS.

If the person cancels before completing all three confirmations, their access stays active.

## Failure Conditions

A person cannot use departure to end someone else's access. A departure that would leave the household without a manager who can enter is refused.

## Postconditions

Existing privacy rules still decide who can read each item. Departure grants nobody new access to private material. The person can later regain access to the same DomusMind account with all their information as it was, through UC-FAMILY-ENABLE-MEMBER-ACCESS or, if their sign-in account is lost, UC-FAMILY-RECOVER-ACCESS.
