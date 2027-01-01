---
id: SB-FAMILY-RECOVERY-ACCEPTED
type: structured-behaviour
title: A new sign-in identity opens the same DomusMind account
status: active
illustrates:
  - UC-FAMILY-RECOVER-ACCESS
given:
  - Nora could not recover access through the provider and has a valid recovery invitation and a new provider identity with the matching verified email.
when: Nora accepts the invitation with the new provider identity.
then:
  - Nora can enter the same DomusMind account with the new identity and see all her information as before.
  - No new person or DomusMind account is created.
  - The old provider identity cannot enter or use an existing session.
  - The invitation cannot be used again.
covers-transition:
  lifecycle: LC-MEMBER-ACCESS
  transition: RECOVER
uses-terms:
  - TERM-MEMBER-ACCESS
---

## Intent

Restore the original account with a replacement sign-in identity.

## Boundaries

None.
