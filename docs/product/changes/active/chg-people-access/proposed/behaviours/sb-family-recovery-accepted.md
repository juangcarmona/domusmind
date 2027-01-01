---
id: SB-FAMILY-RECOVERY-ACCEPTED
type: structured-behaviour
title: The replacement account opens the same record
status: active
illustrates:
  - UC-FAMILY-RECOVER-ACCESS
given:
  - Nora has a valid recovery invitation and a different account with the matching verified email.
when: Nora accepts the invitation with the new account.
then:
  - Nora can enter with the new account and see her existing tasks.
  - The old account cannot enter or use an existing session.
  - The invitation cannot be used again.
uses-terms:
  - TERM-MEMBER-ACCESS
---

## Intent

Keep one person and one working sign-in account.

## Boundaries

None.
