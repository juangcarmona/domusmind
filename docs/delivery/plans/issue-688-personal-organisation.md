# Personal Gmail review and Google Calendar delivery proposal

[Issue #688](https://github.com/juangcarmona/domusmind/issues/688) is the first slice of [epic #575](https://github.com/juangcarmona/domusmind/issues/575). Review the [Product Change](../../product/changes/completed/chg-personal-organisation/change.md) and [proposed ADR](../../architecture/09-architecture-decisions/ADR-0031-connect-personal-google-accounts.md) together.

## Baseline and impact

- Calendar exports provider-neutral auth and calendar interfaces. Its composition currently binds both to Microsoft Graph. Configuration, refresh and Agenda already work with persisted external connections and feeds. Add provider routing while preserving Outlook reconnect, selection, sharing and sync behavior.
- The agent Agenda endpoint checks the work token, tool grant and lease. Private Gmail will need a separate agent operation and a current owner/audience check derived by the core. Update endpoint access and refusal inventories, and the OpenAPI contract where applicable.
- Calendar behavior belongs in ProductShape Structured Behaviours and the tests that cite them. The Calendar OpenSpec area has been retired. Check consumers of the two modified constraints before applying the Product Change.
- This analysis used the repository baseline and provider documentation. Runtime service health, account enrollment and live provider behavior are unverified.

## Proposed implementation order

1. After approval, implement private Google consent, connection identity and capability-level disconnect. Cover a managed child attempting consent or access, unauthorized callback completion, duplicate account ownership, missing scopes and refresh expiry.
2. Implement bounded Gmail search and thread read in the core. Use a provider stub to check fan-out, source attribution, paging limits, message counts across multi-message threads, sender and date filtering, stable source links, one failed account, revocation during a request and dealing with inconsistent or malformed provider responses.
3. Expose the private Gmail tool through the authorized agent work flow. Check the [ongoing personal-agent work](https://github.com/juangcarmona/domusmind/pull/686) before designing web and Telegram routing. Prove that every message in a dedicated conversation reaches its bound personal agent and that lack of a local model prevents mail processing. Test denial for another member, a different member’s agent, a household agent, a shared audience, an expired lease or a revoked grant. Verify that only authorized source content reaches the model and that credentials and mail bodies stay out of logs.
4. Add Google Calendar import through the Calendar provider interfaces. Prove owner-only visibility and household visibility with reduced detail, selection, stable identity, recurring exceptions, all-day events, daylight-saving transitions, cancellation, stale-source reporting and catch-up after an invalid cursor. Run Outlook regression tests.
5. Compose the changed settings, private agent and Agenda paths. Run the existing backend, web, contract and architecture checks and cite the new Structured Behaviours from deterministic tests. Where the model generates prose, keep evaluation as an owner-run live acceptance case.

## Pilot acceptance

An authorized owner connects three Gmail accounts and selected Google and Outlook calendars, asks for today’s actionable mail, and checks whether the response correctly identifies the originating accounts and threads. The owner asks who mailed them most often over a known period and searches for a phrase present in multiple accounts. Check the date range, account coverage, source links and partial count when a source cannot be fully read. Repeat with one Gmail disconnected and one calendar stale. Verify that incomplete coverage is visible and the member can determine which sources were read. Repeat the mail request from a shared destination and verify that it has no mailbox access.

Begin provider qualification with synthetic accounts to check scopes, token renewal, revocation isolation and the exact Gmail MCP response contract. Use real accounts only after the owner authorizes the pilot and resolves the privacy and provider-policy questions.

### Owner-run questions

Run these in a dedicated web chat and a dedicated Telegram chat using authorized test mail. Send the second and third questions as ordinary follow-ups without mentioning the agent.

| Question | Acceptance |
| --- | --- |
| ¿Qué compromisos he adquirido esta semana? | Reports commitments supported by correspondence for the requested week, including a member’s acceptance or a booking confirmation, distinguishes proposals or ambiguous language, links evidence and leaves Agenda entries unchanged. |
| ¿Hay algún email urgente esta semana? | Identifies urgent messages with the reason or deadline that makes them urgent, links the sources and states coverage. A partial read cannot support an all-clear. |
| ¿Me contestó Gema con lo del seguro? | Looks for a matching incoming reply in the relevant conversation. Links a match and distinguishes no match in the accounts searched from an ambiguous sender or incomplete search. |

Use fixtures with an old message, a quoted commitment, an unrelated insurance thread, a misleading urgency claim and a reply that contains its answer only in an attachment. Attachment-only evidence remains unavailable in this slice.
