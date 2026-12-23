---
id: FR-ASSETS-REFERENCE-DOCUMENTS
type: functional-requirement
title: Associate authorized paperwork with an asset
status: active
derived-from:
  - UC-ASSETS-REGISTER-AND-ORGANIZE
  - UC-ASSETS-COMPLETE-OBLIGATION
verification:
  - scenario: "An authorized member can find and separately remove an asset's document metadata and authorized link; an unauthorized member cannot view the metadata or source content; there is no upload."
---
## Requirement

An authorized member can add, discover and separately remove document metadata and authorized links/references associated with an Asset. Metadata of a link written by hand is visible only to household members explicitly granted access to it. For a document that DomusMind knows, BR-DOCUMENT-WHO-MAY-ASK decides. Opening the reference additionally requires source-content authorization. Removing the association does not delete external source content or the Asset's read-only history. Household Assets does not upload or store files.

## Rationale

Invoices, warranties, policies and service reports are useful only when findable without widening access to sensitive household information.
