<!-- pdac-scope: cited -->

# Telegram assistance in one closed family group

## Why

Issue #392 requests the first product-definition deliverable for epic #391: household questions and explicitly authorized periodic publications in a Telegram family group. The accepted model excludes external messaging; its explicitly invoked web assistant and personal child-agenda delegation do not authorize group disclosure or scheduled work. This is a new idea candidate, not feedback to an existing overlay.

## Requested Product Intent

A household manager can pair one private family group whose entire human audience consists of currently authorized people of that household. A separately authorized bot answers actual mentions anywhere in original text messages using only information allowed for both the requester and the whole audience. A manager can separately authorize a periodic, read-only publication to that same audience. Ordinary conversation never enters DomusMind conversation history or model context. Household changes still require authenticated Inbox capture, proposal review and explicit approval. Web Chats remains available and unchanged.

## Impacted Product Areas

- BC-CHATS: modify its external-message exclusion narrowly; retain web threads and their existing history and permissions.
<!-- pdac:cite id="BC-CHATS" digest="sha256:8bee3e6eae0eef994be3523b72a983cd4c98e8b3aa1d365da90fd7de7d24283f" -->
- CON-PRODUCT-CURRENT-SCOPE: add the closed Telegram channel and authorized read-only publications, without a general integration catalogue.
<!-- pdac:cite id="CON-PRODUCT-CURRENT-SCOPE" digest="sha256:86c4b7c550c3e4edf5c1f614510ece6a13274480c6333c7114e1a103f0219169" -->
- CON-PRODUCT-NON-GOALS: remove the blanket messaging-integration exclusion only for this bounded capability; DomusMind is still not a messaging replacement.
<!-- pdac:cite id="CON-PRODUCT-NON-GOALS" digest="sha256:c160eb224023060acce4f8643eac569f35e92218121a8f171dc8ac59debfcd7f" -->
- CON-PRODUCT-NO-MAGIC-AUTOMATION: distinguish explicitly enabled publication authority from record-changing authority and from the web @dm trigger.
<!-- pdac:cite id="CON-PRODUCT-NO-MAGIC-AUTOMATION" digest="sha256:57f1dd3c04450536f959ee84803b429703e090c02f5eb7445450218da0cde161" -->
- CON-PRODUCT-PHASED-ROADMAP: record a narrow additive Telegram proposal, not acceptance of all intelligence/integration work or evidence of delivery.
<!-- pdac:cite id="CON-PRODUCT-PHASED-ROADMAP" digest="sha256:859d7a74c5dcf53c28878909df883dbf033a92d56cf8ebac3b5a6ee0305f4c87" -->
- BR-INBOX-REVIEW-AND-EXECUTION and BC-INBOX: depended on, unchanged. Telegram directs action requests to existing authenticated capture; no message mirroring, new action type or approval channel.
<!-- pdac:cite id="BR-INBOX-REVIEW-AND-EXECUTION" digest="sha256:4cefc25292234d58d9972915de22d8811ee3bb7b3989512d161482347dc0b267" -->
<!-- pdac:cite id="BC-INBOX" digest="sha256:dc000d44ca9852b67481248905e09f5116b84637d4cc725137ab80dc4524498e" -->
- BR-CHAT-ASSISTANT-READ-ONLY: depended on as the preserved web-only interaction, not repurposed as unattended job authority.
<!-- pdac:cite id="BR-CHAT-ASSISTANT-READ-ONLY" digest="sha256:d8dd787f0b4bb9bbaaac8e897ecd777ad057866d3e8288a1d060bb1c0dc6321f" -->
- QR-ASSISTANT-PROVIDER-PRIVACY: preserve web provider protection; the new Telegram privacy obligation adds audience intersection, retention and external delivery disclosures.
<!-- pdac:cite id="QR-ASSISTANT-PROVIDER-PRIVACY" digest="sha256:17c1d2b4e0e56c4edea6f365bf389d232ba0772e52dd327c8b9ae907b7e2d614" -->
- BR-LISTS-PRIVATE-LIST and the [then-current external calendar owner-scope rule](https://github.com/juangcarmona/domusmind/blob/c7894d548eebd313e579c09cf9e2bcd0f22453fd/docs/product/model/business-rules/br-calendar-external-entries-owner-scope-only.md): unchanged restrictions at the time of this proposal; private information is never made group-shareable merely because an invoker can read it. The calendar rule was subsequently superseded by the shared-family-agenda Product Change.
<!-- pdac:cite id="BR-LISTS-PRIVATE-LIST" digest="sha256:27f8133a3b62fe78be068c439804784048af6cb561af6fc59443a1170b51b904" -->

## Neighbours Checked and Left Out

The full provider artifact inventory and all nine bounded-context definitions were considered before narrowing to Chats, household authorization, source privacy and Inbox. Family continues to own people and membership; Telegram never adds a bot as a Person. Calendar, Tasks, Lists and Responsibilities keep their existing query, ownership and mutation semantics. Meal Planning and Household Assets acquire no new direct bot capability; a household Agenda response may include only already-authorized, group-shareable projections, not new source operations.

UC-CHAT-ASK-ASSISTANT, FR-CHAT-ASK-ASSISTANT, QR-CHAT-PRIVATE-CONTENT, TERM-CHAT-THREAD, TERM-CHAT-MESSAGE and TERM-ASSISTANT-RESPONSE remain web-thread concepts. Their storage and privacy are not weakened. BR-ASSISTANT-PROVIDER-FALLBACK and provider configuration remain intact. FR-INBOX-REVIEW and LC-INBOX-PROPOSAL retain explicit per-proposal approval and no automatic retry of domain actions. The broader roadmap, existing record lifecycles, onboarding, web navigation and visual system need no changes.

## Clarification Report

The supplied @prodshape/core 0.25.0 reports provide inspect, direct/transitive impact, questioned relationships and exact citation payloads against baseline 7bd83404a4e38a411042879a3f56fa01bbfd9fe5b140a6c152c9c7ba7ad6e691. The initial comparison and a second pass immediately before the first delta reached the same bounded set below. Proposed-node relationships are authored relationships, not claims that the baseline graph already contains them. Polarity names describe mechanical review reasons, not authority to expand scope.

| Priority / changed or proposed nodes | Neighbour and relationship | Polarity / mechanical reason | Disposition |
| --- | --- | --- | --- |
| 1: BC-CHATS; CON-PRODUCT-NO-MAGIC-AUTOMATION | Existing applies-to edge from the constraint to Chats | Governance: global @dm-only wording and ingestion exclusion conflict with the proposed channel and jobs | Affected: qualify web semantics and add only the named Telegram exception |
| 1: CON-PRODUCT-CURRENT-SCOPE; CON-PRODUCT-NON-GOALS; CON-PRODUCT-PHASED-ROADMAP | TERM-HOUSEHOLD, TERM-PLAN, TERM-TASK, TERM-LIST and TERM-ASSISTANT-PROVIDER-TARGET via existing uses-terms and transitive defined-in | Dependency: expanding transport must not expand data ownership or all V3 scope | Affected constraints; neighbouring terms checked and unaffected |
| 1: ACT-TELEGRAM-BOT; TERM-TELEGRAM-BOT-IDENTITY; TERM-TELEGRAM-FAMILY-GROUP; BR-TELEGRAM-CLOSED-AUDIENCE; UC-TELEGRAM-PAIR-GROUP; FR-TELEGRAM-PAIRING | TERM-HOUSEHOLD and TERM-MEMBER via proposed uses-terms; BC-CHATS via defined-in, applies-to and bounded-context | Governance/dependency: a bot identity and a group audience cannot inherit human membership | New nodes affected; BC-FAMILY and its people/access definitions checked and unaffected |
| 1: TERM-TELEGRAM-EXPLICIT-MENTION; TERM-TELEGRAM-GROUP-ANSWER; UC-TELEGRAM-ASK; FR-TELEGRAM-REPLY | BR-TELEGRAM-CLOSED-AUDIENCE via governed-by/derived-from; existing private-list and owner-only-calendar rules through source selection | Governance: invoker authorization alone is insufficient disclosure authority | New nodes affected; source rules checked and unaffected, private data excluded |
| 1: TERM-TELEGRAM-JOB-AUTHORIZATION; TERM-TELEGRAM-AUTOMATED-PUBLICATION; ACT-TELEGRAM-PUBLICATION-SCHEDULER; BR-TELEGRAM-JOB-POLICY; UC-TELEGRAM-CONFIGURE-JOB; UC-TELEGRAM-PUBLISH; FR-TELEGRAM-PUBLICATION | BC-CHATS through defined-in/applies-to/bounded-context; no-magic constraint and Inbox rule as preserved governance | Governance: scheduled production must not become implicit household mutation or borrowed human authority | New nodes affected; Inbox lifecycle and domain commands checked and unaffected |
| 2: TERM-TELEGRAM-ATTRIBUTION; TERM-TELEGRAM-DELIVERY-OUTCOME; BR-TELEGRAM-DELIVERY | Publication and answer terms via uses-terms; publication use case through governed-by | Dependency: retries must refer to the same result and expose uncertain sends | New nodes affected; provider-fallback rules checked and unaffected |
| 2: QR-TELEGRAM-PRIVACY | Pairing, invocation, configuration and publication use cases via applies-to; provider target via uses-terms | Governance: transient content, external disclosure and security audit have different lifetimes | New node affected; existing web Chat/private Inbox privacy checked and unaffected |
| 2: SB-TELEGRAM-GROUP-READ; SB-TELEGRAM-ORDINARY-MESSAGE; SB-TELEGRAM-OUTSIDER-PAUSE; SB-TELEGRAM-DAILY-AGENDA; SB-TELEGRAM-UNCERTAIN-DELIVERY; SB-TELEGRAM-ACTION-TO-INBOX | Corresponding new use cases and rules via illustrates; FRs via scenario-ref | Dependency: examples make mention position, ordinary privacy, audience change, scheduled authority, uncertainty and write boundary observable | New nodes affected; existing web examples checked and unaffected |

No uncertain product decision is hidden in this report. Telegram cannot enumerate an arbitrary complete group roster through the Bot API, and known-member queries or counts alone cannot prove there are no outsiders. Manager-confirmed full roster, verified numeric bindings, current known-member/destination checks and membership-change observations are required together. Missing events, incomplete evidence, unexpected members/bots, bot removal, destination migration or inability to reconcile pause both replies and publications. Delivery must remain disabled wherever the required audience assurance cannot be established; design must not replace this rule with an optimistic API claim. This is a delivery feasibility condition, not permission for broader disclosure.

## Refinement pass

Fresh preparation at host-supplied source revision 526fa7263fa22003017d7bf33f37630c59fa56f8. No prior candidate was restored. The native host rejected an unquoted YAML title before any PR was published. Supervised maintainer recovery quotes that scalar, preserves existing artifact acceptance status and marks new proposed intent active for acceptance on merge. The Product Change manifest remains draft until a concrete, revision-bound delegated review. Provider overlay validation and citation checks precede publication; no Lighthouse checkpoint is invented. No product-semantic question is parked. Recommendations are the smallest read/publication slice: action requests direct people to Inbox rather than retaining Telegram text or adding an action executor.

### Resolved alternatives and owner answers

- Closed household audience, not outsider access: “ONLY the closed family group. Every human recipient must be an authorized member of the same household. No outsiders or broad disclosure exception. The bot is a separately authorized integration identity, never an invented family Member. A user's private read permission alone never authorizes group disclosure.”
- Mention anywhere, not leading-mention-only and not ordinary-message ingestion: “Explicit actual mentions of this bot anywhere in the message trigger replies in that group. Ordinary conversation does not invoke models or enter model history. No private-chat-first detour, no full-history mirroring, no voice/attachments in this slice.”
- Per-person binding, not human credential reuse: “Authorized family members link their Telegram identity through existing authenticated household access. Anonymous/forwarded/unbound senders and other bots cannot invoke household capabilities.”
- Separate publication grant, not automatic record-changing authority: “Recurring jobs may read/produce/send approved results; they do not mutate household records. User action requests remain Inbox proposals requiring normal approval. Notification retry does not repeat inference or domain actions; uncertain delivery is visible and never claimed exactly once.”
- No conversation archive: “DomusMind keeps NO Telegram conversation history. Ordinary messages are never ingested. Explicit invocation and generated reply content are transient execution data, erased after completion and no later than 24 hours after receipt; exhausted/uncertain deliveries retain only redacted metadata, not content. Durable minimal delivery metadata (opaque occurrence/update IDs, destination binding, status, timestamps, retry count, redacted error category) lasts 30 days, then is automatically deleted. Pairing/grant/schedule security audit records retain actor/action/time and binding IDs for 90 days after revocation, with no message bodies or credentials. Telegram retains messages under its own policy; disclose this and provide deletion instructions rather than promising remote deletion. Operational logs never contain message bodies/tokens.”
- Explicit scheduling, not server-local assumptions: “group manager explicitly enables each schedule and its audience. Initial suggested daily agenda is 09:00 Europe/Madrid only when explicitly selected; default quiet hours 22:00–08:00 in the job timezone, configurable. Skip occurrences within quiet hours or more than 30 minutes overdue; no backlog flood. A job executes once per local calendar occurrence across DST folds, skips nonexistent local times, and rechecks authorization before sending. At most three retries for definitely retryable transport errors within that 30-minute window; ambiguous post-send failure becomes uncertain without automatic resend. Restrict one active execution per job and household, with a durable occurrence key.”

These answers resolve materially different outcomes for audience, identity, trigger, data scope, timezone, quiet hours, DST, retry, history and write authority. The timezone is a per-job choice, not a new inferred household setting. For a DST fold the first scheduled instant is the sole due instant; the repeated wall-clock slot shares its occurrence identity. Quiet hours include their start and exclude their end. Changes to schedule, zone, scope, producer or group require explicit manager enablement again and do not replay previous occurrences. The first publication producer is the household Agenda read/summary producer; optional inference remains inside the authorized scope and declared provider route.

Readiness: no material product decisions remain unresolved within this bounded proposal. Overlay validation is pending with the trusted host; this is not an approval or apply receipt.

### Reconciliation and later delivery boundaries

The historical CHG-CONVERSATIONAL-ASSISTANT manifest excludes external platforms; it is historical evidence, not a file to rewrite. This candidate changes current exclusions in the accepted-model overlay while retaining that change's web behavior. The current Chats specification remains a web-thread consumer, including stored messages and its leading @dm description; Telegram's actual-mention-anywhere rule is separate. Its existing spec wording is not used to authorize Telegram data.

Issue #213 was referenced by the request but its contents were not supplied. No claim is made about its state or any authority to retire web Chats. Any later delivery reconciliation with #213 must preserve web Chats unless a separate explicit product decision changes that intent.

Architecture references reviewed: docs/architecture sections 02, 03 and 04, and ADR-0012. Preserve the domain-centric modular monolith, internal mediator, explicit contracts/mapping and event collaboration. Prefer assessing reuse of Herd's gateway/agent and Telegram mechanisms. A later architecture stage must name ingress, egress and scheduling owners; if Herd changes are needed it must identify the exact repository and dependent issue before implementation. This candidate neither selects an undocumented cross-repository dependency nor authorizes such edits.

The installed mechanism is explicit human product approval, represented later by status approved, followed by deterministic ProductShape apply and a separate human acceptance/merge. The supervised maintainer recovery validates the exact overlay with the same pinned ProductShape provider, records approval bound to the reviewed Git commit and baseline, applies explicitly through that provider, and obtains separate checked merge acceptance. The failed native publication is not represented as a successful checkpoint. Neither the prior delegated answers nor this draft approve an unseen overlay. Apply, implementation, merge and release remain separate effects.

<!-- pdac-drift ids="BC-CHATS,CON-PRODUCT-CURRENT-SCOPE,CON-PRODUCT-NON-GOALS,CON-PRODUCT-NO-MAGIC-AUTOMATION,CON-PRODUCT-PHASED-ROADMAP" summary="Propose a closed Telegram family-group channel and explicitly authorized read-only publications while preserving web Chats and Inbox approval" -->

## Open Questions for the Product Owner

None. Review and approval of the actual validated candidate are still required; no acceptance is inferred.
