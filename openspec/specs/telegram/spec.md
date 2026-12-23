# Telegram Family Group Specification

<!-- pdac-scope: cited -->

## Purpose

One closed, private family group can ask the paired bot household questions and receive explicitly enabled read-only publications. This is the behavior defined by CHG-TELEGRAM-FAMILY-GROUP; this specification does not attest implementation or deployment. Web Chats remains a separate persistent conversation surface.

<!-- pdac:cite id="BC-CHATS" digest="sha256:ced7850c9ed41092e605a7efdd01e1bcc7b099f499abc19aac48ba4e8833926b" -->
<!-- pdac:cite id="CON-PRODUCT-CURRENT-SCOPE" digest="sha256:ba305b5a01c70682b99bc20a2abbbf5d09d690412ba697cff33c7a17147e4f2f" -->
<!-- pdac-drift ids="BC-CHATS, CON-PRODUCT-CURRENT-SCOPE, FR-TELEGRAM-CONVERSATIONS, FR-TELEGRAM-HOUSEHOLD-ACTIONS, FR-TELEGRAM-REMINDERS, FR-TELEGRAM-NOTICES" summary="Purpose covers questions and publications in one family group; the model adds household changes, reminders and notices there, and other private Telegram conversations with the bot" -->

## Requirements

### Requirement: Pair a complete authorized household audience

An authenticated household manager SHALL pair at most one private group per household. Every human recipient SHALL individually prove a numeric Telegram identity through authenticated access to that same household. Numeric bot, group and person bindings, explicit integration scope, manager-confirmed complete roster and current membership evidence SHALL establish eligibility. Pairing SHALL NOT create a household Person or silently expand an existing grant. Uncertain audience or destination SHALL pause household-data replies and publications until reconciliation.

<!-- pdac:cite id="FR-TELEGRAM-PAIRING" digest="sha256:05f59ee070641d886da38399e14adb41e5b108ab5788f9725e63207b8e552a56" -->
<!-- pdac:cite id="UC-TELEGRAM-PAIR-GROUP" digest="sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced" -->
<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56" -->
<!-- pdac-drift ids="BR-TELEGRAM-CLOSED-AUDIENCE, FR-TELEGRAM-RESUME-AFTER-OUTAGE" summary="Spec resumes only after manager reconciliation; the model also resumes by itself after a restart or outage when fresh checks prove the same people and destination" -->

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

<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:d5ebbfb3e10e57921f8d09f39c4f4b0b21d96f474a687bd83b01aa9ede1544db" -->
<!-- pdac:cite id="UC-TELEGRAM-ASK" digest="sha256:02ad0b8308ee6417bebdfc7414587e6cc84f58dff754e0b831525abb0216105a" -->
<!-- pdac:cite id="TERM-TELEGRAM-EXPLICIT-MENTION" digest="sha256:3dee848153d05168cafc33ad471688635e63a130ede989a6737d51893a4df688" -->
<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:d7255dbf9bc7be54e4a30cebb935eb7c0b8176afefb905d00d9dc55c7e20e944" -->
<!-- pdac-drift ids="FR-TELEGRAM-REPLY, BR-RECENT-MESSAGES, QR-TELEGRAM-PRIVACY, TERM-TELEGRAM-EXPLICIT-MENTION" summary="Spec discards ordinary text and always needs a mention; the model keeps the last 100 messages for an agent to open when a request needs them, accepts replies to its own questions and offers, and needs no mention when one person is in the conversation" -->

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

Answers SHALL use existing authorized Agenda, Tasks, Lists and Areas reads, intersecting sender access, explicit integration scope and disclosure permission for every current recipient. Private Lists, private Chat history and personal calendar entries SHALL be excluded before provider context is built. Direct Agenda answers treat personal calendars as the next requirement says. No historical Telegram conversation SHALL be supplied. Insufficient authorized information or an unavailable provider SHALL produce honest, non-sensitive feedback rather than invented household facts.

<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:d5ebbfb3e10e57921f8d09f39c4f4b0b21d96f474a687bd83b01aa9ede1544db" -->
<!-- pdac:cite id="BR-TELEGRAM-CLOSED-AUDIENCE" digest="sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56" -->
<!-- pdac:cite id="BR-LISTS-PRIVATE-LIST" digest="sha256:3abb807bc880d14d6be3facf80712c5e4502a54cab913298a4b7d4a18020505b" -->
<!-- pdac:cite id="BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY" digest="sha256:f45237508127685379abacc2303644e2f780e194195de9d2e83b3d7b4b509c67" -->
<!-- pdac-drift ids="FR-TELEGRAM-REPLY, BR-RECENT-MESSAGES, BR-CHAT-MEMBER-ACCESS" summary="Spec never supplies earlier Telegram conversation; the model lets an agent use the history and recent messages of that same conversation" -->

#### Scenario: A direct shared read works without inference

- **GIVEN** current whole-audience authority, an explicit scoped grant and its configured read timezone
- **WHEN** a clear supported Spanish Agenda, Tasks, shared-Lists or Areas question can use a direct typed read
- **THEN** the answer is grounded in the same bounded group-safe projection and identifies DomusMind as the direct producer
- **AND** no model, conversation history or write capability is invoked
- **AND** missing information, coverage limits and truncation remain visible

#### Scenario: Requester access does not imply group disclosure

- **GIVEN** the requester can read a personal List
- **WHEN** a group question is answered
- **THEN** neither its content nor revealing private metadata enters the model context or reply

#### Scenario: A restricted grant stays restricted

- **GIVEN** an integration can read only selected children's agenda
- **WHEN** it is asked about household Tasks or Lists
- **THEN** it refuses the broader operation until separately accepted scope and explicitly issued authority permit it

### Requirement: Answer the complete day without agents

Under the household read consent, a question about the Agenda SHALL be answered from the household's records without waiting for an agent or model. The answer SHALL contain every scheduled Plan with who takes part, pending dated Task, Routine, dated item of a shared List, meal and Agenda note of the days asked about. A question without a day SHALL be about today, on the day when the member asked. Weekdays, relative days, dates with or without a year, weekends, weeks, months and intervals of up to 31 days SHALL be understood; "por la mañana" SHALL NOT mean tomorrow. A day or name that is not understood SHALL be asked about.

A question about members SHALL return their entries and the household Plans without participants. Personal calendars SHALL show titles only when their owner asks about their own day, and only busy time in every other answer. Titles that are not shown SHALL NOT be read from the database. A calendar that is not up to date or does not cover the days SHALL be named. Nobody SHALL be called free when that is not known or when the household has a Plan without participants. An answer that does not fit SHALL say that it is partial. The scheduled summary SHALL NOT read personal calendars.

<!-- pdac:cite id="BR-AGENDA-ANSWER" digest="sha256:7e9128888cbcd196f7d50716110d78ab7e083d38a2afa12d97f73ea88ecb8afb" -->
<!-- pdac:cite id="BR-DIRECT-READS-WITHOUT-AGENTS" digest="sha256:a124370a89f73ff092d68fceb5482c7b289b968b47470dbaf138b7062122e726" -->
<!-- pdac:cite id="BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY" digest="sha256:f45237508127685379abacc2303644e2f780e194195de9d2e83b3d7b4b509c67" -->
<!-- pdac:cite id="SB-AGENDA-EXTERNAL-SHOWN-AS-BUSY" digest="sha256:2016b15731906186b35b88fee0ae9bf4fa4a1fb82c9aec03f7265ba79d6dbb79" -->
<!-- pdac-drift ids="BR-AGENDA-ANSWER, SB-AGENDA-ANSWER-LOOKS-AHEAD" summary="Spec gives one plain list; in the model an agent also tells the day in its own words and looks ahead (#466)" -->

#### Scenario: The agents are stopped

- **GIVEN** the agents are configured and do not answer
- **WHEN** a member asks what is on today
- **THEN** the complete day arrives as a list in time order

#### Scenario: Only the owner sees titles, and only about their own day

- **GIVEN** a member has two connected calendars with one meeting each today
- **WHEN** that member asks what they have today
- **THEN** both meetings appear with their titles
- **WHEN** anyone, the owner included, asks what is on for the household, or somebody else asks about that member
- **THEN** both appear only as busy time

#### Scenario: A calendar stopped updating

- **GIVEN** the sign-in of a member's calendar has expired
- **WHEN** a member asks who is free today
- **THEN** the answer names that calendar and does not call its owner free

### Requirement: Preserve authenticated Inbox decisions

Telegram requests to change household records SHALL direct the person to authenticated Inbox capture and normal proposal review. Telegram message bodies SHALL NOT be copied automatically, proposals SHALL NOT be staged automatically, and neither a group acknowledgement nor a job grant SHALL approve or execute household changes. Existing web Chat proposal behavior remains unchanged.

<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:d5ebbfb3e10e57921f8d09f39c4f4b0b21d96f474a687bd83b01aa9ede1544db" -->
<!-- pdac:cite id="SB-TELEGRAM-ACTION-TO-INBOX" digest="sha256:0e597f4ff74f248446f30da58e00fedb23b5ee573c6b1ccf6e367b2464a148b8" -->
<!-- pdac:cite id="BR-INBOX-REVIEW-AND-EXECUTION" digest="sha256:b0f9a8b3e92e4a4e3f60a358ddd8263bae3221eb878f29abbd027349d249c6ca" -->
<!-- pdac-drift ids="FR-TELEGRAM-HOUSEHOLD-ACTIONS, BR-FAMILY-ACTION-CONFIRMATION, FR-TELEGRAM-REPLY, SB-TELEGRAM-ACTION-TO-INBOX" summary="Spec sends every change to Inbox, although the running bot already confirms shopping changes and a member's own Plans in the group; in the model the member finishes it in the same conversation, at once with Undo or with one confirmation (#459, #460, #461)" -->

#### Scenario: A request to create a Plan creates no record

- **WHEN** an eligible person mentions the bot and asks to add a Plan
- **THEN** the answer directs them to authenticated Inbox capture
- **AND** no Plan, proposal or copied Telegram body is created automatically

### Requirement: Enable each scoped publication explicitly

An authenticated manager SHALL inspect and explicitly enable a job after reviewing its producer, information scope, paired audience, schedule, IANA timezone, quiet hours and external disclosures. The single household consent covers shared Agenda entries, shared lists including shopping, and the names and categories of current Household Assets. Automatic Agenda publication requires its own explicit activation. Pausing it SHALL preserve permitted direct reads. Daily Agenda at 09:00 Europe/Madrid SHALL be an optional explicit selection. Quiet hours default to 22:00 inclusive through 08:00 exclusive in the job timezone. Pause and revoke SHALL block pending work and retries. Material configuration changes SHALL invalidate old work and require enablement again.

<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:d89273880eade987c12a5f2c08bde042de09c5c1b6a08ab9bf89f199a79af353" -->
<!-- pdac:cite id="UC-TELEGRAM-CONFIGURE-JOB" digest="sha256:ae7a7a6a0a869c234d6271513061d652bb01584304e5f3867727f864a6a36ef5" -->
<!-- pdac:cite id="BR-TELEGRAM-JOB-POLICY" digest="sha256:e93ca4a2fdc45adbbad57771c377e908c340bf39d13437b645f0d13c31f8a4be" -->
<!-- pdac-drift ids="BR-QUIET-HOURS, BR-TELEGRAM-JOB-POLICY, FR-TELEGRAM-PUBLICATION" summary="Spec gives each job its own quiet hours; the model has one quiet-hours setting for the household (#462)" -->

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

<!-- pdac:cite id="BR-TELEGRAM-JOB-POLICY" digest="sha256:e93ca4a2fdc45adbbad57771c377e908c340bf39d13437b645f0d13c31f8a4be" -->
<!-- pdac:cite id="UC-TELEGRAM-PUBLISH" digest="sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926" -->
<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:d89273880eade987c12a5f2c08bde042de09c5c1b6a08ab9bf89f199a79af353" -->

#### Scenario: Restart does not flood the group

- **WHEN** the process restarts with a backlog more than 30 minutes overdue
- **THEN** those occurrences are skipped rather than replayed

#### Scenario: DST does not duplicate or silently shift work

- **WHEN** a configured local time is repeated or does not exist
- **THEN** a repeated slot uses the first instant once and a nonexistent slot is skipped

### Requirement: Retry transport without repeating production

Redelivery or restart SHALL NOT repeat inference or domain actions for the same durable identity. A definitely rejected retryable send MAY retry the same produced result at most three times after the initial attempt within its 30-minute eligibility window and outside quiet hours. Ambiguous post-send failure SHALL become uncertain without automatic resend. Interrupted work with unknown execution progress SHALL NOT be blindly replayed.

<!-- pdac:cite id="BR-TELEGRAM-DELIVERY" digest="sha256:cb8badd2dc86a2bd46c3ae3b7a51bf861f7cac7264fce8824f9edf5fa1934c9d" -->
<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:d89273880eade987c12a5f2c08bde042de09c5c1b6a08ab9bf89f199a79af353" -->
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

<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:d7255dbf9bc7be54e4a30cebb935eb7c0b8176afefb905d00d9dc55c7e20e944" -->
<!-- pdac:cite id="SB-TELEGRAM-ORDINARY-MESSAGE" digest="sha256:9d1541cecda8115f30022ac911281e6b00b12c4cee8422fed4248dca937ad20c" -->
<!-- pdac-drift ids="QR-TELEGRAM-PRIVACY, BR-CHAT-MEMBER-ACCESS, BR-RECENT-MESSAGES, SB-TELEGRAM-ORDINARY-MESSAGE" summary="Spec keeps no Telegram history; the model keeps requests and answers until an adult in the conversation deletes them, or a manager when only children are in it, and the last 100 messages of each conversation" -->

#### Scenario: Retention expires content and metadata separately

- **WHEN** completion, the absolute 24-hour limit, 30 days or 90 days after revocation is reached
- **THEN** the corresponding prohibited content or expired metadata is absent without resetting replay protection for stale work

### Requirement: Attribute results and report honest outcomes

Direct and model answers SHALL start with `DomusMind:`, and Shepherd's with `Shepherd:`. Interactive answers SHALL identify requester and effective producer; publications SHALL identify job and producer without inventing a human invocation. Inference SHALL identify the effective provider target and fallback. Managers SHALL inspect pending, confirmed, skipped, failed and uncertain states with redacted reasons. Confirmed SHALL mean accepted by Telegram, not read by every person; no exactly-once transport guarantee SHALL be claimed.

<!-- pdac:cite id="TERM-TELEGRAM-ATTRIBUTION" digest="sha256:68311e562d5ea751724bc467917837778d94cee298372a2320c9d635b742e21a" -->
<!-- pdac:cite id="TERM-TELEGRAM-DELIVERY-OUTCOME" digest="sha256:57a7ebd83f1d9fdea0c545d6a65413e4b22f5f312163c4570329a55ac0f2267a" -->
<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:d5ebbfb3e10e57921f8d09f39c4f4b0b21d96f474a687bd83b01aa9ede1544db" -->
<!-- pdac:cite id="FR-TELEGRAM-PUBLICATION" digest="sha256:d89273880eade987c12a5f2c08bde042de09c5c1b6a08ab9bf89f199a79af353" -->
<!-- pdac-drift ids="TERM-TELEGRAM-ATTRIBUTION, FR-TELEGRAM-REPLY" summary="Document answers written by an agent start with Herd; the model starts every answer with the name of the agent that produced it" -->

#### Scenario: Production is distinct from delivery

- **GIVEN** a producer generated a result but Telegram has not acknowledged acceptance
- **WHEN** a manager inspects status
- **THEN** production is not displayed as confirmed transport or human receipt
