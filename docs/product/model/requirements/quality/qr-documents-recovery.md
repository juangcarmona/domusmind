---
id: QR-DOCUMENTS-RECOVERY
type: quality-requirement
title: "The files survive the loss of the server"
status: draft
quality-attribute: recoverability
applies-to:
  - UC-DOCUMENTS-ASK-QUESTION
verification:
  - scenario: "The first server is lost; the files, their folders and who they are shared with are restored from the second home, with at most one day of changes missing."
  - scenario: "A file is deleted by mistake; it is recovered from the bin after the next synchronisation."
  - scenario: "DomusMind data is restored from an older backup than the removal ledger; no document that was deleted or no longer shared can be asked about."
---

## Requirement

Household files and the database records needed to open and share them MUST have versioned copies in the second home. The storage and copies use no encryption. The removal ledger is backed up and recovered separately.

What DomusMind has read from the files does not need its own copy. It can be made again.

## Measurement

A real restore on another machine is run before the family depends on it, and its duration is recorded. **Accepted limit:** damage that nobody notices before the next synchronisation reaches the second home too, until an earlier retained copy is recovered.
