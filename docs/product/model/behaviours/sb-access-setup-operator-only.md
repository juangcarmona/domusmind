---
id: SB-ACCESS-SETUP-OPERATOR-ONLY
type: structured-behaviour
title: "Only the operator sets up an installation, once"
status: active
illustrates:
  - UC-INITIALIZE-INSTALLATION
given:
  - "a new installation behind an OIDC provider"
when: "a visitor sets it up, then the operator does it, and then somebody repeats it"
then:
  - "the visitor is refused"
  - "the operator designates the email of the first administrator"
  - "the repetition is refused"
uses-terms:
  - TERM-MEMBER-ACCESS
---

## Intent

A public setup page gives the installation to nobody.

## Boundaries

None.
