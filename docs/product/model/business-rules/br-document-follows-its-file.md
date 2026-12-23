---
id: BR-DOCUMENT-FOLLOWS-ITS-FILE
type: business-rule
title: "DomusMind forgets, updates and recovers with the file"
status: draft
applies-to:
  - BC-HOUSEHOLD-DOCUMENTS
uses-terms:
  - TERM-DOCUMENT
  - TERM-DOCUMENT-READINESS
---

## Rule

- A new file in a known folder is read without anybody asking.
- When a file changes, answers use only the new version. The old one can no longer support an answer.
- When a file is deleted, moved out of the known folders or no longer shared, DomusMind stops using it at once and removes what it had read. If the file comes back, it is read again.
- When a folder stops being known, all its documents are forgotten. The files stay where they are.
- If DomusMind cannot check the files, it does not answer from what it remembers. It says that the files are unavailable.
- Restoring a DomusMind backup MUST NOT bring back a document whose file is gone or no longer shared.

## Rationale

The family manages files in one place. Whatever they do there has to be enough.

## Examples

- Ana replaces the school menu. The next answer uses the new one.
- Juan deletes an old contract by mistake and recovers it from the bin. The bot can answer about it again.

## Exceptions

None.
