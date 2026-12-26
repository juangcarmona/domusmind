# Proposal

<!-- pdac-scope: none reason="Assembly and persistence ownership change; the Family product behaviour remains unchanged." -->

## Why

Move the existing Family bounded context (the household, its members and its settings) under ADR-0023, ADR-0024, ADR-0025 and ADR-0026, using the Tasks, Calendar and Responsibilities moves of issue #474 as the pattern. The product owner is `BC-FAMILY`; its behaviour and HTTP contract remain authoritative. No Product Change or OpenSpec requirement is proposed.

## Scope

- Create `DomusMind.Modules.Family` and `DomusMind.Modules.Family.Contracts`. Responsibilities, Calendar, Chats, Telegram, Auth, Operation, Documents, MCP and the access controller consume household data, so the Contracts assembly holds the ports they use.
- Move the `Family` and `FamilyMember` aggregates, their value objects and events, twenty-one use cases, the EF mappings and the tables `families` and `family_members` into schema `family` with `FamilyDbContext` and its own migration history.
- Keep the routes, verbs, authorization, request and response models and error bodies of `/api/families`; `FamiliesController` becomes one-file Minimal API use cases.
- Replace the household ports owned by other modules (`IHouseholdMemberReader`, `ICalendarHouseholdReader`, `IChatHouseholdMembers`) with `IHouseholdReader`, and the direct dispatch of Family queries from MCP, the OAuth controller and the assistant with `IFamilyQueries`; the access controller uses `IMemberAccessInvitations`.
- Keep authentication in the core: `auth_users`, `user_family_access` and credential tables stay in `public`; a member keeps only the identifier of its account (ADR-0002).
- Remove `Family` from `architecture/modules-not-yet-moved.txt` and update architecture sections 05, 08, 10 and 11.

## Open gaps at proposal time

- The invitation and provisioning flows write the sign-in account (core) and the household aggregate (module) in one event log transaction. The commit participant covers this; the coupling stays and is recorded.
- Raw SQL row locks in Infrastructure reach the `family` schema directly.
- Telegram code in `DomusMind.Application` (Chats is not moved) uses the Family Contracts port but keeps its own core-context transactions.
- The moved tables keep their historical column names; no column or data change is made.
- A production data-copy rehearsal needs an operator-owned backup and stays an explicit deployment gate.
- Other open move pull requests conflict on the core snapshot and must be merged one at a time.
