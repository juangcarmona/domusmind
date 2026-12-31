# Candidate contract for Yaker

For review by **juangcarmona/yaker**, GitHub ID **1501678148**, at `b64b7c78aeaf868ea4b87c2a16414c796b27b6e0`. DomusMind is **juangcarmona/domusmind**, GitHub ID **1176806574**, at `a3a7b3004c65b05cb65a1ec3fe7f17ec418e86a7`. This proposal follows the authenticated web upload and recovery pilot. The current [development integration](yaker-development.md) uses split service grants and a domain-wide reader.

## Identity, revision and citation

| Field | Candidate semantics |
| --- | --- |
| Consumer and domain | Derive consumer from the authenticated service grant. Scope the domain to an approved environment and collection. Keep household and development or research domains separate. |
| `sourceKey` | `document-<opaque-id>` stays stable through title, URL, audience and revision changes. Its full identity is consumer, domain and key. Never reuse a retired key for a new Document. |
| `revision` | Immutable opaque identifier of the exact published text and its citation map. DomusMind associates it with the original file version and extraction profile. Re-extraction that changes text or citations requires a new publication revision. |
| `expectedRevision` | Writer precondition on replacement and withdrawal. Conflict triggers reconciliation with the current authoritative DomusMind state. A late job cannot reactivate a superseded revision. |
| `reference` | Optional opaque publication metadata. Yaker can return `null`. If DomusMind supplies a locator at publication, use an authenticated application locator free of storage paths, external URLs, temporary credentials, titles and names. The search consumer ignores this field when resolving a citation. |
| Passage | Return `sourceKey`, `revision`, `reference`, `startLine`, `endLine` and authorized text. DomusMind maps line ranges to PDF pages using a map stored with the exact indexed revision. Use one-based inclusive lines in the exact text submitted to Yaker. Agree normalization before constructing the map. Unmapped evidence stays out of the result. |

Continue using the domain source and operation APIs for publish, status and withdrawal. Idempotency follows the exact key and revision. An ambiguous publication is reconciled with operation and active revision state before a retry. Optional content indexing sends only explicitly enrolled derived text. External references stay metadata-only in this pilot.

## Search scope and revalidation

DomusMind resolves the signed-in member and current household. It intersects active membership, document read permission, current source authorization, opt-in and active non-withdrawn revision. It intersects contextual-target access if search is scoped to an Asset. It sends the resulting pairs server to server using the approved reader. A caller cannot supply their own pairs or choose another consumer or domain.

Use the dedicated candidate route `POST /v1/domains/{domain}/search/restricted` from [Yaker #6](https://github.com/juangcarmona/yaker/issues/6) and the synthetic transport verified at `7c1fd88ea22a81e10a6fae097f008bb1880b5bff`. An older server must fail with an unavailable route. Its ordinary search can ignore extra fields.

```json
{
  "query": "¿Qué hay de primero?",
  "mode": "text",
  "limit": 5,
  "sourceRevisions": [
    { "sourceKey": "document-8390b126-1ee3-49db-b179-68714c6db2f2", "revision": "publication-2" }
  ]
}
```

A restricted collection requires the field and a service reader granted both `read` and `assert-source-scope`. An explicit empty scope within the request budget returns zero results without embeddings. Yaker enforces two independent limits in the candidate.

| Budget | Current candidate behaviour |
| --- | --- |
| Supplied source/revision pairs | At most 256 entries counted before duplicate collapse. Missing, null, malformed or too many entries returns `422 invalid_source_scope`. |
| Serialized request body | At most 65,536 bytes (64 KiB) of the entire UTF-8 JSON request as sent. At 65,537 bytes the candidate returns `413 source_too_large`, even with an empty scope. |

The consumer checks the pair count and the actual serialized size, including JSON escaping and request fields. A scope within the pair limit can still exceed the byte limit. Surface `413 source_too_large` as a request size limit and `422 invalid_source_scope` as invalid scope. Treat both as non-retryable for that request and return no evidence. Review the budgets and over-limit user experience with the deployed profile. Truncation, unscoped fallback and fan-out would change the semantics and require a separately agreed contract.

Discard unknown, stale and withdrawn pairs without revealing which exist. Apply both domain isolation and exact scope **before** selecting text or semantic candidates, ranking, reranking and result limits. Existing uniform collections keep their current behavior. The ordinary route must deny reads against a restricted collection. Treat an unavailable restricted route as unavailable search.

DomusMind first checks that the exact returned pair was in the authorized request scope. It then resolves that pair within the configured collection against its own current document metadata, file version and immutable revision map. A nullable or populated Yaker `reference` has the same handling. Build any citation or authenticated download link from DomusMind’s resolved identity and mapped pages. If the pair, source authority, or complete one-based line range cannot be resolved, or if the permission or active revision changed in flight, omit the entire passage and citation before rendering. Downloads recheck the same authority independently. Dropped results never contribute to generated answers or contextual counts. Revocation takes effect at this boundary even while Yaker’s index converges. Reconcile withdrawals and active versions before reopening search after restore.

## Review and acceptance

Agree the version negotiation, member-scope size and latency budget, expiry and operation conflict semantics, and line-to-page contract. Prove an allowed Spanish near match survives an excluded exact match in both search modes, empty and missing scope differ, and a same key in another domain never appears. Replace the menu and verify a stale pair returns no text. Revoke a read while a result is in flight and show that DomusMind drops it. Restore Yaker from before a withdrawal and verify reconciliation before any reader resumes.

Candidate authority references are [Yaker’s current isolation rule](https://github.com/juangcarmona/yaker/blob/b64b7c78aeaf868ea4b87c2a16414c796b27b6e0/docs/product/model/business-rules/br-isolation.md) and archived [DomusMind ADR-0017](../architecture/09-architecture-decisions/archive/ADR-0017-own-documents-and-project-search.md). No wire field or activation is approved by this proposal.

## Local conformance example

[Fixture v1](fixtures/yaker-restricted-search.v1.json) reuses the four count/byte boundary cases and the nullable hit from Yaker's `src/engine/tests/fixtures/restricted-search/http-contract.v1.json` at `7c1fd88ea22a81e10a6fae097f008bb1880b5bff`. The corresponding runtime view is `docs/architecture/06-runtime-view/restricted-source-search.md` at that revision. The DomusMind tests use the published error codes and verify that a nullable reference still resolves through a locally authorized revision map. The request asserts the exact enrolled publication revision permitted to synthetic member B. The returned line is mapped to page 1 of the managed menu's exact file version. When the fixture revokes access after search and before projection, the result contains no passage, link or page hint. Replacement or an unmapped line also suppresses the citation. A missing restricted route returns unavailable and the fixture counts only the one restricted call.

Run `node --test scripts/household-integration-contracts.test.mjs` from the repository root. The fixture supplies the browser-facing result under a test double. The current production adapter still serves the existing uniform-collection contract. Yaker needs to preserve the dedicated route and exact pair, and agree the size budget, line normalization and failure behavior before the consumer promotes restricted search.

## Synthetic runtime pilot

The authenticated owner enrolls the current PDF explicitly. Before publication, DomusMind verifies the restricted route and assertion grant with an empty scope. Originals and external URLs stay in DomusMind. The pilot uses the text layer via the pinned PdfPig extraction profile, LF and Unicode NFC. It records the PDF revision, extraction profile, text digest and one-based page number for each line. The derived text is limited to 64 KiB and 120 pages. A PDF with no extractable text returns an explicit empty-text error.

DomusMind stores the exact publication revision and expected active revision before the network call. An interrupted response can be reconciled by repeating the same enrollment while the original is current. Replacement excludes the previous revision from search immediately and requires a new enrollment. Withdrawal removes the source from DomusMind's eligible scope before contacting Yaker. When the publication receipt was lost, DomusMind requires `204` with `Yaker-Withdrawal-Semantics: revision-retirement-v1` for the same exact source and revision. An older response without that confirmation leaves the source in withdrawal and out of every request. Retry that same withdrawal after a compatible update. A confirmed withdrawal allows the same PDF to be enrolled under a new publication revision. Restore with a compatible Yaker image and its current independent withdrawal journal so a late PUT remains rejected after recovery. See [Yaker's durable retirement qualification](https://github.com/juangcarmona/yaker/blob/357f1f515dbc34b2235404fb9bea111b76745c37/docs/integrations/domusmind-documents-pilot.md).

Use the private backend configuration of the isolated development profile, with separate reader and writer identities. The endpoint must be a restricted collection dedicated to this pilot. Run the existing transport and Documents tests against separate PostgreSQL and a private synthetic volume.

```bash
DOMUSMIND_YAKER_RESTRICTED_LIVE_TEST=1 dotnet test tests/backend/DomusMind.Infrastructure.Tests \
  --filter 'FullyQualifiedName~YakerRestrictedLiveIntegrationTests|FullyQualifiedName~DocumentContentIndexPilotTests'
```

Set `DOMUSMIND_TEST_POSTGRES` and load the private Yaker configuration in the test process. Disable the optional Yaker adapter to withdraw the pilot search surface while preserving database state. Reconcile outstanding remote withdrawals before any schema rollback. Title search and authorized original downloads require only DomusMind.
