# Telegram Family Group Specification

<!-- pdac-scope: cited -->

## Purpose

One closed, private family group can ask the paired bot household questions and receive explicitly enabled read-only publications. This is the behavior defined by CHG-TELEGRAM-FAMILY-GROUP; this specification does not attest implementation or deployment. Web Chats remains a separate persistent conversation surface.

<!-- pdac:cite id="BC-CHATS" digest="sha256:a25351cc6e43e98d99e98ff7546ea4ce0ff0bc6e8d05a65e77b0c23ac7596f03" -->
<!-- pdac:cite id="CON-PRODUCT-CURRENT-SCOPE" digest="sha256:3007878ee7c5bec9bc3b215d06109510cca03d5e5b61519042dda6c141eaa13e" -->

## Requirements

### Requirement: Pair a complete authorized household audience

An authenticated household manager SHALL pair at most one private group per household. Every human recipient SHALL individually prove a numeric Telegram identity through authenticated access to that same household. Numeric bot, group and person bindings, explicit integration scope, manager-confirmed complete roster and current membership evidence SHALL establish eligibility. Pairing SHALL NOT create a household Person or silently expand an existing grant. Uncertain audience or destination SHALL pause household-data replies and publications until reconciliation.

<!-- pdac:cite id="FR-TELEGRAM-PAIRING" digest="sha256:05f59ee070641d886da38399e14adb41e5b108ab5788f9725e63207b8e552a56" -->
<!-- pdac:cite id="UC-TELEGRAM-PAIR-GROUP" digest="sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced" -->
<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:cd117a6242ad1a1c679070396eb8caa114765cb54786ffeae0681212f8f0d64c" -->

#### Scenario: Explicit pairing does not enable schedules

- **GIVEN** every human has a verified authorized binding and complete current audience evidence is available
- **WHEN** the manager pairs the private group and bot
- **THEN** the pairing becomes usable without creating a Person or enabling a job

#### Scenario: Unknown audience blocks disclosure

- **GIVEN** a previously valid group gains an outsider, unexpected bot or unknown participant, or membership evidence is lost
- **WHEN** an invocation or pending publication is evaluated
- **THEN** household reads, provider context construction and sends are blocked until manager reconciliation
- **AND** counts or successful checks of known people alone are not presented as complete roster proof

#### Scenario: Revocation and migration stop old work

- **GIVEN** a person binding, integration grant or pairing is revoked, or the destination migrates
- **WHEN** queued work or a retry attempts to proceed
- **THEN** old authority cannot disclose data or silently redirect to a new group

### Requirement: Process actual mentions and discard ordinary conversation

Only an original text message from a currently authorized bound human in the paired group containing an actual mention of that bot SHALL invoke household assistance. Mention position SHALL NOT matter. Other-bot, anonymous, forwarded, unbound, wrong-destination and non-mention messages SHALL NOT invoke household capabilities. Ordinary text SHALL be discarded before persistence, household reads, inference or conversation history. Transport eligibility filtering SHALL NOT grant permission to retain ordinary content.

<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:ce06f74ab85e07fd4d579e98cdba1e79c91bd5f58ddea665b2217622547cae3b" -->
<!-- pdac:cite id="UC-TELEGRAM-ASK" digest="sha256:aeba7a2b719a67f822c940a0f73d8f4c6795efc9fc7ced6a2c9f3346e3bddcfc" -->
<!-- pdac:cite id="TERM-TELEGRAM-EXPLICIT-MENTION" digest="sha256:130e15c182e8b3cd3ac829e662527796edeac9c20432c9f3ea87019f86d0084f" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:8de73508423e3872f1d1d09e585e5057b1e90ce9acf1a53fd953d4c7837150a4" -->

#### Scenario: A mention in the middle works in Spanish

- **GIVEN** an eligible sender and current whole-audience authority
- **WHEN** an original Spanish household question contains the actual bot mention in its middle, including text before it with emoji
- **THEN** the question can receive a concise Spanish answer in that same group

#### Scenario: Ordinary conversation stays outside inference

- **WHEN** a person posts without mentioning the paired bot, mentions another bot or only replies to a bot message
- **THEN** no assistant answer, household query, model invocation or retained message body results

#### Scenario: Explicit help explains available conversation without reading household data

- **GIVEN** a bound member and current whole-audience authority
- **WHEN** an original message starts with the actual bot mention followed by `ayuda`
- **THEN** the bot replies in that group with examples and setup requirements
- **AND** the reply can be produced independently of a household read grant, without consulting household data sources, invoking inference or staging a change

#### Scenario: Sender provenance cannot be borrowed

- **WHEN** an anonymous, forwarded, unbound or other-bot message contains the mention
- **THEN** no household capability or model invocation occurs

### Requirement: Restrict context and answers to group-shareable information

Answers SHALL use existing authorized Agenda, Tasks, Lists and Areas reads, intersecting sender access, explicit integration scope and disclosure permission for every current recipient. Private Lists, private Chat history and owner-only external calendar entries SHALL be excluded before provider context is built. No historical Telegram conversation SHALL be supplied. Insufficient authorized information or an unavailable provider SHALL produce honest, non-sensitive feedback rather than invented household facts.

<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:ce06f74ab85e07fd4d579e98cdba1e79c91bd5f58ddea665b2217622547cae3b" -->
<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:cd117a6242ad1a1c679070396eb8caa114765cb54786ffeae0681212f8f0d64c" -->
<!-- pdac:cite id="BR-LISTS-PRIVATE-LIST" digest="sha256:27f8133a3b62fe78be068c439804784048af6cb561af6fc59443a1170b51b904" -->
<!-- pdac:cite id="BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY" digest="sha256:c1f6a0090e071a7cbca68eb2f1b200e68156542ace4fe9a8ca0223f3aa71df32" -->

#### Scenario: A direct shared read works without inference

- **GIVEN** current whole-audience authority, an explicit scoped grant and its configured read timezone
- **WHEN** a clear supported Spanish Agenda, Tasks, shared-Lists or Areas question can use a direct typed read
- **THEN** the answer is grounded in the same bounded group-safe projection and identifies DomusMind as the direct producer
- **AND** no model, conversation history or write capability is invoked
- **AND** missing information, coverage limits and truncation remain visible

#### Scenario: Requester access does not imply group disclosure

- **GIVEN** the requester can read a personal List or owner-only calendar entry
- **WHEN** a group question is answered
- **THEN** neither its content nor revealing private metadata enters the model context or reply

#### Scenario: A restricted grant stays restricted

- **GIVEN** an integration can read only selected children's agenda
- **WHEN** it is asked about household Tasks or Lists
- **THEN** it refuses the broader operation until separately accepted scope and explicitly issued authority permit it

### Requirement: Preserve authenticated Inbox decisions

Telegram requests to change household records SHALL direct the person to authenticated Inbox capture and normal proposal review. Telegram message bodies SHALL NOT be copied automatically, proposals SHALL NOT be staged automatically, and neither a group acknowledgement nor a job grant SHALL approve or execute household changes. Existing web Chat proposal behavior remains unchanged.

<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:ce06f74ab85e07fd4d579e98cdba1e79c91bd5f58ddea665b2217622547cae3b" -->
<!-- pdac:cite id="SB-TELEGRAM-ACTION-TO-INBOX" digest="sha256:d6b45f3fa951893a04d64d90d76edfe7df6a19cee978ad7f25665893cd24f23e" -->
<!-- pdac:cite id="BR-INBOX-REVIEW-AND-EXECUTION" digest="sha256:4cefc25292234d58d9972915de22d8811ee3bb7b3989512d161482347dc0b267" -->

#### Scenario: A request to create a Plan creates no record

- **WHEN** an eligible person mentions the bot and asks to add a Plan
- **THEN** the answer directs them to authenticated Inbox capture
- **AND** no Plan, proposal or copied Telegram body is created automatically

### Requirement: Enable each scoped publication explicitly

An authenticated manager SHALL inspect and explicitly enable a job after reviewing its producer, information scope, paired audience, schedule, IANA timezone, quiet hours and external disclosures. The single household consent covers shared Agenda entries, shared lists including shopping, and the names and categories of current Household Assets. Automatic Agenda publication requires its own explicit activation. Pausing it SHALL preserve permitted direct reads. Daily Agenda at 09:00 Europe/Madrid SHALL be an optional explicit selection. Quiet hours default to 22:00 inclusive through 08:00 exclusive in the job timezone. Pause and revoke SHALL block pending work and retries. Material configuration changes SHALL invalidate old work and require enablement again.

<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:83a142e9ff14fe5a7cae1a0370b40d2a5b39b92a8905923c056417bfde274e3f" -->
<!-- pdac:cite id="UC-TELEGRAM-CONFIGURE-JOB" digest="sha256:d8fd6554b3a144ed9f073ce98a1d8b92309daaaaab789e29e6e7695bee610617" -->
<!-- pdac:cite id="BR-TELEGRAM-JOB-POLICY" digest="sha256:35acd47ae7e4a3596641b7cf921f64d08b8dad928296ac3c54ce451bfe5f26f1" -->

#### Scenario: One household consent enables normal group reads

- **GIVEN** a verified group and a linked household member
- **WHEN** a manager explicitly enables household reads without automatic publication
- **THEN** a real mention can read the shared Agenda, current shared shopping and the asset overview
- **AND** enabling or pausing Agenda publication preserves those direct reads

#### Scenario: Replace an existing Agenda publication from shared settings

- **GIVEN** a verified group with one enabled legacy Agenda publication
- **WHEN** a manager enables household reads alone
- **THEN** the existing publication remains enabled at its recorded time
- **WHEN** the manager explicitly confirms its replacement
- **THEN** the old delivery history is preserved and its handled civil occurrence stays consumed
- **AND** an in-flight delivery blocks the replacement and leaves the existing job as configured

#### Scenario: No timezone is inferred

- **WHEN** a job has no explicitly selected IANA timezone
- **THEN** server-local time or a suggested deployment timezone cannot enable it

#### Scenario: Daily Agenda is read-only

- **GIVEN** the manager explicitly enabled daily Agenda at 09:00 Europe/Madrid for a verified audience
- **WHEN** an eligible local occurrence becomes due
- **THEN** its scoped producer reads the household day and publishes once without creating or changing household records

### Requirement: Identify durable local occurrences without catch-up floods

Jobs SHALL use durable household/job/local-occurrence identity and permit at most one active execution per household and job. Quiet-hours occurrences, nonexistent local times and occurrences more than 30 minutes overdue SHALL be skipped. A DST fold SHALL use the first instant and one occurrence identity. Reconfiguration, restart or re-enablement SHALL NOT replay previously handled or stale occurrences. Authority SHALL be checked before production and immediately before every send or retry.

<!-- pdac:cite id="BR-TELEGRAM-JOB-POLICY" digest="sha256:35acd47ae7e4a3596641b7cf921f64d08b8dad928296ac3c54ce451bfe5f26f1" -->
<!-- pdac:cite id="UC-TELEGRAM-PUBLISH" digest="sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926" -->
<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:83a142e9ff14fe5a7cae1a0370b40d2a5b39b92a8905923c056417bfde274e3f" -->

#### Scenario: Restart does not flood the group

- **WHEN** the process restarts with a backlog more than 30 minutes overdue
- **THEN** those occurrences are skipped rather than replayed

#### Scenario: DST does not duplicate or silently shift work

- **WHEN** a configured local time is repeated or does not exist
- **THEN** a repeated slot uses the first instant once and a nonexistent slot is skipped

### Requirement: Retry transport without repeating production

Redelivery or restart SHALL NOT repeat inference or domain actions for the same durable identity. A definitely rejected retryable send MAY retry the same produced result at most three times after the initial attempt within its 30-minute eligibility window and outside quiet hours. Ambiguous post-send failure SHALL become uncertain without automatic resend. Interrupted work with unknown execution progress SHALL NOT be blindly replayed.

<!-- pdac:cite id="BR-TELEGRAM-DELIVERY" digest="sha256:0daf37ca1fa32a9ea7badb69a37cff8eecd545f8b44ca2905cab338f583330ee" -->
<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:83a142e9ff14fe5a7cae1a0370b40d2a5b39b92a8905923c056417bfde274e3f" -->
<!-- pdac:cite id="TERM-TELEGRAM-DELIVERY-OUTCOME" digest="sha256:57a7ebd83f1d9fdea0c545d6a65413e4b22f5f312163c4570329a55ac0f2267a" -->

#### Scenario: Definite rate limiting reuses the result

- **WHEN** Telegram definitely rejects a send as retryable
- **THEN** bounded retries reuse the same result and attribution, without invoking the producer again

#### Scenario: Uncertain acceptance is visible

- **WHEN** acknowledgement is lost after a send may have been accepted
- **THEN** the outcome is uncertain, content is erased and no automatic resend occurs

### Requirement: Minimize retention and disclose external boundaries

DomusMind SHALL keep no Telegram conversation history. Invocation and generated content SHALL be erased at completion and no later than 24 hours after receipt; exhausted and uncertain work SHALL retain no bodies. Minimal redacted delivery metadata SHALL be deleted after 30 days. Pairing/grant/schedule security audit metadata SHALL contain only actor/action/time/binding identifiers and expire 90 days after associated revocation. Deletion SHALL NOT enable stale work to execute again. Operational logs and retained diagnostics SHALL contain no bodies, provider context or credentials.

Before use and job enablement, the product SHALL disclose group visibility, Telegram and provider data/retention boundaries and Telegram deletion instructions. It SHALL NOT promise remote deletion or recall of already disclosed information.

<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:8de73508423e3872f1d1d09e585e5057b1e90ce9acf1a53fd953d4c7837150a4" -->
<!-- pdac:cite id="SB-TELEGRAM-ORDINARY-MESSAGE" digest="sha256:a00569eed0afb31a8a83905621c091e2a30dadc78572d838be9c685ffe26fec1" -->

#### Scenario: Retention expires content and metadata separately

- **WHEN** completion, the absolute 24-hour limit, 30 days or 90 days after revocation is reached
- **THEN** the corresponding prohibited content or expired metadata is absent without resetting replay protection for stale work

### Requirement: Attribute results and report honest outcomes

Interactive answers SHALL identify requester and effective producer; publications SHALL identify job and producer without inventing a human invocation. Inference SHALL identify the effective provider target and fallback. Managers SHALL inspect pending, confirmed, skipped, failed and uncertain states with redacted reasons. Confirmed SHALL mean accepted by Telegram, not read by every person; no exactly-once transport guarantee SHALL be claimed.

<!-- pdac:cite id="TERM-TELEGRAM-ATTRIBUTION" digest="sha256:5ca0df98e99444ab98782d464d2326dd1af1e627240f8b7a72a1cc8f4351ee5e" -->
<!-- pdac:cite id="TERM-TELEGRAM-DELIVERY-OUTCOME" digest="sha256:57a7ebd83f1d9fdea0c545d6a65413e4b22f5f312163c4570329a55ac0f2267a" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:ce06f74ab85e07fd4d579e98cdba1e79c91bd5f58ddea665b2217622547cae3b" -->
<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:83a142e9ff14fe5a7cae1a0370b40d2a5b39b92a8905923c056417bfde274e3f" -->

#### Scenario: Production is distinct from delivery

- **GIVEN** a producer generated a result but Telegram has not acknowledged acceptance
- **WHEN** a manager inspects status
- **THEN** production is not displayed as confirmed transport or human receipt
