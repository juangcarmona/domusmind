---
id: UC-FAMILY-RECOVER-ACCESS
type: use-case
title: Recover access after losing a sign-in account
status: active
primary-actor: ACT-HOUSEHOLD-MANAGER
supporting-actors: [ACT-PLATFORM-OPERATOR, ACT-HOUSEHOLD-MEMBER]
bounded-context: BC-FAMILY
governed-by:
  - BR-FAMILY-MANAGERS-ADMINISTER
  - BR-FAMILY-KEEPS-A-MANAGER
  - BR-OIDC-IDENTITY-BOUND-TO-ACCESS
uses-terms:
  - TERM-MEMBER
  - TERM-MEMBER-ACCESS
---

## Goal

The same person can enter with a replacement account.

## Trigger

A person loses the account they used to sign in.

## Preconditions

The person has an existing household record and a previously bound sign-in account.

## Main Flow

1. A household manager sends a new single-use invitation tied to the person and their replacement sign-in email.
2. DomusMind notifies the other adults in the household.
3. The person accepts through UC-FAMILY-ACCEPT-ACCESS-INVITATION with the replacement account.

## Alternative Flows

If the person is the sole manager, the platform operator sends the invitation in step 1. The same notification and acceptance steps apply.

## Failure Conditions

The ordinary invitation checks apply. The previous account cannot serve as the replacement.

## Postconditions

The replacement account has active access to the original person's record. The previous account cannot enter or continue using an open session. The person keeps their role and any manager designation. The operator's involvement grants no access to household content.
