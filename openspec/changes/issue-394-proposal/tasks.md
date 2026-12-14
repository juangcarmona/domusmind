# Tasks

<!-- pdac-scope: none reason="Documentation implementation checklist; accepted product behavior is cited in proposal.md, design.md and the canonical Telegram specification, which this change does not modify." -->

## 1. Establish the architecture contract

- [x] 1.1 Complete the OpenSpec proposal and design against the accepted Telegram specification; verify the capability inventory and preserve host metadata with `skip_specs: true`.
- [x] 1.2 Document target boundaries, application slices, record ownership and the ownership/transport ADR in canonical ArcShape sections; verify links and distinguish accepted architecture from implemented behavior.

## 2. Make authorization and recovery implementable

- [x] 2.1 Document pairing, whole-audience assurance, history-free context, grants, polling handover and deployment failure closure; verify each accepted Telegram security/privacy scenario has a named implementation seam.
- [x] 2.2 Document occurrence identity, restart claims, outbox/retry/splitting, migration and retention; verify the behavior-to-test matrix covers DST, concurrency, revocation and ambiguous delivery.

## 3. Verify the complete documentation candidate

- [ ] 3.1 Run the policy checks and relevant product, architecture, citation, diagram and Markdown checks; retain exact terminal receipts and a generated reader report under `/output/evidence/`.
- [x] 3.2 Complete human-writing and source/evidence comparison reviews, record the retrospective and prepare the final delivery assessment; verify completed tasks match delivered artifacts and observed checks.

Verification note: In the earlier worker session, full `npm run verify` stopped at .NET initialization before the build completed or backend tests ran; that failure remains part of the record. Independently, host evidence from run `49187353967` reports `exitCode: 0` for `check-1.json`, `check-2.json` and `check-3.json`; `check-2.json` ran the complete `npm run verify`. These are separate runs and do not erase the worker failure. For this correction, `npm ci --ignore-scripts`, a complete `npm run verify`, strict implementation-plan validation and the ArcShape reader build each completed with exit code 0; receipts are in `/output/evidence/commands/`. The current head still requires the host's independent verification before task 3.1 can be marked complete. The optional reader screenshot was unavailable with the browser sandbox intact; it is not an acceptance criterion, and no screenshot or runtime acceptance is claimed.

## Workflow follow-up

- Independent host checks for the current correction and forge CI remain separate; this review did not accept the final PR or authorize skipping checks.
- Subsequent Telegram children implement the named slices and observe live transport, audience, provider and restart acceptance before enablement.
- Archive after repository review requirements are satisfied; do not treat this plan as merge or deployment approval.
