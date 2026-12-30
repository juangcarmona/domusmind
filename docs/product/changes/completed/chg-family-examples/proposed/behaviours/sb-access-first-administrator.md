---
id: SB-ACCESS-FIRST-ADMINISTRATOR
type: structured-behaviour
title: "Only the designated person claims the installation"
status: active
illustrates:
  - UC-SIGN-IN-WITH-OIDC
  - BR-OIDC-IDENTITY-BOUND-TO-ACCESS
given:
  - "the operator has designated an email"
when: "somebody else signs in, then an account with that email not verified, and then the designated person"
then:
  - "the first two get no access"
  - "the designated person can create a household"
uses-terms:
  - TERM-MEMBER-ACCESS
---

## Intent

The first administrator is the one that the operator chose.

## Boundaries

None.
