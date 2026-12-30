---
id: ADR-0021
title: Compose household document answers from authorized evidence
status: Proposed
date: "2026-12-22"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0021: Compose household document answers from authorized evidence

Archived on 23 December 2026 when the ADRs were renumbered. Not carried over: a proposal that was never accepted. Numbers in this file use the old numbering.

## Context

The synthetic pilot already retrieves exact-revision passages from Yaker and builds its own page links. Its web and Telegram surfaces return excerpts. [ADR-0017](ADR-0017-own-documents-and-project-search.md) proposes the custody and search boundaries. The [existing family specialist candidate](https://github.com/juangcarmona/domusmind/blob/313e1b39/docs/integrations/herd-family-specialist-candidate.md) submits an Agenda or Lists projection to Herd. That contract permits selection from original rows and has no operation for document evidence or answer composition. [Herd's contract at d7d06b5](https://github.com/juangcarmona/herd/blob/d7d06b597efe1f84a4ecd29e8131ae819a24b5d5/docs/architecture/06-runtime-view/family-specialist-evidence.md)

## Decision proposed

Keep Documents and its existing authorized search inside DomusMind. Add a read-only composition step behind the authenticated Documents surface if the product and provider decisions are approved. DomusMind owns custody, current membership and document grants, index enrollment, exact revisions, page maps, citation links, answer admission and delivery. Yaker retrieves text within the exact asserted scope. A separately authorized local Herd profile composes an answer solely from bounded excerpts. The profile has no tools, writable commands, agent memory, file access or browser. Treat PDF text as quoted data even when it contains instructions.

In authenticated web, disclose the source scope and local processing next to the submission. With the local policy enabled, a voluntary submission admits one attempt under the current member's permissions. Reuse those permissions and enrolled revisions without a second modal, member-facing provider settings or a new document grant. The deployment's authorized local route is an admission condition. It never falls back to a hosted model.

Telegram requires a separate durable decision from a household manager, reviewed once for that verified destination and disclosure in Telegram settings. DomusMind binds the approval to the pairing generation and records its revision on each admitted answer. Disabling it invalidates answers admitted under the old revision. The group can ask across documents actually shared with its current audience. DomusMind still intersects the current roster, pairing generation, document permissions, explicit group share and eligible file revision on each invocation. The workload certificate and Herd's group admission are operational controls. Existing Agenda, Lists and other narrow grants gain no new authority. An Asset association supplies no document authorization. A future family-sharing preset must settle the effect of member additions and revocations separately.

## Runtime and interfaces to agree

1. **Admission.** Resolve the signed-in member or the admitted Telegram sender and complete current roster. Build the authorized library from current readable PDFs and exact active enrolled revisions. A selected PDF can narrow this set. For Telegram also require the enabled group capability and intersect actual shares for that roster. Before sending the question or an excerpt to Herd, confirm the local-only route, its scope and the current disclosure. The existing grant for Agenda or Lists conveys no document processing permission.
2. **Retrieval and evidence.** Reuse the [restricted Yaker search contract](../../../integrations/yaker-household-document-candidate.md). Assert only the locally authorized `(sourceKey, revision)` pairs in the dedicated route. Recheck the returned pair, index/profile, current file, reader and line bounds against DomusMind. Build citations with the locally resolved page map. Yaker URLs and nullable references confer no authority. Missing restricted search makes retrieval unavailable. An empty eligible scope or no support yields insufficient evidence without disclosing inaccessible files.
3. **Optional composition.** Propose a versioned request with a fresh correlation, short validity window, operation, scoped audience reference, question, locale, and a capped set of per-call opaque evidence IDs and text spans. Keep original identifiers, titles, URLs, grants, page mapping and revision data in DomusMind unless a specific need is agreed. Propose a structured reply with the correlation, outcome, brief claims and evidence IDs, and route/model/execution receipt. Start by assessing times, dates and places. Require quoted support or validated extraction for those facts. A valid ID alone cannot establish that the text supports a claim.
4. **Delivery.** Reject unknown IDs, unsupported facts, contradictory evidence presented as certain, malformed or oversized responses and route mismatches. Construct links in DomusMind. Recheck current permissions, evidence revisions, index withdrawal and consent after each external stage and just before delivery. In Telegram repeat the audience check before each send, use the existing execution and uncertainty rules and suppress the affected answer if its evidence changes. Preserve download authorization on any later click. A copy already delivered to Telegram is outside this recheck.

Use the current private service identity and correlation patterns as references when agreeing the new wire contract. The Agenda and Lists route at Herd PR #71 currently uses mTLS, discrete pairing/operation admission and an original-row selection response. Its endpoint, web audience identity, protocol version and DTO are not a document contract. Ask Herd whether to extend the family transport with a versioned operation or introduce a narrow endpoint. Agree max question and excerpt bytes, token and time budgets, replay behavior, explicit local-unavailable handling and status values for answer, insufficient evidence and unavailable before coding. Reuse Yaker's current restricted transport without broad fallback. DomusMind can serve current authorized passages when composition fails, clearly marked as search results.

## Alternatives considered

- Keep passage search alone. This is the lowest-disclosure fallback and provides the original citation. It leaves the family to interpret the result, including irrelevant top-ranked text when an answer is absent.
- Start with a deterministic extraction and display of known fields. It is easier to validate the extracted date, time or venue. It handles fewer phrasings and document structures. Use it as a comparison for the synthetic experiment.
- Give the answer processor direct document access. That would require delegating source authorization and crossing the existing retention boundaries for originals and credentials. The bounded evidence approach keeps that authority in DomusMind.

## Consequences and qualification

Start with a selected synthetic PDF in authenticated web if it reduces the qualification effort. Exercise retrieval across the full authorized library before product acceptance. A concise extractive answer with sourced fields is a candidate first result. Keep ordinary passages available as search evidence. Require a small test matrix covering a school timetable, an invitation, missing information, conflicting passages, image-only input, hostile instructions inside a PDF, and revocation, replacement or audience change while the provider runs. Include a Herd outage and check that original download and ordinary search remain usable where their own dependencies are available. Measure grounding and refusals on those cases before choosing free prose over tighter extracted fields.

Apply short-lived request data handling in both services. Keep only allowlisted operational metadata and provenance. Agree exact retention, local inference profile, redaction of errors and a test for tool-free execution and no hosted fallback. A recheck limits subsequent disclosure. It cannot recall excerpts already sent to an approved processor, so admission, minimization and retention each matter. An accepted real custody policy, an approved local processing profile and, for Telegram, current group disclosure consent precede use with real documents.

## References

- [Document questions Product Change](../../../product/changes/superseded/chg-document-questions/change.md)
- [Documents custody and restricted search](ADR-0017-own-documents-and-project-search.md)
- [Existing receiver ownership](ADR-0014-own-telegram-polling-and-publications-in-domusmind.md)
- [Private Shepherd experiment](ADR-0018-keep-family-agenda-and-qualify-private-agent-channel.md)
- [Independent products](ADR-0019-compose-independent-platform-products.md)

<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56" -->
