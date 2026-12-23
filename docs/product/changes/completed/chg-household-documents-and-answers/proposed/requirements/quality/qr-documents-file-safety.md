---
id: QR-DOCUMENTS-FILE-SAFETY
type: quality-requirement
title: "Files are checked for malware before they are read"
status: draft
quality-attribute: security
applies-to:
  - UC-TELEGRAM-IMPORT-DOCUMENT
  - UC-DOCUMENTS-CHOOSE-FOLDERS
verification:
  - scenario: "A harmless test file that scanners report as infected is uploaded to Nextcloud and sent to the bot; it is refused in both places and never read."
  - scenario: "The scanner is stopped; DomusMind reads no new file until it works again."
  - scenario: "A damaged file and a file that expands to an enormous size are rejected without stopping other work."
---

## Requirement

Every file MUST be checked for malware when it enters Nextcloud, whoever brings it. An infected file MUST NOT be kept. DomusMind MUST NOT read a file that could not be checked, for example because it is too big for the scanner or the scanner is stopped. DomusMind MUST read files with limited time, memory and permissions, because a scanner does not find everything, and MUST NOT run anything contained in them.

## Measurement

The scenarios above pass with the scanner that is really used. Somebody is told when the scanner stops or its signatures are not being updated.
