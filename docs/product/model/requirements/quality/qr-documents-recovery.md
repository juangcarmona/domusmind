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
  - scenario: "DomusMind is restored from an older backup than Nextcloud; no document that was deleted or no longer shared can be asked about."
---

## Requirement

The household files, photos included, and what Nextcloud needs to open and share them MUST be synchronised every day with a server in a second home. Files that did not change are not copied again, and no series of old copies is kept.

A file deleted by mistake is recovered from the bin of Nextcloud. The keys needed for a recovery are kept outside both servers: in the owner's password manager and on paper.

What DomusMind has read from the files does not need its own copy. It can be made again.

## Measurement

A real restore on another machine is run before the family depends on it, and its duration is recorded. **Accepted limit:** damage that nobody notices before the next synchronisation reaches the second home too, unless Nextcloud still keeps an earlier version.
