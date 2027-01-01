---
id: SB-FAMILY-PERSON-LEAVES
type: structured-behaviour
title: A departure preserves history and privacy
status: active
illustrates:
  - UC-FAMILY-LEAVE-HOUSEHOLD
given:
  - Mira is an adult with active access, an unfinished task, a completed task and a private conversation.
when: Mira completes all three successive departure confirmations explaining what she loses and what is kept.
then:
  - Mira can no longer use the household, even from an open session.
  - Her existing DomusMind account is retained and can later be recovered with all its information.
  - Both tasks remain and the completed task still names Mira.
  - The conversation remains private and the manager cannot read it.
covers-transition:
  lifecycle: LC-MEMBER-ACCESS
  transition: LEAVE
uses-terms:
  - TERM-MEMBER-ACCESS
---

## Intent

Keep the family's records and respect the original audience.

## Boundaries

None.
