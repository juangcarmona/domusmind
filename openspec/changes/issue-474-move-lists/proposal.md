# Proposal

<!-- pdac-scope: cited -->

## Why

Move Lists under ADR-0023, ADR-0024, ADR-0025 and ADR-0026 while preserving its existing product behavior and public API. Lists owns reusable lists and their items. <!-- pdac:cite id="UC-LISTS-CREATE-LIST" digest="sha256:82df9acf755674420aae2f412b71663853188987c855c12931e78c38a4db8f4d" -->

Private-list visibility and disclosure remain governed by the product model. <!-- pdac:cite id="BR-LISTS-PRIVATE-LIST" digest="sha256:3abb807bc880d14d6be3facf80712c5e4502a54cab913298a4b7d4a18020505b" -->

## What changes

- Move the Lists aggregate, handlers, persistence, and endpoints into `DomusMind.Modules.Lists`, with `lists` as its database schema.
- Add `DomusMind.Modules.Lists.Contracts` for consumers in Agenda, Family, Chats, Inbox, Meal Planning, MCP, and other modules. Consumers must not query Lists tables through the core context.
- Preserve the existing `/api/shared-lists` routes, verbs, authorization, JSON models, realtime notifications, and domain-event reaction to shopping-list requests.
- Move `shared_lists` and `shared_list_items` by schema transfer with a reversible migration that preserves rows and constraints.
- Remove Lists from the unmoved-module baseline and update architecture sections 05, 08 and 11.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None. This is a physical move without a behavior-spec delta.

## Open gaps at proposal time

Every item below depends on code or verification not yet written:

- Define Contracts read and command ports for direct consumers, including the privacy-filtered Telegram projection, Agenda temporal items, Inbox proposal execution, and shopping-list derivation.
- Replace direct `SharedList` and `ListItem` references and core-context queries outside Lists.
- Move Telegram shopping reads and the explicit `shared_lists` row lock behind Lists-owned Contracts ports; preserve grant filtering and the atomic write path.
- Replace the Lists shopping-list subscriber's direct Meal Planning table reads with a Meal Planning Contracts port while preserving idempotency and item derivation.
- Move each use case into a single file with its Minimal API endpoint; preserve OpenAPI and realtime behavior.
- Register handlers and validators in the module, retain the ADR-0025 dispatcher chain, and keep the event reaction registered.
- Add the Lists DbContext, design-time factory, module migration and no-drop core migration; decide and test the treatment of every cross-schema foreign key found in the generated migration.
- Test migration Up and Down on PostgreSQL with synthetic rows, endpoints and architecture boundaries.
- Run the required build, full test suite and documentation validators.
- Rehearse a production-data copy with a backup and rollback before deployment; this is an operator step.

The accepted ADRs provide the boundary and migration approach. No new business rule is proposed.
