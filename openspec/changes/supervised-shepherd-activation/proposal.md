<!-- pdac-scope: cited -->
<!-- pdac:cite id="FR-SHEPHERD-CHILD-AGENDA" digest="sha256:7ef8f288d6a2e0b72196fea88cc74154ba22b0f0566d861f107b2035ebd3e914" -->

## Why

The owner approved the supervised selected-child read-only pilot, but current
production has neither a persisted official household zone nor a usable private
connector enrollment path. A merged connector does not prove access.

## What Changes

Persist and expose the manager-controlled IANA setting; resolve the authenticated
adult's household inside the consent flow; expose only the current Herd grant to
its validated agenda-only bearer; provide private grant inspection/revocation.
Coordinate HTTPS, persistent keys, exact registration and rollback with Herd.

## Capabilities

### New Capabilities
- `shepherd-activation`: supervised selected-child agenda authorization and official zone.

### Modified Capabilities

None. The additive setting follows the approved household settings boundary.

## Impact

Family settings contracts, handlers, nullable EF migration, settings UI, OAuth and
MCP adapters, focused authorization tests and private deployment preparation.
No household write capability, automatic consent or inference change.
