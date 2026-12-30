---
id: SB-WEB-SETTINGS-OPENS-ON-PROFILE
type: structured-behaviour
title: "Settings opens on the person's profile"
status: active
illustrates:
  - "UC-WEB-MANAGE-SETTINGS"
when: "the person navigates to Settings"
then:
  - "their profile is displayed, with who they are and their account"
  - "the calendar connections section is visible without further navigation"
  - "no section of Settings repeats another surface"
uses-terms:
  - "TERM-MEMBER-PROFILE"
  - "TERM-EXTERNAL-CALENDAR-CONNECTION"
provenance:
  source: "openspec/specs/web-app/spec.md (Settings Surface: Scenario User opens Settings)"
  confidence: "high"
  recovered-from: "documentation"
---

## Intent

The most used configuration, a person's own profile and connections, is the default.

## Boundaries

Says nothing about what the profile shows beyond the connections section.
