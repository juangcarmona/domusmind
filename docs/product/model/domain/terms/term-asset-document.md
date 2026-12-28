---
id: TERM-ASSET-DOCUMENT
type: domain-term
title: Asset Document
status: active
defined-in: BC-HOUSEHOLD-ASSETS
---
## Definition

Metadata and an authorization-bound reference to paperwork relevant to an Asset, such as a warranty, invoice, policy, manual or inspection report.

## Distinguish From

Document metadata and association are distinct from binary file storage. A reference must not bypass the source file's access policy.

## Usage

An Asset Document is either a document that DomusMind knows (TERM-DOCUMENT), connected by its description or by a member, or a link written by hand to something elsewhere. A known document and its description are visible only to those who may learn from it (BR-DOCUMENT-WHO-MAY-ASK). A link written by hand is visible only to household members granted access to it explicitly. An authorized member may remove an Asset Document association independently of the Asset and its retained history; this does not delete content held by the source storage provider. Household Assets stores no files.
