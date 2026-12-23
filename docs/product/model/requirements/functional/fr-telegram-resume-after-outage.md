---
id: FR-TELEGRAM-RESUME-AFTER-OUTAGE
type: functional-requirement
title: "Resume the family conversation after an outage"
status: draft
derived-from:
  - UC-TELEGRAM-ASK
  - UC-TELEGRAM-PUBLISH
  - BR-TELEGRAM-CLOSED-AUDIENCE
verification:
  - scenario-ref: SB-TELEGRAM-RESUMES-AFTER-OUTAGE
  - scenario-ref: SB-TELEGRAM-CHANGED-AUDIENCE-STAYS-PAUSED
  - scenario: "A manager paused a schedule before the power cut; it stays paused after recovery."
  - scenario: "A daily summary became due during the outage and is more than 30 minutes late; it is skipped and the next one is sent on time."
  - scenario: "An offer was open when the power failed; confirming it after recovery changes nothing."
uses-terms:
  - TERM-TELEGRAM-FAMILY-GROUP
  - TERM-TELEGRAM-CONVERSATION
---

## Requirement

After a restart, power cut or network outage of any duration, the product MUST check the current audience by itself and resume answers, household changes, reminders, notices and enabled publications in each conversation whose people are the same. It MUST NOT ask a manager to verify the group again. If the audience changed or cannot be confirmed, it MUST stay paused. It tells a manager the reason for the family group, and only the people in it for any other conversation.

## Rationale

The owner asked on 22 December 2026 for recovery without repeated setup after outages of any length. A real power cut the same day showed that this happens.
