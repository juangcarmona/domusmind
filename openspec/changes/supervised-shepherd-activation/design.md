<!-- pdac-scope: cited -->
<!-- pdac:cite id="FR-SHEPHERD-CHILD-AGENDA" digest="sha256:c9b0e44ce26c39fac45aeb6e2cc6679eb1c4e762e20baa7de253c84c438350ff" -->

## Context

The owner approved the narrow Product Changes and ADR-0014 on 2026-12-13.
The single coordinated activation ledger records actual prerequisites separately.

## Decisions

Reuse existing settings/query/authorization slices. The nullable IANA field has
no automatic value or host fallback. Older clients preserve the established zone.
Only a current adult manager may update household settings. Grant metadata uses
OpenIddict entry validation plus current adult/child membership and the exact
registered Herd application; it exposes no general household read capability.
The private consent flow resolves only the authenticated adult's existing household.
Existing CSRF-protected grant revocation gains an adult-facing inspection page.
The deployment uses HerdOnly mode: no generic client registration/authorization
or broad-token MCP read, and household writes are refused at configuration validation.
Herd consumes the source zone and retains credentials outside agent containers.

## Risks and rollback

Independent review and current-head CI precede promotion. Preserve the existing
image, database and key recovery points. The zone migration is additive/nullable;
old binaries can run with the column retained. Revoke issued grants separately.
No synthetic test satisfies real activation, reading or revocation.


## Delegated timestamp projection

Native EventTime is civil time despite the legacy member DTO's UTC field name.
Convert only the selected-child MCP projection through the official household zone;
reject nonexistent/ambiguous native times. Keep imported actual instants and recover
imported all-day calendar labels using the stored provider timezone. Missing source
zone fails closed. Other reader timestamp values and native all-day representation
remain unchanged. Regression evidence includes source-sync timezone propagation.
