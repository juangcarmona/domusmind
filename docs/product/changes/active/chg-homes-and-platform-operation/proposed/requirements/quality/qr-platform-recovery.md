---
id: QR-PLATFORM-RECOVERY
type: quality-requirement
title: "DomusMind starts by itself, and removed data stays removed"
status: draft
quality-attribute: recoverability
applies-to:
  - UC-RECOVER-PLATFORM
  - JRN-RECOVER-AFTER-POWER-CUT
verification:
  - scenario: "After a supervised full power-off, the server starts; sign-in, Agenda, family group, documents and agents work without anyone acting."
  - scenario: "An older copy is restored; content removed after the copy was made stays unavailable."
  - scenario: "A service does not start; the operator sees it named as down."
---

## Requirement

When the server starts, DomusMind MUST start by itself: sign-in, Agenda, family group, Chats, documents, agents and what they depend on. Nobody has to act or set anything up again. The operator MUST be able to see which of them did not start. When an older copy is restored, content removed after that copy MUST stay removed.

How long the server takes to return, remote access to it, backups and their schedule belong to the deployment, not to this requirement (D79).

## Measurement

Record whether each service worked after a full power-off without manual work, and whether removed content stayed unavailable after a restore.

Observed on 22 December 2026, in an unplanned power cut: supporting services were unavailable for between 1 h 45 min and almost 12 h, and three of four needed manual work. Current backups run once a day.

The owner decided on 23 December 2026 that everything starts by itself (D13), and that the time it takes is a matter of the deployment (D79).
