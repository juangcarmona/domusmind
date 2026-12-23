---
id: FR-SHEPHERD-CHILD-AGENDA
type: functional-requirement
title: Enforce named selected-child agenda grants
status: draft
derived-from:
  - UC-AUTHORIZE-SHEPHERD-CHILD-AGENDA
verification:
  - scenario: A real consent grants only selected-child agenda reads and the exact client and resource.
  - scenario: A fresh read after actual adult revocation exposes no family payload or cached replay.
  - scenario: Wrong member, household, expiry, lost adult authority and every write are denied.
---

## Requirement

This requirement applies to Elephant, the agent that earlier definitions call Shepherd.

DomusMind MUST independently validate the current adult-delegated named grant,
client, resource, household, selected child members, scope and expiry for every
request and renewal. The adult MUST be able to inspect and revoke that grant.
The first scope MUST be only mcp.agenda.read with explicitly consented offline
refresh; it MUST NOT authorize broad household reads or any household write.
The official household setting MUST govern local agenda dates and times; an
unconfigured zone MUST prevent a relative-date answer. Consent MUST occur in the
authenticated private application, not through shared passwords or chat. Audit
metadata MUST omit credentials and raw family content. Real read and real revocation
acceptance MUST be recorded separately from source tests and deployment.

## Rationale

The motivating question needs selected-child evidence and adult control rather
than an unrestricted agent identity or household replica.
