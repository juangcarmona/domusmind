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

The person regains access to their original DomusMind account with all their information.

## Trigger

A person loses access to the account they used to sign in.

## Preconditions

The person has an existing household record and a previously bound sign-in account.

## Main Flow

1. The person first tries to recover access through the sign-in provider.
2. If provider recovery is impossible, a household manager sends a new single-use invitation tied to the existing DomusMind account and the replacement sign-in email.
3. DomusMind notifies the person whose access would change, including a child, and the other adults in the household when the invitation is issued. The notice tells the person to alert the other adults if they did not request it. Each recipient can dismiss their own notice across devices.
4. The person accepts through UC-FAMILY-ACCEPT-ACCESS-INVITATION. DomusMind links the new provider identity to the same DomusMind account and invalidates the previous identity binding, including existing sessions.

## Alternative Flows

If provider recovery succeeds, the person uses their existing provider identity and DomusMind binding, subject to the current access state. Provider recovery alone does not re-enable Disabled household access.

If provider recovery is impossible and the person is the sole manager, the platform operator sends the invitation in step 2. The same notification and acceptance steps apply.

## Failure Conditions

The ordinary invitation checks apply. A replacement binding must use a different provider identity.

## Postconditions

Recovery creates neither another person nor another DomusMind account. When the invitation is accepted, the new provider identity has active access to the same DomusMind account with all its information as before. The old provider identity cannot enter or continue using an open session. The person keeps their role and any manager designation. The operator's involvement grants no access to household content.
