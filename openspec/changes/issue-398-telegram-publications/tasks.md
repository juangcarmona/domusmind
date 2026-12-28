# Tasks

<!-- pdac-scope: none reason="Procedural implementation and evidence checklist for accepted periodic publication behavior." -->

## 1. Explicit authority and timing

- [x] 1.1 Add disabled job configuration and separately acknowledged current-manager enable/pause/revoke APIs, preserving scope and configuration fences.
- [x] 1.2 Implement IANA/DST/quiet-hour timing, strict future enablement, stable slot identity and durable local-date/scan fences.

## 2. Production and delivery

- [x] 2.1 Produce one bounded DailyAgenda result through the existing audience-safe projection, without human impersonation, history, inference or writes.
- [x] 2.2 Extend shared claims/outbox with execution-wide bounded known-rejection retries, server minimum, freshness/quiet cancellation and no uncertain resend.
- [ ] 2.3 Verify concurrent/repeated scans, restart, edits, revocation, DST, skipped late/quiet slots, cross-part retry budget and retention on real PostgreSQL/fake transport.

## 3. Verification

- [ ] 3.1 Pass full installed Lighthouse verification and user-pinned ProductShape model/OpenSpec/architecture checks; retain exact receipts and current-head forge review before merge.

Settings UI, protected node-home activation and genuine group/device receipt remain separate later gates. Herd compatibility does not assert a legacy send became DomusMind-authorized or durable.
