# Proposal

<!-- pdac-scope: cited -->

## Why

Move Calendar under ADR-0023, ADR-0024, ADR-0025 and ADR-0026 while preserving its existing product behavior and public API. Calendar owns plans, timeline notes, read-only subscriptions and member-scoped external calendar connections. <!-- pdac:cite id="UC-CALENDAR-SCHEDULE-PLAN" digest="sha256:49424b92fd90f39819f0a4cb4637214cb34741972c3990484a2ee8bede16ba17" -->

## What changes

- Move the Calendar aggregates, handlers, persistence, the Microsoft Graph adapter, the external-calendar refresh worker and the endpoints into `DomusMind.Modules.Calendar`, with `calendar` as its database schema.
- Add `DomusMind.Modules.Calendar.Contracts` for consumers in Agenda, Family, Chats, Telegram, Inbox, Lists, MCP and other modules. Consumers must not query Calendar tables through the core context.
- Preserve the existing `/api/events`, member agenda, external-calendar and subscription routes, verbs, authorization and JSON models.
- Move the seven Calendar tables by schema transfer with a reversible migration that preserves rows and constraints.
- Remove Calendar from the unmoved-module baseline and update architecture sections 05, 08, 10 and 11.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None. This is a physical move without a behavior-spec delta.

## Open gaps at proposal time

Every item below depends on code or verification not yet written:

- Define Contracts read and command ports for direct consumers: Plans, Timeline Notes and imported entries for the Family read models, Telegram, the assistant, Inbox and Lists; plan scheduling and queries for Telegram, the assistant and MCP.
- Replace direct `CalendarEvent`, `TimelineNote` and external-entry references and core-context queries outside Calendar, including the Lists reference reader's Calendar lookup.
- Give Calendar its household facts (member existence and names) through a port, because Family has not moved.
- Move each use case into a single file with its Minimal API endpoint; preserve OpenAPI behavior.
- Register handlers in the module, retain the dispatcher chain, and keep the background worker and job source registered.
- Add the Calendar DbContext, design-time factory, module migration and no-drop core migration; decide and test the treatment of every cross-schema foreign key found in the generated migration.
- Test migration Up and Down on PostgreSQL with synthetic rows, endpoints and architecture boundaries.
- Run the required build, full test suite and documentation validators.
- Rehearse a production-data copy with a backup and rollback before deployment; this is an operator step.

The accepted ADRs provide the boundary and migration approach. No new business rule is proposed.
