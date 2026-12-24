---
id: ADR-0012
title: Supervise selected-child Shepherd activation
status: Accepted
date: "2026-12-13"
deciders: [Juan G. Carmona]
description: Bound the existing OAuth implementation to a supervised selected-child read-only pilot.
tags:
  - authentication
  - authorization
  - mcp
  - operations
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0012: Supervise selected-child Shepherd activation

Renumbered on 23 December 2026; formerly ADR-0014 (`docs/adr/0014-supervise-selected-child-shepherd-activation.md`). Content unchanged.

## Context

DomusMind beta.3 contains the named, revocable selected-child agenda grant, but
the inspected deployment has no verified HTTPS, persistent OAuth certificate
mounts or registered Herd client. Herd PR #22 is a reviewed connector candidate,
not an activated grant. The broader MCP Product Change and archived ADR-0013 remain
proposals. Canonical household settings mention timezone, while the implementation
does not yet persist that authority.

## Decision

For this pilot only, reuse the existing in-process OpenIddict implementation and
current adult/member authorization. Do not introduce a family member for the
agent, borrow a human password or activate a new identity-provider service.
Independently bind the named Shepherd grant to its authorizing adult, one
household, selected children, exact client/resource and agenda-only scope.
`HouseholdWrites` remains disabled.

Use the household's manager-controlled IANA timezone preference as authority for
local agenda dates. Persist and expose that source through the authorized
integration contract. Never substitute server, device or connector timezone.
The owner confirmed `Europe/Madrid` on 2026-12-13. It must be persisted through
the manager-authorized settings flow, never a hardcoded deployment default.

Keep issuer/resource and callback on verified private HTTPS. Persist separate TLS,
signing and encryption material outside writable container layers. Register the
exact private callback; receive its one-use code without logging the callback URL.
The adult authenticates, selects children and grants consent in DomusMind.

Qualify one bounded real read and then an adult revocation followed by a fresh
read denial with no family-content replay. Retain the grant revoked unless the
adult explicitly consents again. Only those real outcomes satisfy issue #387.

## Status and scope

The owner accepted this narrow product and activation decision on 2026-12-13. It does not accept the broader write-capable MCP
roadmap, grant consent, select children or certify an active service. The
[narrow Product Change](../../product/changes/completed/chg-shepherd-agenda-activation/change.md)
and [coordinated activation ledger](../../delivery/plans/issue-387-coordinated-activation.md)
retain their separate approval and runtime evidence.

## Consequences

The coordinating agent owns technical corrections in both repositories, including
private transport, client registration, callback preparation, checks and rollback.
The owner supplies the product/timezone decision; the adult supplies consent and
selected children through the private application. Implementation and synthetic
tests cannot replace either decision or live acceptance.

Rollback preserves images, configuration, database/key recovery material and
volumes. It never silently replays uncertain work, erases audit evidence or treats
restoring Herd as revocation of a DomusMind grant.
