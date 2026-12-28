---
id: FR-DOCUMENTS-KNOW-FOLDERS
type: functional-requirement
title: "Know the files in the chosen folders"
status: draft
derived-from:
  - UC-DOCUMENTS-CHOOSE-FOLDERS
  - BR-DOCUMENT-FOLLOWS-ITS-FILE
  - BR-DOCUMENT-WHO-MAY-ASK
verification:
  - scenario: "A PDF is dropped in a known folder from a computer; it can be asked about with no other step."
  - scenario: "A file is replaced, deleted, recovered from the bin and moved out of the known folders; the answers follow each change."
  - scenario: "A scanned PDF, a photo of a school letter, a Word file, a spreadsheet and a text note are read."
  - scenario: "A photo collection outside the known folders is never opened by DomusMind."
  - scenario: "A folder stops being known; no answer uses its files, and the files are intact."
uses-terms:
  - TERM-KNOWN-FOLDER
  - TERM-DOCUMENT
---

## Requirement

DomusMind MUST let household managers choose family folders and each member choose folders of their own, and MUST read only those. It MUST notice new, changed, deleted, recovered and moved files without anybody asking. It MUST understand PDF files, including scans, photos of paper, Word, spreadsheet and similar office files, and plain text and Markdown notes.

A file of another kind stays in the configured family storage and is listed as not understood.

## Rationale

Putting a file where it belongs should be all the work there is.
