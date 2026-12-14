# Tasks

<!-- pdac-scope: none reason="Implementation checklist; accepted product behavior is owned by the existing Telegram specification." -->

## 1. Durable pairing and identity proofs

- [ ] 1.1 Add pairing, binding, challenge and audit records with additive migration and database constraints; verify migration, uniqueness and restart behavior on PostgreSQL.
- [ ] 1.2 Implement authenticated manager pairing and self-service identity proof, including challenge expiry, atomic consumption and revocation; verify wrong-household, other-user, replay and concurrency cases through application boundaries.

## 2. Audience and transport boundaries

- [ ] 2.1 Implement typed original-message control observations and fail-closed roster and membership evidence; verify outsider, public group, anonymous sender and lost-stream scenarios with fake transport evidence.
- [ ] 2.2 Implement protected, disabled-by-default Bot API transport and redacted management health; verify no credential exposure and numeric ID serialization at the authenticated API boundary.

## 3. Integration verification

- [ ] 3.1 Run policy checks and required .NET build and tests, including PostgreSQL persistence and concurrent proof tests; retain terminal receipts and map product scenarios to executable results.

## Workflow follow-up

- Later ingress and delivery slices must recheck current audience and revocation before reads and each send; independent runtime and human acceptance remain separate.
