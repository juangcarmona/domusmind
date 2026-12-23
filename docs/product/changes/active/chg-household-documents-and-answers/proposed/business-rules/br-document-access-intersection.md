---
id: BR-DOCUMENT-ACCESS-INTERSECTION
type: business-rule
title: Document access requires both household and document authorization
status: draft
uses-terms:
  - TERM-DOCUMENT
  - TERM-DOCUMENT-ACCESS-POLICY
---

## Rule

Current household membership and current document policy intersect for every discovery, original, citation and agent answer. New family documents belong to the family: current active members, including later members, may read them while whole-family sharing is enabled. Existing active Adult managers administer these family documents and retain access after a restrictive reader change. The uploader is provenance, not an irrevocable reader of a restricted family document.

An administrator can restrict a family document to selected active readers. Ordinary members, including the uploader, lose access when excluded. Existing private and explicit-grant records retain their prior owner/reader policy; this proposal does not publish them or give managers a blanket legacy-private bypass. Context associations do not grant document access.

Deleted documents are excluded immediately. Current database policy is intersected with retained permission restrictions during recovery; a ledger alone never grants access. Failed or pending withdrawal cannot authorize an original or future answer.

## Rationale

Family knowledge should be usable without per-file setup while deliberate restrictions and old private material remain protected. Administration uses the existing family manager role rather than another household role.

## Examples

- A newly joined member can read a whole-family menu, but not a restricted contract.
- A parent administers a family PDF uploaded by a child, including revoking that child's reading access.
- An Asset remains visible while an unauthorized associated Document and its metadata remain absent.
- An older database restore cannot bypass a later deletion or reader revocation.

## Exceptions

Family administrators retain administration/read authority for family-owned documents. This exception does not transfer to an adult's legacy private files or another household, and never overrides deletion.

Household managers can also read a document that is private to a member with the Child role, as the platform rule on children's information says. The document stays private to everyone else.
