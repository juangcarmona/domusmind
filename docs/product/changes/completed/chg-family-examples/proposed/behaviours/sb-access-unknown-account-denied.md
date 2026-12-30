---
id: SB-ACCESS-UNKNOWN-ACCOUNT-DENIED
type: structured-behaviour
title: "An account of the provider gives no access by itself"
status: active
illustrates:
  - UC-SIGN-IN-WITH-OIDC
  - BR-OIDC-IDENTITY-BOUND-TO-ACCESS
given:
  - "a household with a pending invitation for the email of Luis"
when: "Luis signs in with the provider and does not accept the invitation"
then:
  - "he gets no information about the household"
uses-terms:
  - TERM-MEMBER-ACCESS
---

## Intent

Knowing who somebody is does not say where they belong.

## Boundaries

None.
