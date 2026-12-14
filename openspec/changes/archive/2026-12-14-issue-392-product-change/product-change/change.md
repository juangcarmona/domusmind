---
id: CHG-TELEGRAM-FAMILY-GROUP
type: product-change
title: Add closed-family Telegram assistance and authorized publications
status: applied
base-revision: '526fa7263fa22003017d7bf33f37630c59fa56f8'
operations:
  add:
    - ACT-TELEGRAM-BOT
    - ACT-TELEGRAM-PUBLICATION-SCHEDULER
    - TERM-TELEGRAM-FAMILY-GROUP
    - TERM-TELEGRAM-BOT-IDENTITY
    - TERM-TELEGRAM-EXPLICIT-MENTION
    - TERM-TELEGRAM-GROUP-ANSWER
    - TERM-TELEGRAM-AUTOMATED-PUBLICATION
    - TERM-TELEGRAM-JOB-AUTHORIZATION
    - TERM-TELEGRAM-ATTRIBUTION
    - TERM-TELEGRAM-DELIVERY-OUTCOME
    - BR-TELEGRAM-CLOSED-AUDIENCE
    - BR-TELEGRAM-JOB-POLICY
    - BR-TELEGRAM-DELIVERY
    - UC-TELEGRAM-PAIR-GROUP
    - UC-TELEGRAM-ASK
    - UC-TELEGRAM-CONFIGURE-JOB
    - UC-TELEGRAM-PUBLISH
    - FR-TELEGRAM-PAIRING
    - FR-TELEGRAM-REPLY
    - FR-TELEGRAM-PUBLICATION
    - QR-TELEGRAM-PRIVACY
    - SB-TELEGRAM-GROUP-READ
    - SB-TELEGRAM-ORDINARY-MESSAGE
    - SB-TELEGRAM-OUTSIDER-PAUSE
    - SB-TELEGRAM-DAILY-AGENDA
    - SB-TELEGRAM-UNCERTAIN-DELIVERY
    - SB-TELEGRAM-ACTION-TO-INBOX
  modify:
    - BC-CHATS
    - CON-PRODUCT-CURRENT-SCOPE
    - CON-PRODUCT-NON-GOALS
    - CON-PRODUCT-NO-MAGIC-AUTOMATION
    - CON-PRODUCT-PHASED-ROADMAP
  remove: []
unaffected:
  - scope: product
    cause: CON-PRODUCT-CURRENT-SCOPE
    relationship: applies-to
    cause-digest: sha256:3007878ee7c5bec9bc3b215d06109510cca03d5e5b61519042dda6c141eaa13e
    reason: The only expansion is the explicit closed Telegram channel and scoped
      read-only publications represented by the new artifacts. Existing
      household contexts, source privacy, approved-write boundaries and all
      other integration exclusions retain their meaning.
  - id: BC-CALENDAR
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:a365941e30ed9ca7e5a897db9bfbf057484fb0f87caa0c7a2dc4fdb1275c771f
    cause-digest: sha256:c69d0e5492daa9dc1e547f30c488884f910fbfb0ebd6030c6abbbc8e5cba9c40
    reason: Calendar retains Plan ownership, read-only imported personal entries and
      temporal semantics. Telegram only reads audience-safe projections and
      never changes plans, reminders or subscriptions.
  - id: BC-FAMILY
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:1b48c9a4b2eba0dfb34314f7afbe1b5801e4f8c41e0ab5a586a9e7da57f7ee4f
    cause-digest: sha256:c69d0e5492daa9dc1e547f30c488884f910fbfb0ebd6030c6abbbc8e5cba9c40
    reason: Household structure, adult manager authority and account-to-person links
      remain owned by Family. A Telegram bot is an integration identity and
      pairing never creates a Member or changes membership.
  - id: BC-LISTS
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:7a770f21b03b8d0f769f46552bc0ef53fd885d5ce0ab41d081d831d2aa74ae4c
    cause-digest: sha256:c69d0e5492daa9dc1e547f30c488884f910fbfb0ebd6030c6abbbc8e5cba9c40
    reason: Lists retains private/shared visibility and all List Item mutation
      rules. Telegram reads only group-shareable Lists, performs no mutation and
      directs requested changes to authenticated Inbox capture.
  - id: BC-MEAL-PLANNING
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:bb3de4faf9d7ae3434d0db4180f005236ef81bc3ab84875aaa364e97ac3e66bd
    cause-digest: sha256:c69d0e5492daa9dc1e547f30c488884f910fbfb0ebd6030c6abbbc8e5cba9c40
    reason: Meal plans, recipes and explicit shopping-list derivation keep their
      existing ownership. Read-only Agenda projection does not add meal edits or
      automatic Tasks.
  - id: BC-RESPONSIBILITIES
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:031c9bd3da1ee33bb97c7f5b66f5d37827db17703653d1b00013680d61c55e58
    cause-digest: sha256:c69d0e5492daa9dc1e547f30c488884f910fbfb0ebd6030c6abbbc8e5cba9c40
    reason: Area ownership and support stay in Responsibilities. Telegram may read
      group-shareable accountability but does not assign work or change owners.
  - id: BC-TASKS
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:30abcef1a1eaa3f38dfcb0ada4d54bb3a4f83b4b9c50f1ae3d68b0faa4f835d3
    cause-digest: sha256:c69d0e5492daa9dc1e547f30c488884f910fbfb0ebd6030c6abbbc8e5cba9c40
    reason: Tasks and Routines keep explicit creation, assignment and lifecycle
      rules. A publication job is neither a Routine nor permission to create or
      complete Tasks.
  - scope: product
    cause: CON-PRODUCT-NON-GOALS
    relationship: applies-to
    cause-digest: sha256:d3d63091e106f971eaf448d3d1317c9197abe5b268fa78b44786e9603ea30691
    reason: The narrow Telegram exception does not turn DomusMind into a generic
      messenger, finance tool or administration dashboard. Other product
      non-goals and existing context responsibilities are unchanged.
  - scope: product
    cause: CON-PRODUCT-PHASED-ROADMAP
    relationship: applies-to
    cause-digest: sha256:6e78dd07b6fa9efe16b2ae9b1f16dff143499c9e7aece2fb764105fe9cf19f42
    reason: The additive Telegram decision does not accept the rest of V3, change
      existing product lifecycle rules or attest implementation/release. Other
      roadmap items retain their independent acceptance gates.
  - id: UC-ASSISTANT-CONFIGURE-PROVIDERS
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:4368dc7f90d60dfc87ce6d3313e2865ec897854ece9e4cbc1f064356c53a4820
    cause-digest: sha256:a25351cc6e43e98d99e98ff7546ea4ce0ff0bc6e8d05a65e77b0c23ac7596f03
    reason: The existing manager-controlled ordered route, credential secrecy and
      capability checks remain intact. Telegram adds audience minimization and
      disclosure checks rather than changing provider configuration.
  - id: UC-CHAT-ASK-ASSISTANT
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:0d58faa2d48485053d947a4c8b633b6aa4ab261d633894f5e4fa133f4715f9d6
    cause-digest: sha256:a25351cc6e43e98d99e98ff7546ea4ce0ff0bc6e8d05a65e77b0c23ac7596f03
    reason: "This is the existing web Chat thread use case: explicit @dm, stored
      answers and supported Inbox proposal staging. The separate Telegram use
      case does not change it."
  - id: UC-CHAT-USE-CONVERSATIONS
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:0c31f7ee0c36782714b7ad98cc79e6d4a7a5458e2d5309141c7d10ea3c496f8c
    cause-digest: sha256:a25351cc6e43e98d99e98ff7546ea4ce0ff0bc6e8d05a65e77b0c23ac7596f03
    reason: Persistent household/private web conversations and participant access
      remain unchanged. Telegram has no shadow thread or mirrored conversation
      history.
  - id: TERM-ASSISTANT-PROVIDER-TARGET
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:3dae47c4e9e1adb8f0d1ec16d5de18e3261adb0c39874806472f318cda3fee4b
    cause-digest: sha256:a25351cc6e43e98d99e98ff7546ea4ce0ff0bc6e8d05a65e77b0c23ac7596f03
    reason: An endpoint/model and its credential boundary keep the same meaning. A
      configured target still grants no data access; Telegram supplies a
      separately audience-authorized context.
  - id: TERM-ASSISTANT-RESPONSE
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:0c0085ba615181c04dc5f487b86d3d03013b4180202ebca559b55a4e5cec9bec
    cause-digest: sha256:a25351cc6e43e98d99e98ff7546ea4ce0ff0bc6e8d05a65e77b0c23ac7596f03
    reason: This term remains a stored response in a web Chat thread after @dm. A
      Telegram group-visible answer has a distinct term and transient retention.
  - id: TERM-CHAT-MESSAGE
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:1eb172300547a4ce59bd91907c639652eb389cef9602670911bc5c27ddcf08d1
    cause-digest: sha256:a25351cc6e43e98d99e98ff7546ea4ce0ff0bc6e8d05a65e77b0c23ac7596f03
    reason: This remains a household-member contribution retained in a web thread.
      Transient Telegram invocation is not a ChatMessage and creates no shadow
      history.
  - id: TERM-CHAT-THREAD
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:361bf9e8d9655b2ea3e16b509ac34e375fad829671f85a32386f43bc77ffe73e
    cause-digest: sha256:a25351cc6e43e98d99e98ff7546ea4ce0ff0bc6e8d05a65e77b0c23ac7596f03
    reason: Household/private web conversation participants and stored history
      remain unchanged. A paired Telegram destination is a different explicitly
      defined audience.
---

## Problem

The household cannot use its closed Telegram group for authorized household questions or periodic read-only publications under the current definition. Existing web assistant permissions authorize neither an external audience nor unattended publication, and a restricted child-agenda grant does not cover broader household reads.

## Intended Product Outcome

One explicitly paired private family group per household can receive text answers to actual bot mentions anywhere in original messages. Every human recipient must be a currently authorized person of that household. The bot has its own integration identity and bounded grants. Separately enabled jobs can read, produce and publish approved results to that same verified audience without changing household records. Web Chats remains available with its existing thread history and privacy. Telegram has no DomusMind conversation history.

## Rationale

The supplied owner decisions select a closed household audience rather than broader disclosure. Verbatim: “ONLY the closed family group. Every human recipient must be an authorized member of the same household. No outsiders or broad disclosure exception. The bot is a separately authorized integration identity, never an invented family Member. A user's private read permission alone never authorizes group disclosure.”

The trigger decision is explicit. Verbatim: “Explicit actual mentions of this bot anywhere in the message trigger replies in that group. Ordinary conversation does not invoke models or enter model history. No private-chat-first detour, no full-history mirroring, no voice/attachments in this slice.”

Scheduled publication is a distinct grant, not a human impersonation or write grant. Verbatim: “Recurring jobs may read/produce/send approved results; they do not mutate household records. User action requests remain Inbox proposals requiring normal approval. Notification retry does not repeat inference or domain actions; uncertain delivery is visible and never claimed exactly once.” The smallest first slice directs Telegram action requests to authenticated Inbox capture, without automatically retaining or copying Telegram text.

Retention is resolved. Verbatim: “DomusMind keeps NO Telegram conversation history. Ordinary messages are never ingested. Explicit invocation and generated reply content are transient execution data, erased after completion and no later than 24 hours after receipt; exhausted/uncertain deliveries retain only redacted metadata, not content. Durable minimal delivery metadata (opaque occurrence/update IDs, destination binding, status, timestamps, retry count, redacted error category) lasts 30 days, then is automatically deleted. Pairing/grant/schedule security audit records retain actor/action/time and binding IDs for 90 days after revocation, with no message bodies or credentials. Telegram retains messages under its own policy; disclose this and provide deletion instructions rather than promising remote deletion. Operational logs never contain message bodies/tokens.”

Scheduling defaults are resolved. Verbatim: “group manager explicitly enables each schedule and its audience. Initial suggested daily agenda is 09:00 Europe/Madrid only when explicitly selected; default quiet hours 22:00–08:00 in the job timezone, configurable. Skip occurrences within quiet hours or more than 30 minutes overdue; no backlog flood. A job executes once per local calendar occurrence across DST folds, skips nonexistent local times, and rechecks authorization before sending. At most three retries for definitely retryable transport errors within that 30-minute window; ambiguous post-send failure becomes uncertain without automatic resend. Restrict one active execution per job and household, with a durable occurrence key.”

Use the first instant of a folded local slot, with one shared occurrence identity; do not generate a second occurrence for the repeated time. Require renewed explicit enablement after audience, producer, scope, schedule or timezone changes. These choices make the supplied rules unambiguous without widening authority.

## Affected Product Areas

Chats gains a bounded external interaction channel but not external conversation storage. Household identity and access remain authoritative for every human binding. Calendar, Tasks, Lists and Areas remain the owners of the group-shareable information read. Inbox remains the sole approval route for supported household changes. Scope and roadmap constraints gain only this explicit exception. Privacy, job timing and delivery outcomes become verifiable product obligations.

## Open Questions

None. The decisions above authorize preparation only. Approval of this exact candidate, deterministic overlay validation and trusted apply remain later checkpoints.

## Product Acceptance

- One private group is explicitly paired by a household manager; all human recipients are bound and authorized in the same household. Uncertain roster, outsiders, unexpected bots, destination changes or revocation prevent data disclosure until reconciled. The definition does not promise complete roster discovery from Telegram.
- Actual mention position does not change eligibility. Ordinary, anonymous, forwarded, unbound and other-bot messages cannot invoke household capabilities. Private-chat-first onboarding, voice and attachments are not required or accepted.
- Answers use existing authorized reads for household Agenda, Tasks, Lists and Areas, with separate whole-audience disclosure checks. Private lists, private Chat history and owner-only external entries remain private. A child-agenda grant does not silently expand.
- A manager sees and explicitly enables each publication's producer, scope, destination, schedule, timezone, quiet hours and disclosures. Pause and revoke block queued work and retries. Jobs never write household records.
- Daily Agenda at 09:00 Europe/Madrid is optional and explicitly selected. Quiet hours default to 22:00–08:00. Quiet-hours and over-30-minute-late occurrences are skipped, DST folds share one occurrence, nonexistent times are skipped, and backlog is not replayed.
- Duplicate occurrences and update redelivery do not regenerate results or repeat actions. One execution per household/job is active. At most three definitely retryable transport retries occur within the occurrence window; uncertain sends are visible and not automatically repeated. Delivery confirmation does not mean every person read the message.
- Telegram content is transient and erased after completion, with an absolute 24-hour limit; delivery metadata lasts 30 days and security audit metadata 90 days after revocation. No message bodies or credentials enter logs or durable history. External retention and deletion limits are disclosed.
- Telegram requests for changes direct people to authenticated Inbox capture and normal explicit approval; web Chats remains unchanged.
- The complete overlay validates with the pinned provider against the unchanged current accepted model before publication. No validation pass or product acceptance is asserted by this draft.

## Out of Scope

Implementation, runtime pairing or grant changes, enabled timers, deployment, branches, publication effects, merge and release. No rewrite of historical changes or retirement of web Chats, including any implication drawn from another issue. No generic messenger, private Telegram assistant, message mirroring, voice, attachments, outsourced authorization, autonomous household writes, new proposal types, calendar write-back or broader integration catalogue. Family structure, existing domain lifecycles, source privacy rules, provider routing, meal planning and asset ownership are checked neighbours left unchanged. Concrete ingress, egress, scheduling ownership and any cross-repository dependencies belong to later architecture decisions, not this product overlay.
