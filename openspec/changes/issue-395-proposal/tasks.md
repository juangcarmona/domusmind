# Tasks

<!-- pdac-scope: none reason="Implementation checklist; accepted product behavior is owned by the existing Telegram specification." -->

## 1. Durable pairing and identity proofs

- [x] 1.1 Add pairing, binding, challenge and audit records with additive migration and database constraints; verify migration, uniqueness and restart behavior on PostgreSQL.
- [x] 1.2 Implement authenticated manager pairing and self-service identity proof, including challenge expiry, atomic consumption and revocation; verify wrong-household, other-user, replay and concurrency cases through application boundaries.

## 2. Audience and transport boundaries

- [x] 2.1 Implement typed original-message control observations and fail-closed roster and membership evidence; verify outsider, public group, anonymous sender and lost-stream scenarios with fake transport evidence.
- [x] 2.2 Implement protected, disabled-by-default Bot API transport and redacted management health; verify no credential exposure and numeric ID serialization at the authenticated API boundary.

## 3. Integration verification

- [x] 3.1 Run policy checks and required .NET build and tests, including PostgreSQL persistence and concurrent proof tests; retain terminal receipts and map product scenarios to executable results.

## Workflow follow-up

- Later ingress and delivery slices must recheck current audience and revocation before reads and each send; independent runtime and human acceptance remain separate.

Implementation note: the native worker delivered the plan only. The owner-delegated supervisor supplied the production implementation and executable PostgreSQL/wire/API tests on the same PR. No native planning-only result is represented as code verification. Continuous polling remains #396; the production stream-evidence provider deliberately reports unverified until that slice.

Verification: the owner-delegated maintainer ran the full installed Lighthouse `npm run verify` suite against the implemented candidate with isolated real PostgreSQL (exit 0, 2026-12-14). This includes .NET Release build/all tests, web build/lint/tests, public build and product/architecture checks. Forge CI and installed-runtime acceptance remain separate later gates.
