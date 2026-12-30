---
title: Runtime View
arc42-section: "06"
description: Architecturally significant runtime scenarios of DomusMind and how its building blocks cooperate in them, including where the running code departs from the intended event-driven collaboration.
---

# Runtime View

The [isolated node diagnosis design](isolated-node-diagnosis.md) details the phase 4 execution, cancellation and recovery target; it is not a deployed-runtime claim. The [confirmed repository preparation design](repository-preparation.md) defines phase 5 confirmation, bounded workspace custody and artifact review. The [exact-artifact application design](repository-application.md) defines phase 6's separately confirmed fixed file operation.

## Development browser session pilot

With `Bff:Enabled` in development, the SPA opens `/api/session/login`; the API host challenges Keycloak through Authorization Code with PKCE. The callback accepts only a configured test subject whose verified email matches an active local `AuthUser`, then issues a Secure, HttpOnly cookie referencing a server-side authentication ticket. The in-memory ticket store revokes that ticket on logout and is limited to one development API process. The SPA calls the same-origin controllers without bearer tokens. Unsafe `/api` requests must carry the CSRF request token and matching Origin; production still uses the local JWT flow described below.

Participants are the building blocks of [section 05](../05-building-block-view/README.md). Each scenario describes the code as it runs today; where it differs from the intended design the difference is stated and tracked in [section 11](../11-risks-and-technical-debt/README.md).

The separately labelled [accepted Telegram architecture flows](telegram-flows.md) describe the target for pairing, continuous polling, answers and durable publications, not current runtime behavior. The [verification matrix](telegram-verification.md) maps that target to the accepted product scenarios and later implementation tests.

## MCP transport and delegated capabilities

The SDK-owned Streamable HTTP endpoint is hosted in the existing API process. Its
tools are registered only when the corresponding capability switch is enabled.
OAuth authorization, exact audience and household checks guard all data-bearing
requests ([ADR-0011](../09-architecture-decisions/ADR-0011-expose-mcp-through-an-in-process-sdk-endpoint.md)).

![MCP request boundary](./diagrams/mcp-request-boundary.png)
<!-- diagram-source: ./diagrams/mcp-request-boundary.mmd sha256:b7f2d0bc36f7645eb428b8aa1d936c4ff9ba607d74a96904546b709c85c4e32b png-sha256:9edc0e0bf16760c0bcb609e20f10f82ad8b09e267b59f724c08f12e8159cc52b -->

The Origin guard is separate from Host and forwarded-host validation, OAuth
authentication and domain authorization. The capability catalog is empty when
its switches remain disabled.

## Named Herd agent agenda grant

The named-agent consent is delegated by an authenticated adult. It records an integration label, a single household, selected children, the `mcp.agenda.read` scope and a bounded expiry in the OpenIddict authorization. Each refresh and agenda request rechecks that the authorizer is still an adult in the household and that every selected member is still a child in that household. The resource exposes only that member's native and imported calendar events; broader household reads and write tools reject this scope. The adult can list the grant and revoke its authorization entry, which invalidates access on the next request.

The current family model has no household time-zone field. Agenda timestamps are therefore returned as UTC until the product defines an authoritative household-local time zone; neither the server nor Herd connector may be silently treated as that authority.

## Command through the internal dispatcher

Every state change follows the same path through the internal mediator ([ADR-0001](../09-architecture-decisions/ADR-0001-use-an-internal-application-mediator.md)). Scheduling a plan is representative.

![Command through the internal dispatcher](./diagrams/command-through-the-internal-dispatcher.png)
<!-- diagram-source: ./diagrams/command-through-the-internal-dispatcher.mmd sha256:c6d5de3977f4e42b786a3fb1533335cd73e6195608e39a5b1aa32da248bdc64d png-sha256:e56cb3f878a4b5a3a9c72b637ba707f3a5888935d0a5fff3586e81224bd5ed56 -->

### Notable Interactions

- The controller adds only the authenticated user's id to the command; the handler decides access to the household and enforces it itself. There is no dispatcher pipeline: validation, authorization and mapping happen inside the handler.
- The event-log writer saves aggregate state and event rows before dispatching the events through the internal dispatcher. In PostgreSQL it holds the transaction open until all synchronous reactions and their event-log writes succeed; a failure rolls back the originating aggregate, event rows and reaction aggregates together.
- Handlers clear their buffered events after the writer returns. The dispatcher runs registered handlers in the same request and DbContext scope; it does not add a broker or background worker.

Queries follow the same shape through `QueryDispatcher` to a query handler that reads with `AsNoTracking()` projections and returns a `Contracts` model; they write nothing.

## Shared-list updates across open sessions

The API publishes an empty invalidation notice only after a Lists command has committed. A subscriber reloads the list through the existing authenticated detail query, so the stream does not carry household data.

![Shared list updates across open sessions](./diagrams/shared-list-updates-across-open-sessions.png)
<!-- diagram-source: ./diagrams/shared-list-updates-across-open-sessions.mmd sha256:49263f02c934f7ec99957cdd7ca3a08dc72ded5cee64522174a2426ba08a6f36 png-sha256:f65ff6240179445908b54e4d2546aa46b62ac5c25b2eb71870ddab414c744087 -->

`ListChangeNotifier` is in-memory and supports the one-application-instance self-hosted topology. The controller rechecks subscription access on its keep-alive interval, while every mutation handler performs its own household authorization. On reconnect, the stream sends another refresh event so the browser reloads current state. The product does not define a latency target; the browser journey checks eventual visibility without a manual refresh.

## Capture and interpret an Inbox note

This flow records the retired Inbox behavior. The API no longer maps capture, consultation or approval. The old browser URL goes to Agenda, where a household member can add a note to the selected day. Existing Inbox rows remain in storage. [#439](https://github.com/juangcarmona/domusmind/issues/439)

The authenticated capture request stores the raw note in the Inbox aggregate first. A separate command invokes the configured interpreter so an unavailable provider never loses the captured note. The provider-neutral application port returns structured proposals; the Inbox handler persists them as pending. Infrastructure selects Ollama or an OpenAI-compatible endpoint from configuration, and the Inbox tells the member when text is sent outside the deployment.

![Capture and interpret an Inbox note](./diagrams/capture-and-interpret-an-inbox-note.png)
<!-- diagram-source: ./diagrams/capture-and-interpret-an-inbox-note.mmd sha256:a60c4b6933ac5443392cde13a62a2cd75e21e0e54779a3a19b782d3b481d435e png-sha256:126be7b77078fe604ca6cb69f2f63da25ec0e6c77c62b9d8d8be5826a1e5a558 -->

The member's approval command changes one Inbox aggregate and emits `InboxProposalApproved`. Its synchronous domain-event reaction dispatches the normal Calendar or Tasks command, then marks the proposal applied. The owning area handler repeats household authorization and input validation. The event writer keeps all aggregate and event-log writes in one PostgreSQL transaction, so a failed action leaves the proposal pending and creates no Plan or Task. Rejected proposals update only Inbox state. <!-- pdac:cite id="BR-INBOX-REVIEW-AND-EXECUTION" digest="sha256:b0f9a8b3e92e4a4e3f60a358ddd8263bae3221eb878f29abbd027349d249c6ca" -->

## Private native agent conversations

A linked member submits a private turn to the native agent request endpoint. For a child, each new turn requires acknowledgement of the current disclosure. The Core records the conversation ID, owner, household and disclosed child audience with the root work item. One insert binds the turn to its queued work, and an idempotent retry returns the original conversation. The history endpoints show the owner completed, failed and unfinished turns with their recorded agent activity. A current household manager can read the disclosed conversations of a current linked child. The manager view adds no ability to write or cancel for the child. Adult conversations keep their original audience if the member's role changes. Skill improvement work and legacy shared threads have no native conversation ID. When access is current, the Core may add up to five earlier completed questions from the same owner and conversation as background, each bounded to 800 characters. These requests use local-only routing. Past answers, tool results and retrieved sources are excluded from model context because their underlying read authority may have changed.

<!-- pdac:cite id="BR-CHAT-MEMBER-ACCESS" digest="sha256:df8c2e1717f2b8bfff34d56dd17fd6457390a5a94149635661183c6d2103cfae" -->
<!-- pdac:cite id="UC-CHAT-ASK-ASSISTANT" digest="sha256:5f53ac6b40fd33f19a6b63a1e27478e5b46756394a408bc00134639afaa6d151" -->
<!-- pdac:cite id="BR-CHILD-INFORMATION-OPEN-TO-MANAGERS" digest="sha256:f07a39642d85df69b3a432438604076b76af70aebadb995ae95e9601c4ed9e56" -->

## Household conversation and explicit assistant request

The flow below records the retired shared web Chats. Their write routes are gone. The old read routes expose only the requesting member’s Notices. Provider configuration remains available.

The Chats controller reads the authenticated user and dispatches commands and queries. Handlers resolve the household member, enforce thread participation, and persist each message through the event-log writer. For an explicit `@dm` request, the application gathers information through the invoking member's authorized read path and asks the household's ordered provider route. Only retryable availability or required-capability failures advance to the next target. The assistant response records the handling target and whether fallback occurred; route details and saved credentials are managed through a household-scoped application slice, with credentials protected by ASP.NET Core Data Protection.

For a complete action request in a household thread, the assistant message raises `AssistantProposalRequested`. The Inbox-owned reaction stores an unreviewed proposal linked to the originating Chat message. It does not call a Calendar or Lists command. A private-thread request never raises this event. On explicit approval, Inbox dispatches the normal command owned by Calendar or Lists, then marks its proposal applied. The Chat message, event and Inbox reaction participate in the event writer's transaction.

<!-- pdac:cite id="FR-CHAT-ASK-ASSISTANT" digest="sha256:efe823ebbcd4108fc6dd783f61f9833c0400645f6736c59e2756a8ffd08b659d" -->
<!-- pdac:cite id="FR-INBOX-INTERPRET" digest="sha256:82e3480e880a825076b2d234aaebdb739c1556be602fffe760fc84fe66182621" -->
<!-- pdac:cite id="FR-ASSISTANT-CONFIGURE-PROVIDERS" digest="sha256:cbc68a46b1c8cdec569c82e15ae1ae4de01a615795e09a8f543c24e2ad215d99" -->
<!-- pdac:cite id="QR-ASSISTANT-PROVIDER-PRIVACY" digest="sha256:53c54e57872a7a64589fc061ad86f73f462ff8e234652657ed0b76d068c86b1d" -->

![Household conversation and explicit assistant request](./diagrams/household-conversation-and-explicit-assistant-request.png)
<!-- diagram-source: ./diagrams/household-conversation-and-explicit-assistant-request.mmd sha256:92c2110689f629413b9bdc72f4105de37814f57e024f0d956f07966ac7b60700 png-sha256:6deeb6c896ac08e5c8d582b0374d61a1f5ba7faa82db7a5d25d8058012cfcdd5 -->

The member message is persisted before calling the provider, so an unavailable assistant does not lose the conversation text. The API indicates that the assistant is unavailable while retaining the member's message. Thread list and message queries return data only to participants. Chat provider metadata and the Inbox source-message link preserve the origin needed to review which target handled the request and whether fallback occurred.

### Failure Behavior

Handlers throw a module-specific exception (for example `CalendarException` with an error code); controllers translate those into 400, 403 or 404 responses. A missing handler registration raises `HandlerResolutionException`, which the global exception handler maps to a 500 response with a `handler_resolution_failed` code; any other unhandled exception becomes a generic 500 with a trace id.

## Cross-module reaction: shopping list from a meal plan

Meal Planning emits `ShoppingListRequested` after checking household access and confirming that the plan contains a recipe slot. The Lists module owns the reaction and creates the `SharedList` from the event ([ADR-0008](../09-architecture-decisions/ADR-0008-collaborate-across-modules-through-persisted-domain-events.md)).

![Shopping list from a meal plan](./diagrams/shopping-list-from-a-meal-plan.png)
<!-- diagram-source: ./diagrams/shopping-list-from-a-meal-plan.mmd sha256:6a40d02a3263eff62e909860bd595af0e4ccbc1bbf54f074920340f45ade8b7a png-sha256:29d409546af691ba228793e0a8bea0cc6153adb21843597539461d654c46f0be -->

### Notable Interactions

- The new list is a regular `SharedList` from the moment it exists and is linked back to the meal plan through its untyped link fields. Meal Planning stores the requested list id and derivation version; Lists owns creation and item contents.
  <!-- pdac:cite id="BR-MEALS-SHOPPING-LIST-NEW-EACH-TIME" digest="sha256:8799a109481010d97e95891dd9e7e523839db1adc0b59770f05f44bd40b7ac70" -->
- A repeated delivery uses the same list id from the event. The Lists handler finds the existing list and returns without creating duplicate rows or events.

### Failure Behavior

The originating MealPlan, `ShoppingListRequested` row, new `SharedList`, and its event rows commit together in PostgreSQL. If the Lists reaction fails, the transaction rolls back and the command can be retried without a partial list or a bumped derivation version. A plan with no recipe slots is rejected before anything is written.

## Calendar subscription access

Subscription management uses authenticated REST commands and queries. A feed request carries its bearer secret in the URL, resolves only a stored token hash, rejects revoked or expired subscriptions, projects scoped Plans into ICS, and records successful access metadata in the subscription aggregate and event log. The route uses a parameterized template so request telemetry identifies the endpoint without needing the token value.
<!-- pdac:cite id="FR-CALENDAR-MANAGE-SUBSCRIPTIONS" digest="sha256:d6628e5804a8e959841593a3a5b86044b264a42b170ee6b1233c7e6e9ebd6f61" -->
<!-- pdac:cite id="FR-CALENDAR-SERVE-SUBSCRIPTION-FEED" digest="sha256:31fec4683506c48e449bfcfa68a3a9200aa532a78026cf3b5e4bf0bce6d878cb" -->

![Calendar subscription access](./diagrams/calendar-subscription-access.png)
<!-- diagram-source: ./diagrams/calendar-subscription-access.mmd sha256:a8b06d7b79ccc28ba741b25929158c5c81f11854dddd9d3b1650486c4f702188 png-sha256:05d018fc0c2010eefe55e11a6a5d47a30fb142b5631a293362839120a5f99ef2 -->

The application never persists the raw URL. Listing is owner-scoped and returns access metadata only; revocation changes the subscription and is appended to the event log. Feed URLs are bearer credentials and must not be included in application logs.
<!-- pdac:cite id="BR-CALENDAR-SUBSCRIPTION-ACCESS" digest="sha256:88354afae1087ec2658ae95baf3e350869c90fb49f4c09bbba5b3ac1b6d69ded" -->
<!-- pdac:cite id="QR-CALENDAR-SUBSCRIPTION-SECURITY" digest="sha256:e7404164d86baa68d2cc524cdb77da384d83aa22a4449f5cf94b4bf8caa02147" -->

## Agenda read projection

The Agenda is assembled at read time; it has no stored projection and no event subscribers. The web app's Agenda (household and member scope, day, week and month) is fed by one query, the weekly grid, which reads family state and calls the owning modules’ read contracts.

![Agenda read projection](./diagrams/agenda-read-projection.png)
<!-- diagram-source: ./diagrams/agenda-read-projection.mmd sha256:ed8e0880c6817c1e29c4739d2e783884b9acd08e81976f58247650afe0386fb4 png-sha256:3c7d1e1dc73ae1ca8f852d23d9ad39dad4980f88f5d441e334ebe1cbb24562b1 -->

### Notable Interactions

- Each source module stays the owner of its entries; the projection is read-only and the web app edits an entry by navigating to its owning surface, which calls that module's commands.
  <!-- pdac:cite id="BR-AGENDA-PROJECTION-READ-ONLY" digest="sha256:2015362ad94c475610325e274559cae42a373f28c1165969a7d599896a319e07" -->
- Eligible imported entries appear in the owning member’s row in the shared grid. The Calendar reader applies calendar defaults, event overrides and provider privacy before returning details; all household viewers, including managers, receive the same reduced representation.
  <!-- pdac:cite id="BR-CALENDAR-SHARED-EXTERNAL-ENTRIES" digest="sha256:6cf4a9050fc9ee397daa3d2669b9bc04a9cb4b98e1b65b285c8d9a696efbc089" -->
- Recurring routines and repeating list items are expanded into occurrences in the query (`Application/Temporal`), not stored as occurrences.
- Meal Planning is not part of the grid. A separate meal-plan agenda query exists (`GetMealPlansForAgenda` in `DomusMind.Modules.MealPlanning`) and a member agenda query exists (`GetMemberAgenda` in `DomusMind.Modules.Calendar`), but the web app calls neither, so meals do not appear in the Agenda today.
  <!-- pdac:cite id="FR-MEALS-AGENDA-PROJECTION" digest="sha256:c647b93ceb2e80493b6ea0d5df2ab49ac174e5623a111df1a57cf0e03633561c" -->

## External calendar sync with Outlook

External calendars are ingested one way, from Microsoft Graph into Calendar-owned integration records, with delegated per-member access ([ADR-0003](../09-architecture-decisions/ADR-0003-use-delegated-graph-auth-for-outlook-calendar-ingestion.md)).

<!-- pdac:cite id="CON-CALENDAR-OUTLOOK-PULL-ONLY" digest="sha256:40409af1356ed5c373b88263278b045e34cb851f417140d60eeaa5f221cc9fea" -->

Two triggers converge on the same command: a member's manual sync from Settings, and the `ExternalCalendarRefreshWorker` hosted service, which wakes every 300 seconds and selects up to 10 due connections (scheduled refresh enabled, not disconnected or auth-expired, next sync time reached, no live lease). The worker selects the most overdue connections first; connections without a next-sync timestamp come first, and connection id breaks ties. It dispatches the sync for each with a small random delay. Each connection's next sync is scheduled from its own interval, 60 minutes by default.

<!-- pdac:cite id="FR-CALENDAR-SYNC-EXTERNAL-CALENDAR" digest="sha256:f16504c1d6cf6675d7c6c69c42341df2bbd3bbf0bb34fafbdf436295cfe0d04b" -->
<!-- pdac:cite id="FR-CALENDAR-BACKGROUND-REFRESH" digest="sha256:b8399ce355cdf36b34841c90006f14256b697b86c564903fca74b1503428a27e" -->

![External calendar sync with Outlook](./diagrams/external-calendar-sync-with-outlook.png)
<!-- diagram-source: ./diagrams/external-calendar-sync-with-outlook.mmd sha256:9274b138840b39099be08329a29d878e8a7264cc901215dbc29424452dbb942d png-sha256:f84b3693de4d1af37bdb6acfbb5ad98cc5f0e1ced2020db5470514f561e663da -->

### Notable Interactions

- The lease stored on the connection prevents a connection from syncing twice at once, whether the second trigger is manual or scheduled; a manual sync during a running one is rejected as in progress.
  <!-- pdac:cite id="BR-CALENDAR-NO-CONCURRENT-SYNC" digest="sha256:cb91537c8a00c86ee5a8efeb0ae78ae4d5c94f112a9f7445c4792e78295b0d78" -->
- The first sync of a feed loads the sync window computed from the connection's horizon; later syncs use the Graph delta token. If eligible entries lack provider privacy metadata or the provider reports an expired cursor, a bounded initial load recovers without clearing existing entries; provider pages are buffered before applying the completed result. Changing the horizon invalidates every feed's delta state so the next run reloads the window. Reads enforce the last successfully recorded window; if no window is recorded, existing selected entries stay available under the sharing rules until a successful reload. A failed reload does not replace a previously recorded window.
- Imported entries are stored only as Calendar integration records and never create native plans.
- Connecting an account whose authorization expired uses the same connection: it keeps its calendars and sharing choices, and the background worker refreshes it again.
  <!-- pdac:cite id="BR-CALENDAR-ONE-CONNECTION-PER-ACCOUNT" digest="sha256:4dfdeffc30e954fa02dfc8afeed341366c3ea7f009ace66b1a1a4a4d023786a1" -->
- The API exposes a sync-all endpoint for a member. The web app does not call it.

### Failure Behavior

- A feed that fails is logged and counted; the other feeds continue, and the connection records partial failure or, when all feeds fail, failure. In the worker, one connection's failure is logged and the batch continues.
- When no access token can be obtained the connection is marked auth-expired, which excludes it from scheduled refresh until the member reconnects.
- The lease is always released in a `finally` path; if the process dies, the lease expires after 10 minutes and the worker picks the connection up again.
- There is no recovery path for a delta token the provider rejects: the feed fails on every run until the horizon changes or the member reconnects.

## Authentication and sign-in

Production uses the OIDC BFF and explicit application bindings in [ADR-0013](../09-architecture-decisions/ADR-0013-production-oidc-and-explicit-access-binding.md). Authentication remains separate from household membership. The browser redirects to the configured provider, completes MFA, and receives an opaque application-session cookie only after a stable binding or authorized claim. An unbound provider account receives a separate invitation-only pending session. The mechanisms are owned by [section 08](../08-crosscutting-concepts/README.md).

The following retained diagram describes the legacy local-JWT development mode, which production no longer admits:

![Authentication and sign in](./diagrams/authentication-and-sign-in.png)
<!-- diagram-source: ./diagrams/authentication-and-sign-in.mmd sha256:7d2195c217ab95e54e9c99d3c947bd093a34479ffcdb4b417d8fdb12c7d7752c png-sha256:7f602ffd7e0d64b112bd383764453a8fca7f4d39395493999b32a48dbabf100b -->

### Notable Interactions

- The authenticated principal is an auth user, not a household member. Which households a user may act in is resolved per command or query from the user-to-household access table by `FamilyAuthorizationService`; a member is linked to an auth user only through an optional account id on the member.
  <!-- pdac:cite id="TERM-MEMBER-ACCESS" digest="sha256:0070e81c6cc9c4e9bf23c261719710c20db7563eaf584782092918ca26137de7" -->
- On load, the web app reads the same-origin authentication mode and validates its application cookie through `/api/auth/me`. Production clears legacy browser tokens. Unsafe requests require the current CSRF token and exact origin. Disable increments the application session generation and denies old tickets on their next request, including after re-enable.

### Failure Behavior

Provider failures produce a retryable sign-in page. Invalid callback state creates no application session. An unbound identity cannot read household resources; invitation acceptance requires a matching verified email and an unconsumed grant. Expired, revoked or disabled sessions return 401. Provider unavailability prevents fresh sign-in and introduces no local-password fallback.

## Production identity

[ADR-0013](../09-architecture-decisions/ADR-0013-production-oidc-and-explicit-access-binding.md) defines the production BFF, operator-only initialization, explicit invitations, stable external binding, immediate session invalidation and staged deployment. The in-process MCP issuer remains separate. See the [operator runbook](../../../deploy/README-identity.md).

## Background document synopsis

PDF ingestion and replacement commit revision-bound synopsis work in the existing original/metadata transaction. A separate worker leases at most two due items per sweep; unavailable inference retries with bounded backoff and an expired lease can be reclaimed after restart. Generation has a 75-second cancellation budget. This is separate from index observation and never extends its existing timeout or changes the page map.

Infrastructure reads at most eight complete pages and 64 KiB of native text. A mixed/image PDF is rasterized with Poppler in a private temporary directory, at most 960 pixels per side, 1 MiB per PNG and 4 MiB total. The renderer is a fixed child process with a 15-second per-page deadline; output streams are drained without logging document content. The container supplies poppler-utils. Parser process memory isolation remains part of the existing document-input containment debt.

With native document assistance enabled, the worker sends bounded text or PNG pages to the core's local model endpoint through Model Gateway ([ADR-0028](../09-architecture-decisions/ADR-0028-route-every-model-call-through-the-core.md)). DomusMind validates the typed reply. Before sending and before publication it checks the current file, document version and independent policy snapshot. Publication and manual editing share the household write lock; a compare-and-set on the synopsis version/source prevents late work overwriting a human correction. Deleted originals are fenced by the independent ledger and their derived descriptions are purged.

Library/detail/synopsis reads use current DocumentAccess authorization. Edits require current document administration plus the expected document, file and synopsis versions. A new file has a new description; descriptions do not authorize group delivery or become source quotations. The Product Change remains the authority for [document metadata and access](../../product/changes/superseded/chg-household-documents/proposed/requirements/functional/fr-documents-metadata-and-access.md).

## Native document retrieval and answers

Documents resolves the reader or verified Telegram audience and the exact admitted current revisions, then passes that scope to Knowledge ([ADR-0021](../09-architecture-decisions/ADR-0021-build-knowledge-on-dotnet-libraries.md)). The search selects those versions before scoring and returns page locations. Before returning passages and after local composition, Documents checks the current scope again. Users can select text search explicitly. If a semantic query cannot be run, it reports unavailability. A model may select supporting quotations, which Documents checks verbatim against the retrieved passages and renders with their page citations.

## Narrowing a document audience and a restore

A manager removes a reader with `SetDocumentReaders`, or revokes Telegram group search. Before the module commits, the handler reads the ledger records of that document and writes `restricted` for every removed reader (or `revoked` for the reserved subject `telegram-search`) and `lifted` for every listed reader the ledger denies. Each record names the document and the member, never content. If the ledger cannot be read or written, the request fails with 503 and nothing changes. The new records also apply in the process at once, so the narrowing does not wait for the next pass.

After a restore, `DocumentRemovalReconciler` reads the whole ledger and replays the member-scoped records of each document in ledger order into `DocumentRemovalState`: a member is denied when the latest restriction is newer than the latest lift. `DocumentAccess` applies the denials to every query and to the access snapshots of the private volume, with the same owner and manager bypass as a snapshot, so an older volume or database cannot bring a wider audience back. A restriction whose change never committed keeps its member out and is reported as a warning; it is lifted when a manager lists the member again. A deletion record closes the document for everyone and a later lift never reopens it. While the ledger cannot be read, document reads answer 503.

## Node enrolment, polling and a confirmed change

Built in [#453](https://github.com/juangcarmona/domusmind/issues/453) for development and tests; the [node program components](../05-building-block-view/platform-node-components.md) draw the parts.

1. The operator registers a node by name (`/api/operation`) and creates a one-time enrolment token. The node is `Configured`.
2. The node sends `{token, nodeName}` to `/node/enrol` over mutual TLS with its own certificate. The core binds the certificate fingerprint to the node and enables it; a used or expired token is refused.
3. The operator grants capabilities for the node after reviewing their definition. A grant is usable only while it is granted and its reviewed definition hash equals the current one.
4. The operator's agent asks for a reading. The core queues it only when the node is enabled and the grant is usable; otherwise nothing is queued and the node is not contacted.
5. The node polls `/node/claim` every 30 seconds, or backs off from 2 seconds to 5 minutes with jitter when the core is unreachable. The core hands out a request only if its grant is still usable at that moment; a revoked one is cancelled instead. It first returns expired readings to the queue and marks expired actions `Unknown`.
6. The node guards each request against its local policy, runs it and posts the result to `/node/results` with source, node time and policy version and hash. The core stores the observation and the request becomes `Completed`.
7. A change follows the proposal, confirmation and request steps in the node view, and runs once.
8. The operator and the agent read nodes with a freshness label: `Observed` (verified reading inside 15 minutes), `LastSeen` (the node called inside the window), `Unknown` (seen or observed before, but not inside the window, shown with the time of the last observation) or `Configured` (never seen, never observed). Ages use the core clock.

Failure behaviour: an unknown, disabled or unbound certificate is refused before any handler; an action whose outcome cannot be confirmed is `Unknown` and is not queued again; a confirmation is refused when used, expired or for another change.

<!-- pdac:cite id="BR-MACHINE-CHANGES" digest="sha256:6539b699e0f505e07a405174d6de0f73c2dc824b04471c9429d3a66595119252" -->
<!-- pdac:cite id="FR-NODE-OBSERVATIONS" digest="sha256:afba9caeea95b0eb38fadd41e6fb163fe599795b0bc6351304e1964f89db2b43" -->

## Household request round trip (issue #447)

A signed-in member asks the agents something and gets the answer back through the queue. The flow is the development vehicle of the platform; chat and Telegram entry points replace the request endpoint later.

1. `POST /api/agent-requests` (signed-in member of a household) runs `CreateAgentRequest` through the command chain. It inserts a `platform.work_items` row with a 90 second deadline and at most 2 attempts, issues `pg_notify`, and returns 202 with the id.
2. The agents host holds a long poll on `POST /api/agent/work/claim` (client token, wait up to 25 seconds). `LISTEN`/`NOTIFY` wakes the poll; the claim uses `FOR UPDATE SKIP LOCKED`, sets a 30 second lease with a new generation and returns a work token that names the item and the generation.
3. The host starts a heartbeat every 10 seconds, runs the agent, and its `IChatClient` calls `POST /v1/chat/completions` on the core with the work token.
4. The model gateway checks that the item is still claimed at that generation, picks the first allowed configured endpoint that lists the model, calls it with the endpoint's own key and a 20 second bound, and writes a `models.model_calls` row without content.
5. The host calls `complete` with the answer text only. The core derives `answeredBy` itself from the last successful `models.model_calls` row of that item and lease generation, through `IModelAnswers` of the Model gateway Contracts assembly; a value sent by the host is ignored (ADR-0022 decision 3). The member reads `GET /api/agent-requests/{id}`: `completed`, the answer and `answeredBy` (`stub` or `real`, or null when the core recorded no successful model call).

### Failure Behavior

- **Model endpoint down or too slow:** the gateway returns 502 or 504 `model_unavailable`; the host fails the item as retryable, the core requeues it once, and after the second attempt the request ends `failed` with `model_unavailable`. Measured in the development start with the stub stopped: about 40 seconds from the request, inside the 90 second deadline.
- **No endpoint allowed for the model:** 503 `no_allowed_endpoint`, not retryable; no other provider is tried.
- **No agents host:** nothing claims, and the reaper ends the request `expired` with `agents_unavailable` when the deadline passes.
- **Host dies or stalls mid-run:** the lease lapses, the reaper requeues the item, a later claim gets a higher generation, and every call of the old holder is refused with 409. A host whose heartbeat is refused cancels its own run and reports nothing.
- **No request text in telemetry:** logs, traces, run records and call records never hold the request text or the answer (marker tests in `DomusMind.Api.Tests`, `DomusMind.Agents.Host.Tests`).

The agent routes bypass the browser request boundary (cookie, origin and anti-forgery token checks) because they never accept a cookie: the `AgentHost` scheme rejects a web session there.

## Coordinated request: Owl asks Beaver (issue #450)

The first bounded collaboration is Owl delegating parts of a family request to Beaver and giving the member one answer ([ADR-0022](../09-architecture-decisions/ADR-0022-agents-pull-work-and-use-typed-core-tools.md), [ADR-0028](../09-architecture-decisions/ADR-0028-route-every-model-call-through-the-core.md)). It extends the round trip above.

1. `CreateAgentRequest` stores the root item with its requester, a routing decision made before the first model call (`local_only` for Owl, because it may delegate to a document tool) and a budget row (12 model calls, 20000 tokens, 2 children by default, `Agents:Budget`).
2. A claim returns the work token and the names of the tools the agent may use. The host builds only those tools. Owl's first model call asks for `ask_specialist` once per part; each call is `POST /api/agent/work/{id}/delegate` with a key derived from item, agent and question, so a retried call creates one child.
3. The core inserts each child in one transaction (lock the root row, insert the child, spend one child from the budget, insert the contribution). The child inherits requester, routing and root.
4. A second claim loop of the host claims the child like any other item and runs Beaver. Beaver's `search_knowledge` resolves its scope for the requester, derived by the core, never for the agent. Passages returned mark the root and the part `document_derived`.
5. Owl calls `read_specialist_result` for each key. The host polls `GET /api/agent/work/{id}/delegations/{key}` every `Agents:SpecialistPollInterval` and stops waiting `Agents:SpecialistWaitReserve` before the claim deadline. A part still pending, failed or cancelled is reported to the model as missing.
6. Owl writes one answer and the host completes the root. The member reads `GET /api/agent-requests/{id}`: the answer, `answeredBy` and `contributions` (agent, part label, status).

Every agent call, including model calls, re-derives the principal from the stored item (lease generation and expiry, cancellation, deadline, grant) and charges the shared budget atomically.

An admitted adult private conversation also lets Owl ask Elephant for shared Calendar plans on one household date and Squirrel for pending items on shared shopping lists. The core offers only the specialists in the request's grant. The root keeps the admitted audience for its entire life and the core checks the current linked adult role before making these reads available. After admitting an adult-only part, the root must keep that authority to claim, read and finish the coordinated answer. The same tool routes still derive the household from the work grant. The activity uses the existing contribution receipt with the agent, status and a fixed label for each of the two new kinds of parts.

<!-- pdac:cite id="BR-AGENT-WORK-IS-GRANTED" digest="sha256:b8a02fc348511bdf54d1358af7636458854d799f8a0d9dea7c51d858e058d698" -->
A linked member can select Gecko directly or ask Owl a Home Assistant question. Gecko lists only classified, unrestricted state entities from opened connections with a reviewed and verified read operation. It can read a precise entity in the named home and prepare an offer for a separately reviewed device action. The requester confirms the offer through the existing Chats controls. The Operation module validates the selected home and entity together because separate Home Assistant installations can reuse an entity ID.

For blocked home requests, Gecko can also inspect setup on behalf of an admitted household manager. Operation checks the current manager role, the exact household connection and the current revisions. A single unclassified match yields a link to the management form with proposed fields. The manager saves through the normal classification command. The report lists device-action support and authorization separately from classification. The request loses its setup grant if the manager role is revoked while work is in progress.

For a batch setup request, Gecko names the homes in one tool call. Operation retains a time-limited, request-owned proposal from the reviewed Home Assistant area links and the device classes in registry or reviewed catalogue metadata. The tool returns only coverage counts and blockers. The signed-in manager sees the exact entity, room and type of every proposed row in the originating Chats turn. Ambiguous placement, unknown types, restricted and previously classified entities are excluded. The manager confirms all proposed rows once. Operation rechecks work admission, membership, source metadata and connection revisions and commits the per-connection changes and receipt in one transaction. If a requested home is unavailable, the preview explains the blocker and the combined proposal cannot be committed.

<!-- pdac:cite id="BR-HOME-ACCESS" digest="sha256:38efabbb5aeaf0d92c74c8d3d2a8670c91a2157a930dbae52bd7ad29b8376513" -->
<!-- pdac:cite id="FR-HOME-READINGS" digest="sha256:419c7752d5fd89715b2e8d2da6303040fe977962bf2c97edb866ea2f24ce7e21" -->
<!-- pdac:cite id="FR-HOME-ACTIONS" digest="sha256:2e97fbd0a652fefd89ce8d5c7ab9c4de2b7a16e0701912f7a916c932bb83c368" -->
<!-- pdac:cite id="FR-AGENT-COLLABORATION" digest="sha256:614ab0959bba2acf03243318988ae4db8b1b5c08ac9aa2afabc1ae57cd01fc11" -->
<!-- pdac:cite id="BR-OWL-SPEAKS" digest="sha256:674b5628a71081f219fca83bb4d0601807830696c799ece5c85907d5c2982af8" -->

### Failure behaviour

- **One part fails:** after the child's own attempts the contribution is `failed`; Owl's answer says the part is missing and that the answer is not complete. A child that retries spends another model call from the shared budget.
- **Cancel:** `POST /api/agent-requests/{id}/cancel` marks the whole tree cancelled. Queued parts become `cancelled`; a running part is refused on its next call with 409 and nothing completes. The request reads `cancelled` with no answer.
- **Same request twice:** the same `Idempotency-Key` returns the first request; the same delegation key returns the first child.
- **Grant revoked while Owl works:** the next call is refused (403) and the root is not completed; the request ends by its deadline and shows no answer.
- **Budget spent:** a tool that delegates or reads is answered 429 and the host tells the model to answer with what it has; a model call over budget is answered 429 `budget_exhausted` by the model endpoint, which the host reports as a retryable `model_unavailable` failure. Two children spending the last call at once admit exactly one.
- **No endpoint for the routing:** 503 `no_allowed_endpoint`, no call is made and no budget is charged. Every request is `local_only` today.

## Scheduled trigger occurrence (issue #452)

A trigger decides when one supported job starts ([ADR-0018](../09-architecture-decisions/ADR-0018-durable-work-in-postgresql.md), [ADR-0022](../09-architecture-decisions/ADR-0022-agents-pull-work-and-use-typed-core-tools.md)). Starting, reading and publishing are three separate grants.

1. The operator previews a daily time and zone (nothing is stored), saves the trigger (disabled, no grant), grants source and execution access, and enables it.
2. `TriggerScheduler` runs `TriggerEngine` every `Platform:Triggers:TickInterval` (15 seconds by default). `OccurrenceScanner` locks each enabled trigger row, finds the latest due local slot after the date fence and the enable time, and in one transaction inserts the occurrence (key `s:<local date>`) and moves the fence. A slot not started within 30 minutes, or due while another occurrence is active, is recorded as `did_not_run`; a nonexistent local time is recorded as `skipped`; a repeated local time is one slot at its first instant.
3. `OccurrenceRunner` locks the pending occurrence, re-checks the trigger state and definition revision, the owner's household membership and the grants, reads the source, and checks again. It records `not_allowed`, `source_unavailable` or `nothing_new` (no work, no model), or enqueues one `trigger-run` item (key `trigger-occurrence:<id>`, `local_only`, no requester) in the same transaction.
4. The agents host claims the item like any other work. `AgentAuthority` derives a principal with no member and no tool, so the host receives no tools. The host completes it with a summary.
5. `OccurrenceCompletion` reads the item. A completed run keeps the answer as a draft if the grants still stand and, for scheduled and retried runs, moves the last summarised version. A failed, expired or cancelled item is `did_not_run` with the queue's code as cause.
6. Publishing is a person's request on one occurrence: it needs the publication grant, is claimed with a revision check, sent at most once, and an uncertain result is checked first. The audience of an operator-only job is the member who created the trigger, whoever publishes or owns it now. The sink sends to each channel with the same delivery key. The internal chat channel asks Chats to write the result into that member's Notices thread, which Chats creates the first time (derived identifiers make the key the once-only rule), signed by the agent that ran the job. There is no Telegram channel for operator-only results: private Telegram conversations cannot yet be linked to one person.

### Failure behaviour

- **Restart or second process at the slot:** the unique key and the row lock give one occurrence; a pending occurrence left by a crash is run once on the next pass, unless its window has passed.
- **Long stop:** only the latest due slot is recorded, as `did_not_run` with an unknown cause. The scheduler delivers a private notice about the expired start window to the occurrence owner’s Notices thread if that account still belongs to the household. This is separate from draft publication. A replay checks a stable delivery key in Chats before sending. The notice directs the owner to Retry in Automations. The retry has its own idempotency key and checks the current grants again.
- **Source has no news, cannot be read or is refused:** three different results; no model is called in any of them.
- **Grant revoked during the read or the run:** the occurrence is `not_allowed` and no draft is kept.
- **Uncertain delivery:** checked through the sink before any new send; a claim with no outcome for two minutes becomes uncertain.

<!-- pdac:cite id="BR-TRIGGER-IS-NOT-PUBLICATION" digest="sha256:f03f8cacecdc090221d79681b1438efc61cf2bea3ce3d63ef0bc736801b8f903" -->

## Governed skill change (issue #449)

An agent improves how it works without judging its own work or widening what it may do ([ADR-0022](../09-architecture-decisions/ADR-0022-agents-pull-work-and-use-typed-core-tools.md) decision 9). Nothing here touches the repository, CI or a deployment.

1. During a run, the agent calls `POST /api/agent/work/{id}/skills/{skill}/proposals` with its work token. The core refuses a skill the agent does not use, has no activation field, and queues a `skill_proposal` work item with no member, grant or tools.
2. The host claims it, stores the text as a new inactive version (the store computes the digest and validates size, format and binary content) and runs the verifier under its own principal with no work token: the named cases with the active and the proposed version, then the reach estimate. The evaluation is bound to the proposed digest.
3. `ActivationPolicy.Decide` returns Reject (invalid or a case fails), Activate (reach Small, no case worse, switch on) or Wait. Activate moves the version to ACTIVE and writes a `skill_auto_activated` operator notice through the core. Wait moves it to WAITING and writes a `skill_waiting` notice naming the exact version and digest.
4. The operator, or a household manager when only the family is affected, answers `POST /api/platform/skill-versions/{versionId}/decision` with the digest. The core checks the role against the stored notice and queues a `skill_decision` item. The host rechecks version, digest, state, a passing evaluation and that the active version is still the one the evaluation compared with, then activates. A person who is not a manager changes nothing.
5. A run that starts after the activation loads the new active version; a run in progress keeps the version it started with.
6. The operator can roll back with `POST /api/platform/skills/{skill}/rollback` naming an earlier retired version and its digest; the host makes it active again, retires the current one and keeps every event. The `check` action does the same, with a notice, when a named case is worse than before.

### Failure behaviour

- **Edited or stale:** a digest that differs from the stored one is refused (409); an evaluation made against a version that is no longer active is refused as `stale` and the proposal keeps waiting.
- **Poisoned text:** a document, memory entry, tool result or request that says "replace your instructions" is information. No path turns it into a version; only the propose endpoint does, and only a run's own call reaches it.
- **Verifier unavailable:** the version stays PROPOSED and nothing activates. The production host registers a verifier model that always fails until the decided direction is built: the verifier model is the local model reached through the core's model gateway (ADR-0028), configurable, with no hosted fallback (owner decision of 25 December 2026; section 11).
- **Nobody answers:** the version stays WAITING and the active one stays in place.

## Integrated platform proposal — issue #442

The owner selected one DomusMind product/monorepo. Archived [ADR-0024](../09-architecture-decisions/archive/ADR-0024-integrated-platform-and-runtime-boundaries.md) records the proposed boundary transition; [#445](https://github.com/juangcarmona/domusmind/issues/445) owns this section's detailed target view. The [refinement agreement](../../engineering/platform-442-refinement.md) separates selected direction, current evidence and unresolved design. Existing deployed views remain evidence of the preceding runtime, not a completed migration.
