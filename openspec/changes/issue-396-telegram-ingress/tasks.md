# Tasks

<!-- pdac-scope: none reason="Procedural implementation checklist for the accepted Telegram behavior." -->

## 1. Ingress and authority

- [x] 1.1 Implement and verify single-owner leases, epoch/time-floor recovery and transactional checkpoint/identity observation.
- [x] 1.2 Implement original-text entity classification, fresh invocation admission and process-local protected execution bodies.
- [x] 1.3 Implement fail-closed polling conflicts, continuous membership evidence and bounded retention/recovery.

## 2. Verification and delivery

- [x] 2.1 Verify UTF-16 middle mentions, ordinary-message query/storage exclusion, replay/concurrent owners, membership changes and expired/revoked authority on real PostgreSQL and fake HTTP.
- [x] 2.2 Pass installed Lighthouse verification and user-pinned ProductShape checks.

Verification: full `npm run verify` exited 0 on 2026-12-14 (991 backend tests with real isolated PostgreSQL, 62 web tests, builds/lint and product/architecture checks). Separate required ProductShape 0.22.0 model/OpenSpec/architecture checks exited 0. All 52 Telegram cases passed, including 31 added by this slice.

Exact-head forge CI and delegated maintainer review remain merge gates recorded on the PR; deployment and live human reception are separate later gates.
