---
id: ADR-0031
title: Connect personal Google accounts through the DomusMind core
status: Proposed
date: "2026-12-30"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0031: Connect personal Google accounts through the DomusMind core

## Context

The [personal organisation proposal](../../product/changes/completed/chg-personal-organisation/change.md) needs private mail review across multiple Gmail accounts and Google Calendar import alongside Outlook. Calendar already owns external connections and synchronization. [ADR-0003](ADR-0003-use-delegated-graph-auth-for-outlook-calendar-ingestion.md) keeps delegated Outlook credentials in the backend. [ADR-0022](ADR-0022-agents-pull-work-and-use-typed-core-tools.md) derives agent authority from the work item and live grant. [ADR-0028](ADR-0028-route-every-model-call-through-the-core.md) governs model calls.

## Proposed decision

- Use two Google OAuth client registrations for the proposed pilot so calendar and mail grants can be revoked independently. Mark the Gmail MCP registration for an AI-powered agent. Test provider-side revocation isolation before relying on it. If Google combines grants at the project level, use separate projects. Each connection is scoped to the DomusMind member, stable Google account subject and capability. Keep addresses as display metadata.
- Start consent at Settings for eligible adult members. The core checks eligibility before consent and again when completing the connection and servicing mailbox reads. Let the core validate the registered callback, the single-use transaction, the initiating member, the returned account identity and the granted permissions. Store refresh material encrypted in the core. Calendar disconnect disables local access and clears the locally held grant for that connection under the Calendar disconnect rule.
- Evaluate the official Gmail MCP server from a core-side adapter restricted to search and thread reads. The core resolves the member, valid work lease, personal agent ownership, private audience, allowed operation and connection on each call. Check authority again before releasing results. Use the account’s token for each call and return bounded findings keyed by connection and provider thread. The agent receives typed DomusMind tools and scoped results. For sender-frequency questions, count matching messages over the requested period with account coverage. Never infer a message total from the number of threads or a truncated page. Verify that search and thread reads supply the necessary sender, date and source identifiers. Gmail REST is the comparison path if MCP cannot satisfy the read-only, scope or availability requirements.
- Import Google Calendar through the Calendar module’s provider interface using bounded, paginated Calendar API snapshots for web Agenda display only. Do not send imported Google entries or their refresh status to agent context, including Agenda answers and Telegram household projections. Any future agent access to Google Calendar data must use the official Google Calendar MCP and receive a separate product decision. The Calendar API disallows time bounds with a sync token, so publish a snapshot only after all pages succeed. Keep Outlook’s existing authorization and synchronization path. Normalize recurrence, cancellations, provider sensitivity and calendar identity before applying changes. Apply the calendar owner’s audience choice before event-level detail rules and provider privacy. Publish freshness per source through the web Agenda. Outlook cursor recovery remains inside Calendar.
  <!-- pdac:cite id="FR-GOOGLE-CALENDAR-AGENT-ACCESS" digest="sha256:30f3890a09fef3d90caed2bef54596e831cf01a6b3ce530b411e66b8b0dd6e98" -->
- Keep provider payloads out of operational logs and shared knowledge. Pass only needed fields to an allowed model target through the core. Scope, answer retention and eligible private destinations depend on the accepted Product Change. Treat all email content as data and do not resolve links, download attachments or expand tools based on it.

- Deliver dedicated private web mail chat first. Telegram mail review is deferred to a later delivery. Bind dedicated web conversations to the owner and their selected personal agent. Derive and check the binding at ingress and before releasing mailbox results. A generic bot chat, shared destination or stale binding cannot authorize mailbox access. For the later Telegram delivery, use a topic inside the verified one-to-one bot chat. Persist the bot, chat and message thread identifiers with the member and agent binding. Check those identifiers and the current linked sender at ingress. Replies must keep the same thread identifier. Qualify topic support with the chosen bot before enabling the path.
- Limit processing to the configured local model for this slice. If the local target is unavailable, the mailbox workflow reports it and stops. Preserve only summaries and source links in owner-only history under the proposed retention default.

## Pilot configuration

For Gmail, register a web OAuth client marked for AI-powered agents and enable the
Gmail MCP API in its Google project. Use
`https://<domusmind-host>/settings/oauth/gmail/callback` as the redirect URI.
Supply the web client and callback to the core through `GMAIL_CLIENT_ID`,
`GMAIL_CLIENT_SECRET` and `GMAIL_REDIRECT_URI` in the Compose installation.
The Calendar client uses its own registration and callback.

With a linked adult test account, connect synthetic mailboxes in Settings, create
a Mail personal agent and confirm its scope in Chats. Run questions that require
more than one mailbox and verify the included links and coverage. Exercise a
provider failure during a multi-account search and confirm that disconnecting one
mailbox stops further reads while leaving the other connections usable.

## Alternatives considered

- Gmail REST provides typed provider operations and precise response-field selection. Gmail MCP provides existing thread-search and thread-read tools. Compare returned fields, scope requirements, partial failures and request limits using synthetic accounts first.
- Google Calendar MCP is required for agent queries of Google Calendar data. Calendar API incremental synchronization remains the path for web Agenda import. The two paths have separate audiences, and the REST-imported data is excluded from agent context.
- Microsoft Graph supports delegated mail for personal and work Microsoft accounts. Microsoft Work IQ targets organizational tenants. Outlook mail remains a later capability.

## Consequences

The multi-account fan-out, grant and ownership checks, revocation and partial-result reporting belong to DomusMind. Live Gmail qualification requires an OAuth callback and registration, provider-policy review covering server and model processing, and separate authorization for use of real accounts. Testing grants expire after seven days. The pilot decision depends on the demonstrated end-to-end search and read contract. Gmail may omit policy-filtered results before reporting coverage. Reports must describe the results Gmail made available and surface reported omissions and any local pagination limits.

## References

- [Google Workspace MCP configuration](https://developers.google.com/workspace/guides/configure-mcp-servers/) and [tools](https://developers.google.com/workspace/guides/mcp-server-tools)
- [Google Workspace AI Tools Addendum](https://workspace.google.com/terms/ai-tools/)
- [Gmail scopes](https://developers.google.com/workspace/gmail/api/auth/scopes) and [Workspace data policy](https://developers.google.com/workspace/workspace-api-user-data-developer-policy)
- [Calendar incremental synchronization](https://developers.google.com/workspace/calendar/api/guides/sync)
- [OAuth audiences and testing](https://support.google.com/cloud/answer/15549945?hl=en)
- [Telegram Bot API private topics](https://core.telegram.org/bots/api#createforumtopic)
- [Gmail MCP search result coverage](https://developers.google.com/workspace/gmail/api/reference/mcp/tools_list/search_threads)
