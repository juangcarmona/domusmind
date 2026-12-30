---
id: SB-FAMILY-INVITATION-OTHER-EMAIL-REJECTED
type: structured-behaviour
title: "An invitation is only for its verified email"
status: active
illustrates:
  - UC-FAMILY-ACCEPT-ACCESS-INVITATION
  - BR-OIDC-IDENTITY-BOUND-TO-ACCESS
given:
  - "a pending invitation for the email of Luis"
when: "somebody opens its link with another email, or with that email not verified by the provider"
then:
  - "it is refused"
  - "the invitation is still valid for Luis"
uses-terms:
  - TERM-MEMBER-ACCESS
---

## Intent

A forwarded link opens no door.

## Boundaries

None.
