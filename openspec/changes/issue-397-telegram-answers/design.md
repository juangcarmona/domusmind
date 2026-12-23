# Design

<!-- pdac-scope: cited -->

## Decisions

- Explicit grant creation records the current authenticated manager, pairing generation, selected capabilities/resources, read zone, expiry and acknowledged disclosure revision. Existing active grants must be revoked before a new grant is issued; revoked IDs never reactivate.
- Recheck current sender, manager, full audience, scope, lease epoch and route disclosures before source reads/production and every delivery part. The provider router verifies the exact disclosed route snapshot before it calls an adapter, including fallback targets.
- Direct answers use the same bounded typed projection as future DailyAgenda publications. Inferred requests have no conversation turns, no write tools and CanStageProposal=false. Unknown private sources are never broad-query fallbacks.
- BR-LISTS-PRIVATE-LIST requires shared creation by default; all existing SharedList.Create paths are household-owned and offer no privacy option. The explicit Shared migration default follows those sources. The new field and default-deny group filter prepare safe reads; actor rules, private-list ownership/change/resharing UI and personal-Agenda semantics remain unresolved product work.
- The actual outgoing assistant schema regression must fail on the original malformed properties map and pass after moving root required/additionalProperties to the root. Preserve every nullable proposal field and strictness.
- Separate remote proof preparation from its short fenced commit, preserving atomic nonce observation/checkpoint without holding a database transaction across Bot API calls. This repairs a review finding in the preceding ingress implementation.
- API-hosted production/delivery share the polling process identity because payload keys are process-local. Claim once before production and once before send, commit protected immutable parts, erase input after production and all bodies terminally. Interruption never permits inference replay; ambiguous send acceptance closes uncertain.
- Keep all Bot API content plain text with previews disabled, bounded grapheme-safe parts and no HTTP retry handler. Interactive transport retry budget is zero; publication retry/scheduling extends the same delivery boundary in #398.

## Migration Plan

Generate the migration with EF against the running isolated PostgreSQL fixture. The List visibility addition uses the accepted Shared default. Protected execution content is operationally transient and excluded from logical export; process-only keys are never backed up. Deployment and real-group reception remain separately qualified.

<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:a294f22e55a20d7123ebccca3279342b8b4cf8c35bc3307a1389038b1a1b7304" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba" -->
<!-- pdac:cite id="BR-LISTS-PRIVATE-LIST" digest="sha256:3abb807bc880d14d6be3facf80712c5e4502a54cab913298a4b7d4a18020505b" -->
<!-- pdac-drift ids="BR-TELEGRAM-CLOSED-AUDIENCE, FR-TELEGRAM-REPLY, QR-TELEGRAM-PRIVACY, BR-LISTS-PRIVATE-LIST" summary="This delivered change follows the earlier Telegram contract; CHG-PLATFORM-CONSOLIDATION and CHG-PLATFORM-AGENTS-AND-OPERATIONS changed it, and the drift markers in openspec/specs/telegram/spec.md list the differences" -->
