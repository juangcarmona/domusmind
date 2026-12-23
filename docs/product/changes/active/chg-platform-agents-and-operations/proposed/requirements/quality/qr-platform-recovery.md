---
id: QR-PLATFORM-RECOVERY
type: quality-requirement
title: "The family service recovers by itself, and removed data stays removed"
status: draft
quality-attribute: recoverability
applies-to:
  - UC-RECOVER-PLATFORM
  - JRN-RECOVER-AFTER-POWER-CUT
verification:
  - scenario: "A supervised full power-off of the home nodes is timed for sign-in, Agenda, family group, documents and agents."
  - scenario: "A copy kept on another machine is restored; content removed after the copy was made stays unavailable."
  - scenario: "A service is stopped; an alert from another machine names it."
  - scenario: "A backup fails or is old; an alert says so."
  - scenario: "The operator can reach the platform remotely again after a full power-off, without anyone at home."
  - scenario: "A restore is completed with the recovery keys kept outside the failed machine."
---

## Requirement

When power returns, everything MUST start by itself: sign-in, Agenda, family group, Chats, documents, agents and what they depend on. Nobody has to do anything. An alert from another machine MUST name any that does not. The operator's remote access MUST return as well. All authoritative data, including removal records and the keys needed to read it, MUST have a recent copy on another machine and a tested restore.

## Measurement

Record the time until each service works after a full power-off, the age of the restored data, the date of the last tested restore and the time until an alert arrives.

Observed on 22 December 2026, in an unplanned power cut: supporting services were unavailable for between 1 h 45 min and almost 12 h, and three of four needed manual work. Current backups run once a day.

The owner decided on 23 December 2026 that everything starts by itself when power returns. **How many minutes that may take and how much data may be lost are not agreed.** CHG-PLATFORM-AGENTS-AND-OPERATIONS proposes values.
