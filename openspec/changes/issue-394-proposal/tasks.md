# Tasks

<!-- pdac-scope: none reason="Documentation implementation checklist; accepted product behavior is cited in proposal.md, design.md and the canonical Telegram specification, which this change does not modify." -->

## 1. Establish the architecture contract

- [x] 1.1 Complete the OpenSpec proposal and design against the accepted Telegram specification; verify the capability inventory and preserve host metadata with `skip_specs: true`.
- [x] 1.2 Document target boundaries, application slices, record ownership and a Proposed ownership/transport ADR in canonical ArcShape sections; verify links and distinguish proposed from implemented behavior.

## 2. Make authorization and recovery implementable

- [x] 2.1 Document pairing, whole-audience assurance, history-free context, grants, polling handover and deployment failure closure; verify each accepted Telegram security/privacy scenario has a named implementation seam.
- [x] 2.2 Document occurrence identity, restart claims, outbox/retry/splitting, migration and retention; verify the behavior-to-test matrix covers DST, concurrency, revocation and ambiguous delivery.

## 3. Verify the complete documentation candidate

- [ ] 3.1 Run the policy checks and relevant product, architecture, citation, diagram and Markdown checks; retain exact terminal receipts and a generated reader report under `/output/evidence/`.
- [x] 3.2 Complete human-writing and source/evidence comparison reviews, record the retrospective and prepare the final delivery assessment; verify completed tasks match delivered artifacts and observed checks.

Verification note: the required commands were attempted and strict plan validation passed. Architecture/link/citation/diagram/Markdown, corrected product/overlay/OpenSpec, web build/lint/62 tests and public-site build passed. Full `npm run verify` stopped at .NET initialization before the build completed or backend tests ran; task 3.1 remains incomplete until the workflow maintainer restores the supported worker and obtains a complete passing run. The optional reader screenshot was unavailable with the browser sandbox intact; no screenshot or runtime acceptance is claimed. Exact receipts remain in the Actions evidence, not in this source tree.

## Workflow follow-up

- Owner reviews the Proposed ADR and exact implementation PR; independent host checks and forge CI remain separate.
- Subsequent Telegram children implement the named slices and observe live transport, audience, provider and restart acceptance before enablement.
- Archive after repository review requirements are satisfied; do not treat this plan as merge or deployment approval.
