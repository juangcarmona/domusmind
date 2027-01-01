---
id: SB-FAMILY-PROVIDER-RECOVERY
type: structured-behaviour
title: Provider recovery keeps the existing account
status: active
illustrates:
  - UC-FAMILY-RECOVER-ACCESS
given:
  - Nora has active household access but has lost access to her sign-in account.
when: Nora recovers that account through the provider.
then:
  - Nora can enter her existing DomusMind account with all her information.
  - Her identity binding is unchanged and no recovery invitation is needed.
uses-terms:
  - TERM-MEMBER-ACCESS
---

## Intent

Try provider recovery first.

## Boundaries

None.
