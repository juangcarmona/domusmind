---
id: BR-DOCUMENT-REPLACEMENT-PRESERVES-HISTORY
type: business-rule
title: Replacing a managed file does not silently erase its prior version
status: draft
uses-terms:
  - TERM-DOCUMENT
  - TERM-DOCUMENT-VERSION
---
## Rule

Replacing the file for the same logical Document creates a new immutable version, which becomes the only current one. Earlier bytes are retained subject to the accepted retention policy. Members have no history browser, and an old citation never opens different content. A renewed or separately issued document with a distinct validity period should be represented as a new Document that can identify the prior Document it supersedes. Deletion is a separate explicit lifecycle action; it is not an implicit file replacement and does not introduce an archive screen.

## Rationale

Households may need prior insurance periods, corrected invoices or warranty evidence. Destructive overwrite makes those facts unavailable and obscures what changed.

## Examples

- Re-uploading a clearer scan of the same invoice creates a replacement version.
- A renewed car policy is a new record linked as superseding the expired policy rather than erasing its coverage dates.

## Exceptions

An authorized administrator can explicitly delete a family document. It immediately becomes unavailable while original purge and permanent search-source retirement retry durably. There is no recoverable trash or document archive; retention of operational backups and access to superseded replacement bytes remain separate decisions.
