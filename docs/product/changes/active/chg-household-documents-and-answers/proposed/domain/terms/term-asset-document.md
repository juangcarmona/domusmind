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

The first release stores metadata and an authorized link/reference, not uploaded bytes. Its metadata is visible only to household members granted access explicitly to that document, subject also to the source content's access policy. An authorized member may remove an Asset Document association independently of the Asset and its retained history; this does not delete content held by the source storage provider. Uploaded files, their versions, audience, retention and deletion belong to Household Documents. An Asset may show an associated household document without owning it.
