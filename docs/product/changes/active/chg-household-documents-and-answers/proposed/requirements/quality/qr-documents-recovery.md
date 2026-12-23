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
  - scenario: "A file is deleted by mistake and the deletion is copied; the file is recovered from an earlier copy."
  - scenario: "DomusMind is restored from an older backup than Nextcloud; no document that was deleted or no longer shared can be asked about."
---

## Requirement

The household files, photos included, and what Nextcloud needs to open and share them MUST be copied every day to a server in a second home. Earlier copies MUST be kept, so that a deletion or a damaged file is not simply copied over the good one. The copies MUST NOT be readable by whoever takes the disk.

What DomusMind has read from the files does not need its own copy. It can be made again.

## Measurement

A real restore on another machine is run before the family depends on it, and its duration is recorded. How long earlier copies are kept is not agreed yet.
