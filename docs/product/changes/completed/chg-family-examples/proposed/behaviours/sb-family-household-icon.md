---
id: SB-FAMILY-HOUSEHOLD-ICON
type: structured-behaviour
title: "The household has its own icon"
status: active
illustrates:
  - UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS
  - BR-FAMILY-MANAGERS-ADMINISTER
given:
  - "a household without an icon, which shows its initials"
when: "a manager picks an image, and later goes back to the initials"
then:
  - "the browser tab and the header of the app show the image for everyone"
  - "a person who is not a manager cannot change it"
  - "after going back, they show the initials again"
uses-terms:
  - TERM-HOUSEHOLD-SETTINGS
---

## Intent

The family recognises its own home.

## Boundaries

None.
