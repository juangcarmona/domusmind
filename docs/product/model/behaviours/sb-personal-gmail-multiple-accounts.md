---
id: SB-PERSONAL-GMAIL-MULTIPLE-ACCOUNTS
type: structured-behaviour
title: A member reviews three Gmail accounts
status: active
illustrates:
  - UC-PERSONAL-GMAIL-REVIEW
given:
  - "the member has three authorized Gmail accounts"
  - "one account requires reconnection"
when: "the member privately asks for today’s actionable mail"
then:
  - "the reply identifies the source account and thread for each finding"
  - "the unavailable account is identified and the result is marked partial"
---

## Intent

A partial review remains useful and the member can tell what was covered.

## Boundaries

The scenario covers the member’s current source access.
