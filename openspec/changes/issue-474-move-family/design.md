# Design

<!-- pdac-scope: none reason="Engineering design for a behaviour-preserving module move." -->

The Tasks move is the structural template. ADR-0023 governs assembly, Contracts, schema and DbContext ownership, ADR-0024 the analyzers and architecture tests, ADR-0026 the one-file endpoints, ADR-0010 the identifiers, ADR-0008 the event reactions and ADR-0002 the separation of authentication and member identity.

## Module and ports

`DomusMind.Modules.Family` owns the domain (`Family` and `FamilyMember` are internal; value objects and events stay public; the namespace stays `DomusMind.Domain.Family` so the event log infers the module), the use-case files, `FamilyDbContext` (schema `family`) and the port implementations. `FamilyId` and `MemberId` stay public in `DomusMind.Domain` as shared strongly typed identifiers, like `ResponsibilityDomainId`; Contracts expose plain `Guid` values (DMARCH004).

`DomusMind.Modules.Family.Contracts` holds `FamilyException` and `FamilyErrorCode` and three ports:

- `IHouseholdReader`: household members (with role, manager flag and optional account id), single-member lookups by member or account, a membership check and the household settings.
- `IFamilyQueries`: the authorized household reads (household, mine, members, timeline) that MCP, the OAuth controller and the assistant router call.
- `IMemberAccessInvitations`: invite and revoke a member access invitation for the access controller.

The module implements the household ports other modules already declared: `IHomeMembers` (Operation), `IDocumentFamilyMembers` and `IDocumentFamilyTimeZoneReader` (Documents) and `IHouseholdManagers` (Auth). `IFamilyTimeZoneSetupLock` moves to `DomusMind.Application.Abstractions.Persistence`; Infrastructure keeps its implementation because the lock spans the core and module tables.

## Persistence

The core migration `MoveFamilyToModule` removes the mappings with empty Up and Down bodies. The module migration `MoveFamilyIntoModuleSchema` creates schema `family` and moves `families` and `family_members` with `ALTER TABLE ... SET SCHEMA`; Down returns them in reverse order. `user_family_access` is an authentication table and stays in `public`.

`FamilyEventCommitParticipant` enlists `FamilyDbContext` on the event log connection and transaction, so a household write and its event log rows commit or roll back together, including the flows that also write the sign-in account.

## Endpoints

Each use-case file holds the command, the handler and `MapEndpoint`. Errors map through `FamilyEndpointErrors` to the status codes and bodies the controller produced. The old `[Authorize]` becomes `RequireAuthorization()`; the anti-forgery check on the time-zone route is covered by the global `BffRequestBoundary`.
