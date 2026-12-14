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

<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:cd117a6242ad1a1c679070396eb8caa114765cb54786ffeae0681212f8f0d64c" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:ce06f74ab85e07fd4d579e98cdba1e79c91bd5f58ddea665b2217622547cae3b" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:8de73508423e3872f1d1d09e585e5057b1e90ce9acf1a53fd953d4c7837150a4" -->
<!-- pdac:cite id="BR-LISTS-PRIVATE-LIST" digest="sha256:27f8133a3b62fe78be068c439804784048af6cb561af6fc59443a1170b51b904" -->
