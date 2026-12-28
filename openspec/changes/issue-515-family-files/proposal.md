# Configured family files

<!-- pdac-scope: cited -->
<!-- pdac:cite id="BC-HOUSEHOLD-DOCUMENTS" digest="sha256:395583149e6ee3081b35d7b479f34b58a50a848823531323797a78651c3324b6" -->

## Why

The household uses a configured filesystem for file storage. Its internal platform volumes remain on the host's internal storage.

## What Changes

- Add a deployment setting for the family-files root and a marker to verify that it is available.
- Create the four root directories and reconcile personal directories from committed member state.
- Keep document identity and access enforcement in the Documents module.

## Impact

- Product Change: `CHG-LOCAL-FAMILY-FILES`.
- Architecture: [ADR-0030](../../../docs/architecture/09-architecture-decisions/ADR-0030-store-family-files-on-a-configured-filesystem.md).
- Delivery: [#515](https://github.com/juangcarmona/domusmind/issues/515).
