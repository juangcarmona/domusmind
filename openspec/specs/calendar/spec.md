# Calendar Specification

<!-- pdac-scope: cited -->

## Purpose

Calendar is the temporal structure of household life. It owns **Plans**: time-bound commitments that affect one or more household members.

Calendar answers:

- what is happening in this household
- when it happens
- who is involved

Calendar is the source of truth for time-based planning. It owns event schedules, participants, and reminder definitions. Notification delivery belongs to infrastructure, not to Calendar.

Calendar also manages **external calendar connections** — member-scoped delegated integrations that import read-only entries from third-party providers (Phase 1: Microsoft Outlook) into the household's temporal read surfaces.

Calendar also serves private, revocable ICS subscriptions for outbound read-only sharing of DomusMind Plans. This is separate from importing external calendars. It owns standalone dated family timeline notes, which do not change a Plan or another household record.

Calendar does not own the Agenda or household timeline read models. It is one source for those projections, alongside Tasks, Lists, Meal Planning, and eligible imported entries in Household and Member scopes.

The household-facing term is **Plan**; `Event` is a domain-code synonym for the same concept.

Imported external calendar data is read-only integration state. It must never be treated as native household planning state.

<!-- pdac:cite id="BC-CALENDAR" digest="sha256:a365941e30ed9ca7e5a897db9bfbf057484fb0f87caa0c7a2dc4fdb1275c771f" -->

<!-- pdac:cite id="TERM-PLAN" digest="sha256:a1ff0f3de21aac20325b367ed1898b3eb3688f97d6c3e0b60b798c724025b07b" -->

<!-- pdac:cite id="TERM-CALENDAR-SUBSCRIPTION" digest="sha256:cedc0b1c2b89b20e16f3332e222c5db3aedd6c2ad530cb30a74e665f0ef72c83" -->

<!-- pdac:cite id="TERM-AGENDA" digest="sha256:33774c64622b00c9f63f756eb629bc119e67acc557bbc446555a6111cf790976" -->

<!-- pdac:cite id="BR-CALENDAR-EXTERNAL-ENTRIES-NEVER-BECOME-PLANS" digest="sha256:f538589cc3d3dd54bfc8539b59e38f13f87b49547cf25e651e8ce2906810583e" -->

<!-- pdac:cite id="BR-CALENDAR-EXTERNAL-ENTRIES-READ-ONLY" digest="sha256:d130b6af857c8505fbba73b93c59e9059fe9c40f96f0f4ec3c5cab572f654f20" -->

## Requirements

### Requirement: Standalone dated family timeline notes

An authorized household member can create a family timeline note with a date and note text. A note is a standalone Calendar record and appears in the household timeline on its date without changing a Plan or another area record.

<!-- pdac:cite id="BC-CALENDAR" digest="sha256:a365941e30ed9ca7e5a897db9bfbf057484fb0f87caa0c7a2dc4fdb1275c771f" -->

#### Scenario: Member records a dated family note

- GIVEN the member can access the family
- WHEN the member records a note with a date and text
- THEN Calendar stores a standalone dated family note
- AND the note appears in the household timeline on that date

---

### Requirement: Plan Scheduling

A household SHALL be able to schedule a Plan with a title and a start date as the minimum required inputs. The start may include a time of day, or may be date-only for an all-day or multi-day Plan.

Optional inputs include an end after the start, household member participants (of any role), reminders, an optional description and colour, and an Area reference for context. A new Plan starts scheduled and belongs to exactly one household.

<!-- pdac:cite id="FR-CALENDAR-SCHEDULE-PLAN" digest="sha256:f2557cbb2ec76cc2fadd3c2137e6d1b15012191700d1ac948bbbe229cc9eff0d" -->

<!-- pdac:cite id="UC-CALENDAR-SCHEDULE-PLAN" digest="sha256:49424b92fd90f39819f0a4cb4637214cb34741972c3990484a2ee8bede16ba17" -->

<!-- pdac:cite id="BR-CALENDAR-PLAN-REQUIRES-TITLE-AND-START" digest="sha256:285002bc7e1031cb3d8357f5d6c9a63ebf2a3d7aae3518884b46eecd846ab03f" -->

<!-- pdac:cite id="BR-CALENDAR-PLAN-END-AFTER-START" digest="sha256:6d0419337b4972f996926be897f47ef476618d4c0625aeb2b329502d5b6371ad" -->

<!-- pdac:cite id="BR-CALENDAR-PARTICIPANT-IN-HOUSEHOLD" digest="sha256:f623ece46da14fa7a170c70b043953ba411e57fa85f5c4a040b1fff91cdcd645" -->

<!-- pdac:cite id="BR-CALENDAR-PLAN-BELONGS-TO-ONE-HOUSEHOLD" digest="sha256:49a257891acf96132d3b06683a506f5d8bc0967daddbbbcb8e992dd9049d000f" -->

<!-- pdac:cite id="TERM-PLAN" digest="sha256:a1ff0f3de21aac20325b367ed1898b3eb3688f97d6c3e0b60b798c724025b07b" -->

<!-- pdac:cite id="TERM-PLAN-PARTICIPANT" digest="sha256:d26d0159e743bf71f303e354e9c99b328c0601388d7378c6e2fb1ea03d6126b4" -->

<!-- pdac:cite id="SB-CALENDAR-SCHEDULE-PLAN-MINIMUM" digest="sha256:6eca8e70d013bcaacfa9b6c4c7193fb1ce6c9edc78655c0fe5a856f7306c0a45" -->

<!-- pdac:cite id="SB-CALENDAR-SCHEDULE-PLAN-END-BEFORE-START" digest="sha256:aa28c4c106a13ac18df98b31ffbad0634055660ff1d8a7820b22db1a2fef8b20" -->

<!-- pdac:cite id="SB-CALENDAR-SCHEDULE-PLAN-UNKNOWN-PARTICIPANT" digest="sha256:d0285426afc652cf64e1784ea223f40cf3a2e9144e4e0c1b05bbfba892d8fe0f" -->

<!-- pdac:cite id="SB-CALENDAR-SCHEDULE-ALL-DAY-PLAN" digest="sha256:1cee6b7ebccd3f4ed7cc6470f0b8a33913bb19d62f0d0e2db427be66331d46b2" -->
<!-- pdac-drift ids="BR-CALENDAR-WHO-PLANS-FOR-WHOM, FR-CALENDAR-SCHEDULE-PLAN" summary="Spec lets any member create a Plan with any participants; the model lets a child create one only for themselves (#459)" -->

#### Scenario: Household creates a Plan with minimum inputs

- GIVEN a household exists
- WHEN a member schedules a Plan with a title and start date
- THEN a Plan is created in scheduled status
- AND the Plan belongs to that household

#### Scenario: Household creates an all-day Plan

- GIVEN a household exists
- WHEN a member schedules a Plan with a title and a date without a time of day
- THEN a scheduled all-day Plan exists for that date

#### Scenario: Household creates a multi-day Plan

- GIVEN a household exists
- WHEN a member schedules a Plan spanning multiple dates without a time of day
- THEN a scheduled multi-day Plan exists across those dates

#### Scenario: Plan with end before start is rejected

- GIVEN a member provides a start time and an end time
- WHEN the end time is earlier than the start time
- THEN the Plan is not created
- AND a validation error is returned

#### Scenario: Plan with an invalid participant reference is rejected

- GIVEN a participant identifier does not belong to the family
- WHEN a member attempts to schedule an event including that participant
- THEN the Plan is not created
- AND a validation error is returned

---

### Requirement: Event Rescheduling

A household SHALL be able to update the schedule of a scheduled Plan.

Rescheduling updates the start and optionally the end. A Plan's identity, participants, and reminders remain unchanged. A cancelled Plan cannot be changed.

<!-- pdac:cite id="FR-CALENDAR-RESCHEDULE-PLAN" digest="sha256:db27dffdf3ee5cabd9ee52732f4ee2dc35d0c3d0c9a72a1e60b45f5d8d0b0273" -->

<!-- pdac:cite id="UC-CALENDAR-RESCHEDULE-PLAN" digest="sha256:777bf61d1c1cbaddb516b1ecd3d74db18e6f6b028017803cc4c25753624b1918" -->

<!-- pdac:cite id="BR-CALENDAR-PLAN-END-AFTER-START" digest="sha256:6d0419337b4972f996926be897f47ef476618d4c0625aeb2b329502d5b6371ad" -->

<!-- pdac:cite id="BR-CALENDAR-CANCELLED-PLAN-IS-CLOSED" digest="sha256:599c500bb2d7c2fe55ab003998aad87f2aa58f667553ba880045ed02a70120a9" -->

<!-- pdac:cite id="SB-CALENDAR-RESCHEDULE-PLAN" digest="sha256:dcf03361cf3257f87fe790a12a4fe120da8dcf9f1a0f4e3ae9db2f9ad124cedf" -->

<!-- pdac:cite id="SB-CALENDAR-RESCHEDULE-CANCELLED-PLAN" digest="sha256:c4da368bf019f8373db923f9f98330546b5dc28614732e33172f4b06113e7b77" -->

<!-- pdac:cite id="SB-CALENDAR-RESCHEDULE-INVALID-TIMES" digest="sha256:ae47b032ef0620b656f3e32d49454eddc80e607650c017c97aee51fe1e5106c9" -->
<!-- pdac-drift ids="BR-CALENDAR-WHO-PLANS-FOR-WHOM, FR-CALENDAR-RESCHEDULE-PLAN" summary="Spec lets any member reschedule any Plan; the model limits a child to Plans they created only for themselves (#460)" -->

#### Scenario: Event is rescheduled

- GIVEN an event exists in scheduled status
- WHEN the household provides a new start time
- THEN the event schedule is updated
- AND participants and other event properties remain unchanged

#### Scenario: Cancelled event cannot be rescheduled

- GIVEN an event in cancelled status
- WHEN the household attempts to reschedule it
- THEN the operation is rejected

#### Scenario: Rescheduling with invalid times is rejected

- GIVEN a new end time that is earlier than the new start time
- WHEN the household attempts to reschedule the event
- THEN the operation is rejected

---

### Requirement: Event Cancellation

A household SHALL be able to cancel a scheduled Plan.

Cancellation preserves the Plan in history but removes it from active planning. Once cancelled, a Plan cannot be changed: it cannot be rescheduled or cancelled again; participants cannot be added or removed; reminders cannot be added or removed; and title, description, or colour cannot be edited.

<!-- pdac:cite id="FR-CALENDAR-CANCEL-PLAN" digest="sha256:cd9a03cb4d3a8afbcd563933d38bc12872e068f64c285075d6ec74815390c556" -->

<!-- pdac:cite id="UC-CALENDAR-CANCEL-PLAN" digest="sha256:8a289622c9baf49e172796a21809e638e83d1772fb8bdd0090d2005dc33aca4c" -->

<!-- pdac:cite id="BR-CALENDAR-CANCELLED-PLAN-IS-CLOSED" digest="sha256:599c500bb2d7c2fe55ab003998aad87f2aa58f667553ba880045ed02a70120a9" -->

<!-- pdac:cite id="SB-CALENDAR-CANCEL-PLAN" digest="sha256:0f3fcb8c9fb6afd6778ae7e62177eb35fe720a75e558228cfc880f6fd76a2bf3" -->

<!-- pdac:cite id="SB-CALENDAR-CANCEL-CANCELLED-PLAN" digest="sha256:cfff3ff5d8a8c573a7aac5c289fb4862225f35f4c6fafa2c848502b3102d843d" -->

<!-- pdac:cite id="SB-CALENDAR-CHANGE-REMINDER-CANCELLED-PLAN" digest="sha256:3b9d7c2f3a373f14dd6da506e39a66eaec8d42465de25c38d8cfd13b0c7ea15d" -->
<!-- pdac-drift ids="BR-CALENDAR-WHO-PLANS-FOR-WHOM, FR-CALENDAR-CANCEL-PLAN" summary="Spec lets any member cancel any Plan; the model limits a child to Plans they created only for themselves (#460)" -->

#### Scenario: Event is cancelled

- GIVEN an event exists in scheduled status
- WHEN the household cancels the event
- THEN the event status becomes cancelled
- AND it is no longer considered active

#### Scenario: Already cancelled event cannot be cancelled again

- GIVEN an event in cancelled status
- WHEN the household attempts to cancel it again
- THEN the operation is rejected

#### Scenario: A cancelled Plan cannot be changed

- GIVEN a Plan is cancelled
- WHEN a household member tries to change its schedule, participants, reminders, title, description, or colour
- THEN the operation is rejected
- AND the Plan remains unchanged

---

### Requirement: Plan Details Editing

A household member SHOULD be able to change a scheduled Plan's title, description, and colour without changing its identity or schedule. A cancelled Plan cannot be edited.

<!-- pdac:cite id="FR-CALENDAR-EDIT-PLAN-DETAILS" digest="sha256:3b9fe3aa0bb923aa8851e4b4cb9e65376851f80795ed115398df321ffe6c6a27" -->

<!-- pdac:cite id="UC-CALENDAR-EDIT-PLAN-DETAILS" digest="sha256:720ea4a65f794b9cc1b7700c96547f7ad8c88dbfa9dd90c61caa668b1fd619c4" -->

<!-- pdac:cite id="BR-CALENDAR-CANCELLED-PLAN-IS-CLOSED" digest="sha256:599c500bb2d7c2fe55ab003998aad87f2aa58f667553ba880045ed02a70120a9" -->
<!-- pdac-drift ids="BR-CALENDAR-WHO-PLANS-FOR-WHOM, FR-CALENDAR-EDIT-PLAN-DETAILS" summary="Spec lets any member edit any Plan; the model limits a child to Plans they created only for themselves (#460)" -->

#### Scenario: Member edits a scheduled Plan's details

- GIVEN a scheduled Plan exists
- WHEN a household member changes its title, description, or colour
- THEN those details are updated
- AND the Plan's identity, schedule, participants, and reminders remain unchanged

#### Scenario: Member cannot edit a cancelled Plan

- GIVEN a Plan is cancelled
- WHEN a household member tries to edit its title, description, or colour
- THEN the operation is rejected
- AND the Plan remains unchanged

---

### Requirement: Event Participant Management

A household SHALL be able to add and remove participants from an event.

Each participant must be a household member and may appear only once on a Plan. Participants cannot be added to or removed from a cancelled Plan.

<!-- pdac:cite id="FR-CALENDAR-MANAGE-PLAN-PARTICIPANTS" digest="sha256:06d2a69221acac03db6597a15b0f4ba21cb139ad62d928323ac0795bb4135abc" -->

<!-- pdac:cite id="UC-CALENDAR-MANAGE-PLAN-PARTICIPANTS" digest="sha256:c43784ff07de595c417768030d8d857dbaff95ca32aa2125626048e27d082e22" -->

<!-- pdac:cite id="BR-CALENDAR-PARTICIPANT-UNIQUE" digest="sha256:b690a242a9d3d0ef4a1db0a8bebc1aef35a991b1a0a27e10f84eebc3dca78282" -->

<!-- pdac:cite id="BR-CALENDAR-PARTICIPANT-IN-HOUSEHOLD" digest="sha256:f623ece46da14fa7a170c70b043953ba411e57fa85f5c4a040b1fff91cdcd645" -->

<!-- pdac:cite id="BR-CALENDAR-CANCELLED-PLAN-IS-CLOSED" digest="sha256:599c500bb2d7c2fe55ab003998aad87f2aa58f667553ba880045ed02a70120a9" -->

<!-- pdac:cite id="TERM-PLAN-PARTICIPANT" digest="sha256:d26d0159e743bf71f303e354e9c99b328c0601388d7378c6e2fb1ea03d6126b4" -->

<!-- pdac:cite id="SB-CALENDAR-ADD-PARTICIPANT" digest="sha256:a668d057a0cb15861bdc29a2db948b80df094f9f7bbc8010400f3915b0c345c8" -->

<!-- pdac:cite id="SB-CALENDAR-ADD-DUPLICATE-PARTICIPANT" digest="sha256:8ad0a40cc4e8ad521329be5954b5696702164334e147e779cd5752fd763853b8" -->

<!-- pdac:cite id="SB-CALENDAR-ADD-PARTICIPANT-CANCELLED-PLAN" digest="sha256:4e66bc1d19ad6bac18675f3040358a5ec3f40f98b2ea8e6722c8d577246fd668" -->

<!-- pdac:cite id="SB-CALENDAR-REMOVE-PARTICIPANT" digest="sha256:7a3168aefbee3875be165bdbb01625cc71bd2fd55366fe0053186eb9b50ebdfd" -->

<!-- pdac:cite id="SB-CALENDAR-REMOVE-NON-PARTICIPANT" digest="sha256:da3e7d4e873e5e51abbdbfc4453a8a702c33826b63c3ed4502644796d5c9de55" -->
<!-- pdac-drift ids="BR-CALENDAR-WHO-PLANS-FOR-WHOM, FR-CALENDAR-MANAGE-PLAN-PARTICIPANTS" summary="Spec lets any member change participants; the model limits a child to Plans they created only for themselves, with nobody else in them (#460)" -->

#### Scenario: Participant is added to an event

- GIVEN an event exists in scheduled status
- AND a household member is not already a participant
- WHEN the household adds that member as a participant
- THEN the member is added to the Plan's participant set

#### Scenario: Duplicate participant is rejected

- GIVEN an entity is already a participant in an event
- WHEN the household attempts to add the same entity again
- THEN the operation is rejected

#### Scenario: Participant cannot be added to a cancelled event

- GIVEN an event in cancelled status
- WHEN the household attempts to add a participant
- THEN the operation is rejected

#### Scenario: Participant is removed from a Plan

- GIVEN an entity is a participant in a scheduled event
- WHEN the household removes that participant
- THEN the entity is no longer in the event's participant set
- AND the event and other participants remain unchanged

#### Scenario: Participant cannot be removed from a cancelled Plan

- GIVEN a cancelled Plan has a participant
- WHEN the household attempts to remove that participant
- THEN the operation is rejected
- AND the participant remains on the Plan

#### Scenario: Removing a non-participant is rejected

- GIVEN an entity is not a participant in an event
- WHEN the household attempts to remove that entity
- THEN the operation is rejected

---

### Requirement: Event Reminders

A household SHALL be able to add and remove time-based reminders on a scheduled Plan.

Reminders are defined as offsets relative to the event's start time (e.g. 30 minutes before, 24 hours before). Each offset must be unique per event. Calendar defines reminder schedules; notification delivery belongs to infrastructure.

<!-- pdac:cite id="FR-CALENDAR-MANAGE-PLAN-REMINDERS" digest="sha256:dd871667f046f59446c323e0f1512944b5680459a6f38a1be9b479425a1ea568" -->

<!-- pdac:cite id="UC-CALENDAR-MANAGE-PLAN-REMINDERS" digest="sha256:a18c706609245afb9e80b31a9d7a4784cab0a0490daa724bdd4c9185328335b9" -->

<!-- pdac:cite id="BR-CALENDAR-REMINDER-OFFSET-UNIQUE" digest="sha256:c01cb2c91642c63975eb58fc956c40913bfad385ffea1c0b69b97f8ddd118a1e" -->

<!-- pdac:cite id="BR-CALENDAR-REMINDER-BEFORE-START" digest="sha256:f2d7b2ea5566604e52fc9639e3d7a31efe73cfe682fd21926e8fe19c4e0eed4b" -->

<!-- pdac:cite id="TERM-REMINDER" digest="sha256:b38b1c576bee0732b7aea54f6f1216c03fe33cc574b7b8919307fbd87b8972e1" -->

<!-- pdac:cite id="SB-CALENDAR-ADD-REMINDER" digest="sha256:7187bfa5569469aa3d110d79fe757c79208bf6e767fd32ebf87f451e0049acec" -->

<!-- pdac:cite id="SB-CALENDAR-ADD-DUPLICATE-REMINDER" digest="sha256:1e83384c59bdbda6e89b7fb867f28adddd29c565ccb56a86c5a19cac60dca966" -->

<!-- pdac:cite id="SB-CALENDAR-REMOVE-REMINDER" digest="sha256:b0d2e277e6afe0aba8d16fe3fa1a3f1fd663735984ba36053d2c0e7f122d0bf1" -->

<!-- pdac:cite id="SB-CALENDAR-REMOVE-MISSING-REMINDER" digest="sha256:a4861167aedb5073221e926ebf2b5460b002219d1f7cec4e44192724e3e5a056" -->
<!-- pdac-drift ids="TERM-REMINDER, BR-REMINDER-DELIVERY, FR-TELEGRAM-REMINDERS, BR-CALENDAR-WHO-PLANS-FOR-WHOM" summary="Spec leaves reminder delivery to infrastructure and lets any member change reminders; the model publishes each reminder in the family group and limits what a child may change (#462)" -->

#### Scenario: Reminder is added to an event

- GIVEN a scheduled Plan exists
- AND no reminder with the same offset already exists on that event
- WHEN the household adds a reminder with an offset
- THEN the reminder is added to the event's reminder set

#### Scenario: Duplicate reminder offset is rejected

- GIVEN a reminder with a specific offset already exists on an event
- WHEN the household adds a reminder with the same offset
- THEN the operation is rejected

#### Scenario: Reminder is removed from an event

- GIVEN a reminder with a specific offset exists on an event
- WHEN the household removes that reminder
- THEN the reminder is no longer part of the event's reminder set
- AND the event and other reminders remain unchanged

#### Scenario: Reminders cannot be changed on a cancelled Plan

- GIVEN a cancelled Plan has a reminder
- WHEN the household attempts to add or remove a reminder
- THEN the operation is rejected
- AND the Plan's reminders remain unchanged

#### Scenario: Removing a non-existent reminder is rejected

- GIVEN no reminder with a specific offset exists on an event
- WHEN the household attempts to remove a reminder with that offset
- THEN the operation is rejected

---

### Requirement: Outlook Account Connection

A member SHALL be able to connect a Microsoft Outlook account to their DomusMind identity for read-only calendar ingestion. Before the member starts provider authorization, the product SHALL explain that eligible entries are shared with the household by default, that a calendar default can be overridden for individual events, and that Outlook-private entries appear as Busy with their time.

Only the household member linked to the signed-in account SHALL start authorization, connect, configure, manually sync, disconnect or inspect their own provider connections. Every operation SHALL verify that the member and connection belong to the requested household. Household managers SHALL have a separate status-only view of other members' connections, with no account details, provider calendar names or imported entries. These connection permissions do not change shared Agenda visibility. Scheduled synchronization SHALL use an internal worker authority and SHALL verify the connection's household and member.

Connecting establishes a delegated external calendar connection. Connection requires a successful delegated authorization including `Calendars.Read` and `offline_access` scopes. A member may not have two active connections to the same Outlook account. Connecting does not create native Event aggregates. The initial data import occurs through a subsequent sync operation. On connection creation, default sync settings are applied: a sync horizon of now − 1 day to now + 90 days forward, scheduled refresh enabled with a default interval of 60 minutes.

<!-- pdac:cite id="FR-CALENDAR-CONNECT-OUTLOOK" digest="sha256:6dd4f7c12cd5cfdd562f72a4822c9dbe4460ba97eaeafab2beb8824d9d71ca37" -->

<!-- pdac:cite id="UC-CALENDAR-CONNECT-OUTLOOK" digest="sha256:f82e7624c6382d686e783e5ffb4f1e2a8c8931433974ed956ce2b2112df1d16f" -->

<!-- pdac:cite id="JRN-CALENDAR-BRING-OUTLOOK-INTO-AGENDA" digest="sha256:1d019646645fc9bb9285fef03baf726155e9eb2e07d35333fbaf574b47148ef5" -->

<!-- pdac:cite id="ACT-MICROSOFT-OUTLOOK" digest="sha256:a274a18ef29171d475391275699318abf8c93ee7fa3daf494741dbe1fce6af66" -->

<!-- pdac:cite id="BR-CALENDAR-OUTLOOK-REQUIRED-ACCESS" digest="sha256:556b0ae693f9cb4396113be0e3c161fd22a811c5d94db7d976635570241ad1f1" -->

<!-- pdac:cite id="BR-CALENDAR-ONE-CONNECTION-PER-ACCOUNT" digest="sha256:7ebb4f852677a608d2037cf65b1910e49d3a2e4ee13cb70e59a83cf525777e94" -->

<!-- pdac:cite id="BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS" digest="sha256:852e4e3aa073d3d0c1f941000663496a61aa13a88af4b840e03c44fe241bb1fc" -->

<!-- pdac:cite id="BR-CALENDAR-DEFAULT-REFRESH-HOURLY" digest="sha256:c575f89178139004976122190d8a13c8136f3992a7a9190d2fd419859c41f54a" -->

<!-- pdac:cite id="BR-CALENDAR-EXTERNAL-ENTRIES-NEVER-BECOME-PLANS" digest="sha256:f538589cc3d3dd54bfc8539b59e38f13f87b49547cf25e651e8ce2906810583e" -->

<!-- pdac:cite id="TERM-EXTERNAL-CALENDAR-CONNECTION" digest="sha256:71fd7f91ddaeb838b698bee045adaad8e95f3790cd3637633ab0fb9ff4af6671" -->

<!-- pdac:cite id="TERM-SYNC-HORIZON" digest="sha256:d5e8c5b396642312a552935a31f6134a752040f75fb821ceb329e545f6aac81f" -->

<!-- pdac:cite id="SB-CALENDAR-CONNECT-OUTLOOK" digest="sha256:ccc495aab7a5f152ae5cd027a6c82491bfe64c0d8ad8e0938ffd10aff893d732" -->

<!-- pdac:cite id="SB-CALENDAR-CONNECT-DUPLICATE-ACCOUNT" digest="sha256:f3900665713dc2f78171d2306284576fe3fdc4e676b9757e73af1b3bd2ee2949" -->

<!-- pdac:cite id="SB-CALENDAR-CONNECT-MISSING-ACCESS" digest="sha256:736cc5226870fe1cda9a6cc175028c4642e3be9205a3e9a6da387857b4f20a3b" -->

#### Scenario: Member connects an Outlook account

- GIVEN a family member exists
- AND a successful delegated authorization for a Microsoft account is available
- WHEN the member connects the Outlook account
- THEN an external calendar connection is created associated with that member
- AND the connection status is pending initial sync
- AND no native Event aggregates are created

#### Scenario: Duplicate connection for the same account is rejected

- GIVEN a member already has an active connection to a specific Outlook account
- WHEN the member attempts to connect the same account again
- THEN the operation is rejected

#### Scenario: Connection with missing required scopes is rejected

- GIVEN a delegated authorization does not include the required scopes
- WHEN a member attempts to connect the account
- THEN the connection is rejected

---

### Requirement: External Calendar Connection Health

<!-- pdac:cite id="FR-CALENDAR-SHOW-CONNECTION-STATUS" digest="sha256:fd1c7f73d3248c6b8f4aebb2c7298138d025fdd2c8d4b6bc01114b0dddbfcab5" -->
<!-- pdac:cite id="LC-EXTERNAL-CALENDAR-CONNECTION" digest="sha256:04f6d9502ca9d27cab5239ef3a179979ad42aa0a2b4cf67d11d87916f80ce7ec" -->
<!-- pdac:cite id="SB-CALENDAR-FULL-RELOAD-STAYS-SYNCING" digest="sha256:5c47b53b4138ee73b15324084013653997f70ab972d86903c35951afd4bb76e6" -->

A member SHALL see each connection's product status, each selected calendar's default family sharing detail, and its last error when present. The status catalog is Pending initial sync, Healthy, Syncing, Partial failure, Failed, Authorization expired and Disconnected. Failed and Authorization expired SHALL carry the failure reason. A full reload SHALL run within Syncing; Needs attention and Rehydrating are not separate product states (CHG-STATE-MODEL-COMPLETION).

#### Scenario: Full reload retains the sync progress state

- GIVEN a connection is Syncing and its incremental sync state is invalid
- WHEN the connection loads the selected calendars for its configured horizon
- THEN the connection remains Syncing while the full reload runs
- AND no separate Rehydrating product state is shown

### Requirement: External Calendar Configuration

A member SHALL be able to configure which provider calendars are selected for ingestion, each calendar’s default family sharing detail, an individual-event override and the connection’s sync horizon.

Supported sync horizons: 30, 90, 180, or 365 days forward. Changing the selected calendars or the sync horizon triggers rehydration of affected feeds. Removed feeds stop projecting entries and their sync state is cleared. A configuration change must not create native Event aggregates.

<!-- pdac:cite id="FR-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR" digest="sha256:b8ae8b52b1f93b399848dfd6cfb7de8b8388b1067aa5c72a098d7a16a95bebeb" -->

<!-- pdac:cite id="UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR" digest="sha256:a0babda5944e4b90fa9162e4aff282d0fe7e800540aa5ffcdc8094730680831d" -->

<!-- pdac:cite id="BR-CALENDAR-SUPPORTED-SYNC-HORIZONS" digest="sha256:5d1b47fcee5b94be9694ea0fa110b322e2a49bad64c13f55960f9ba08d041adf" -->

<!-- pdac:cite id="BR-CALENDAR-HORIZON-CHANGE-RELOADS" digest="sha256:527642b201f7aacf2cdfc8441a3bda28fad89badfc903e904535019f900d22bb" -->

<!-- pdac:cite id="BR-CALENDAR-ONLY-SELECTED-FEEDS-IMPORT" digest="sha256:99f6fe7d4fa4be123e4b54cc5e23a54b6f9810ffc173e74c7295ea1c6e6baf9e" -->

<!-- pdac:cite id="BR-CALENDAR-EXTERNAL-ENTRIES-NEVER-BECOME-PLANS" digest="sha256:f538589cc3d3dd54bfc8539b59e38f13f87b49547cf25e651e8ce2906810583e" -->

<!-- pdac:cite id="TERM-EXTERNAL-CALENDAR-FEED" digest="sha256:772d12e882f0dacbf4f924ec49feafbeb981292391ec93648456b5b9413a9792" -->

<!-- pdac:cite id="TERM-SYNC-HORIZON" digest="sha256:d5e8c5b396642312a552935a31f6134a752040f75fb821ceb329e545f6aac81f" -->

<!-- pdac:cite id="SB-CALENDAR-CONFIGURE-SELECTION-AND-HORIZON" digest="sha256:1d30d2d05e242313bb1b6df92582aabf7d14327baa86c663f490a8c13aa9ce43" -->

<!-- pdac:cite id="SB-CALENDAR-DESELECT-FEED" digest="sha256:90876b7145514f5b21efdc45116772200cb482f879c93de9394ccc68f7d610be" -->

<!-- pdac:cite id="SB-CALENDAR-HORIZON-CHANGE-RELOADS" digest="sha256:32a934be9368ab2a4f217b0efdb3b31f5a6c73abbdc43ef10da1da29a3cbf5d4" -->

<!-- pdac:cite id="SB-CALENDAR-UNSUPPORTED-HORIZON" digest="sha256:0ef2bf7bdb22fe129bb9ccdf5a9b808c2213742359b664c6499e472b5b3da8a9" -->

#### Scenario: Member selects calendars and sets a sync horizon

- GIVEN an active external calendar connection exists
- WHEN the member selects one or more provider calendars and sets a supported horizon value
- THEN the connection updates its selected feed set and horizon configuration

<!-- pdac:cite id="SB-AGENDA-CALENDAR-DEFAULT-OVERRIDE" digest="sha256:d489f23cc7e3334ad31f414f51c3f1c416534b051631b7e4f92978aa09106d62" -->

#### Scenario: Owner sets a calendar default and event override

- GIVEN a member owns a connected calendar
- WHEN they choose a default family visibility and override it for one imported event
- THEN eligible events use the calendar default except for the overridden event
- AND the provider calendar and its event are not modified

#### Scenario: Outlook presents an event as a new identity

- GIVEN an event has an individual sharing override
- AND Outlook presents an event under a new identifier that cannot be reliably matched to the earlier entry
- WHEN the new entry is imported
- THEN it uses the destination calendar's default sharing detail
- AND the product explains that a full-detail default can expose its original details

#### Scenario: Another member cannot change a sharing choice

- GIVEN an imported calendar belongs to one household member
- WHEN another household member, including a household manager, attempts to change its sharing choices
- THEN the change is denied

#### Scenario: Deselected feed stops projecting

- GIVEN a feed is currently selected and projecting entries
- WHEN the member deselects that feed
- THEN stored entries from that feed stop appearing in projections
- AND that feed's delta state is cleared

#### Scenario: Horizon change triggers rehydration

- GIVEN an active connection with a stored sync state
- WHEN the member changes the sync horizon to a different supported value
- THEN existing delta cursors for affected feeds are discarded
- AND the next sync performs a fresh bounded load for the new window

#### Scenario: Unsupported horizon value is rejected

- GIVEN a sync horizon value is not one of the supported options (30, 90, 180, 365 days)
- WHEN the member attempts to save the configuration
- THEN the operation is rejected

---

### Requirement: External Calendar Disconnection

A member SHALL be able to disconnect an external calendar connection.

Disconnection removes the connection and all its imported read-only entries from DomusMind. Disconnection does not modify any native Event aggregates. Imported entries owned by the connection stop appearing in Agenda projections immediately after disconnection. Disconnection removes only DomusMind's local integration state and locally held delegated access material — no operations are performed on the provider account or provider-side calendars.

<!-- pdac:cite id="FR-CALENDAR-DISCONNECT-EXTERNAL-CALENDAR" digest="sha256:a765e9f46bd2d5de55ff5c2e50daa4ac2eaef58df4ce44f8868cda2c9c2b4f76" -->

<!-- pdac:cite id="UC-CALENDAR-DISCONNECT-EXTERNAL-CALENDAR" digest="sha256:3a3e5fa7533474185fbda7d556bb496ff71feb16302a5e219ff587eba5a386bc" -->

<!-- pdac:cite id="BR-CALENDAR-DISCONNECT-IS-LOCAL" digest="sha256:4b321feb9a5f47fbcc724b1e6d70a152b70dc67343f5a0d518470aaeb67f19d8" -->

<!-- pdac:cite id="BR-CALENDAR-EXTERNAL-ENTRIES-NEVER-BECOME-PLANS" digest="sha256:f538589cc3d3dd54bfc8539b59e38f13f87b49547cf25e651e8ce2906810583e" -->

<!-- pdac:cite id="SB-CALENDAR-DISCONNECT" digest="sha256:08ccad7fc87478aee53ebac67db39444dd69f4badb02aff22d6b89e14f8b8e06" -->

<!-- pdac:cite id="SB-CALENDAR-DISCONNECT-UNKNOWN" digest="sha256:96cbddcb5828d1d7b4bb861ab0218a4e981cc751ea06225292b0e2f813e6537a" -->

#### Scenario: Member disconnects a connection

- GIVEN an active external calendar connection exists
- WHEN the member disconnects it
- THEN the connection is removed
- AND all imported entries from that connection are cleared or tombstoned
- AND those entries no longer appear in Agenda projections
- AND no native Event aggregates are modified

#### Scenario: Disconnecting a non-existent connection is rejected

- GIVEN a connection ID that does not exist
- WHEN a disconnection is attempted
- THEN the operation is rejected

---

### Requirement: External Calendar Synchronization

A member SHALL be able to manually trigger synchronization of an external calendar connection.

Synchronization imports new, updated, and deleted occurrences from each selected feed within the active sync horizon. The sync operates incrementally using a stored delta cursor when one is available; otherwise it performs a fresh bounded load. Two synchronizations of the same connection must not run concurrently. Imported entries remain read-only.

<!-- pdac:cite id="FR-CALENDAR-SYNC-EXTERNAL-CALENDAR" digest="sha256:f16504c1d6cf6675d7c6c69c42341df2bbd3bbf0bb34fafbdf436295cfe0d04b" -->

<!-- pdac:cite id="UC-CALENDAR-SYNC-EXTERNAL-CALENDAR" digest="sha256:f746aca62b90d3d0aae89897c14887090dc6c05b5e944f4c03de96d17fa0c2f1" -->

<!-- pdac:cite id="BR-CALENDAR-NO-CONCURRENT-SYNC" digest="sha256:cb91537c8a00c86ee5a8efeb0ae78ae4d5c94f112a9f7445c4792e78295b0d78" -->

<!-- pdac:cite id="BR-CALENDAR-ONLY-SELECTED-FEEDS-IMPORT" digest="sha256:99f6fe7d4fa4be123e4b54cc5e23a54b6f9810ffc173e74c7295ea1c6e6baf9e" -->

<!-- pdac:cite id="BR-CALENDAR-HORIZON-CHANGE-RELOADS" digest="sha256:527642b201f7aacf2cdfc8441a3bda28fad89badfc903e904535019f900d22bb" -->

<!-- pdac:cite id="BR-CALENDAR-EXTERNAL-ENTRIES-READ-ONLY" digest="sha256:d130b6af857c8505fbba73b93c59e9059fe9c40f96f0f4ec3c5cab572f654f20" -->

<!-- pdac:cite id="TERM-EXTERNAL-CALENDAR-SYNC" digest="sha256:0e5da4d3e6581d5bf94cb0170f4300c4b79ec1f611944fd9055a4a3088e3a72e" -->

<!-- pdac:cite id="SB-CALENDAR-MANUAL-SYNC" digest="sha256:d2bb53909bbecb5dff7cfdc073dbd4f73fda69653322c0044b6785aadd914c3e" -->

<!-- pdac:cite id="SB-CALENDAR-SYNC-INVALID-STATE" digest="sha256:370dca1d13b48e90d8162c7abac63a757345f12b1e1fde3cb798614476dde235" -->

<!-- pdac:cite id="SB-CALENDAR-SYNC-CONCURRENT" digest="sha256:f008c597906fc26b4326b2c9d9fdfe0f441b312037e758cb88068188187e362b" -->

<!-- pdac:cite id="SB-CALENDAR-SYNC-NO-FEEDS" digest="sha256:48bc3d8c7c4a4c71c9c2b94a5752f6dc987819b03b1bdb85c39083dee5dd94e9" -->

#### Scenario: Manual sync imports entries from selected feeds

- GIVEN an active connection with at least one selected feed
- WHEN the member triggers a sync
- THEN entries from all selected feeds within the horizon are imported or updated
- AND the sync cursor for each feed is updated

#### Scenario: Sync with invalid delta cursor falls back to fresh load

- GIVEN a stored delta cursor is invalid or stale
- WHEN a sync is triggered
- THEN a fresh bounded load is performed while existing entries and sharing choices are retained under the applicable visibility policy
- AND a new cursor is stored after successful reconciliation
- AND a failed load does not erase the existing entries or sharing choices

#### Scenario: Failed reload does not replace the recorded window

- GIVEN a selected feed has a recorded sync window and retained entries
- WHEN a bounded reload fails before the provider completes it
- THEN the previous recorded window, entries and sharing choices remain unchanged

#### Scenario: Concurrent sync for the same connection is rejected

- GIVEN a sync is already running for a connection
- WHEN another sync for the same connection is triggered
- THEN the second request is rejected or deferred

#### Scenario: Sync with no selected feeds is a no-op

- GIVEN a connection has no selected feeds
- WHEN a sync is triggered
- THEN no entries are imported and the sync completes without error

---

### Requirement: Background Feed Refresh

The system SHALL automatically refresh stale external calendar connections in the background so that the Agenda stays current without requiring manual sync.

The default refresh interval is 60 minutes. Catch-up triggers also fire on user login and when Agenda is opened in Member scope with a stale connection. A connection is never synced concurrently with itself. A batch failure for one connection must not prevent other connections from refreshing. Background refresh must not create native Event aggregates.

<!-- pdac:cite id="FR-CALENDAR-BACKGROUND-REFRESH" digest="sha256:370d3be76355ceae3e9b2a35f5bdd2482fb036b6fcf012e11c401b4684e55acc" -->

<!-- pdac:cite id="UC-CALENDAR-REFRESH-EXTERNAL-CALENDARS" digest="sha256:3e4dc7edcf6b4b08e8baa562cf32b64550329556140a280919d04499ac1d44a6" -->

<!-- pdac:cite id="ACT-CALENDAR-SYNC-SCHEDULER" digest="sha256:93756f5008efb26952e8def217428fcc7601ce2adecce3b0dddf877757493a33" -->

<!-- pdac:cite id="BR-CALENDAR-DEFAULT-REFRESH-HOURLY" digest="sha256:c575f89178139004976122190d8a13c8136f3992a7a9190d2fd419859c41f54a" -->

<!-- pdac:cite id="BR-CALENDAR-NO-CONCURRENT-SYNC" digest="sha256:cb91537c8a00c86ee5a8efeb0ae78ae4d5c94f112a9f7445c4792e78295b0d78" -->

<!-- pdac:cite id="BR-CALENDAR-REFRESH-FAILURES-ISOLATED" digest="sha256:5b87e85948d6eb058eacf38cc24a2ee1a5b8afe75104318de9d208a7878366fe" -->

<!-- pdac:cite id="BR-CALENDAR-EXTERNAL-ENTRIES-NEVER-BECOME-PLANS" digest="sha256:f538589cc3d3dd54bfc8539b59e38f13f87b49547cf25e651e8ce2906810583e" -->

<!-- pdac:cite id="SB-CALENDAR-REFRESH-STALE" digest="sha256:2cf9fb91fc8460221c43e1f02ce2454e619ae4a3416dbbab49cc6165f12b4e8a" -->

<!-- pdac:cite id="SB-CALENDAR-REFRESH-SKIP-FRESH" digest="sha256:eb3552e4ea5c9042198cf32f5b7e9890e59edbc52a77a94050bb16d18a703eac" -->

<!-- pdac:cite id="SB-CALENDAR-CATCH-UP-ON-AGENDA-OPEN" digest="sha256:ac3ec6421a6dcf9c4c0f0a07350c93e5be1f7dc0faa0400a1b3b33d9d9e48404" -->

#### Scenario: Stale connection is refreshed automatically

- GIVEN a connection's last successful sync is older than the configured threshold
- WHEN the background worker evaluates connections
- THEN that connection is synchronized
- AND the sync timestamp is updated

#### Scenario: Already-fresh connection is skipped

- GIVEN a connection was recently synchronized and no selected feed needs privacy-metadata recovery
- WHEN the background worker evaluates connections
- THEN that connection is skipped

<!-- pdac:cite id="BR-CALENDAR-PRIVACY-METADATA-BACKFILL" digest="sha256:8d6dcb68459176e84cfd6896be54149e5457454a64a56d893b5ab17f0a9575ca" -->

<!-- pdac:cite id="SB-CALENDAR-PRIVACY-BACKFILL" digest="sha256:9a7a826021c7cc0245fe16d43469482b590ecfbf15eaf61d13accce8a39bcd92" -->

#### Scenario: Recently synchronized calendar needs privacy-metadata recovery

- GIVEN a selected calendar has an eligible stored event with unknown provider privacy metadata
- AND scheduled refresh is enabled
- WHEN the scheduler evaluates the connection at its configured interval
- THEN a bounded recovery load is eligible even when ordinary synchronization is fresh
- AND existing entries and sharing choices are retained until successful reconciliation

#### Scenario: Catch-up sync fires when Agenda opens with stale state

- GIVEN a member opens Agenda in Member scope
- AND one of their connections has stale state
- WHEN the Agenda loads
- THEN a catch-up sync is triggered for the stale connection

---

### Requirement: Household Timeline Projection

The system SHALL produce a unified household-scope temporal read model for a requested date window.

This requirement governs the shared Agenda projection. The older household-timeline endpoint and conversational or scheduled audiences retain their separately scoped behaviour; they do not yet include imported calendar entries.

The Agenda assembles Plans, Tasks due within the window, projected Routine occurrences, temporal List Items, Meal slots and eligible imported external calendar entries. Household members generally see one another’s eligible imported entries, subject to the applicable sharing detail and provider privacy rules. The projection is read-only; it must not create or modify any record. A temporal List Item linked to a Plan projects independently of that Plan as a separate entry.

Projected entries follow this priority order within a day: overdue → tasks due today → list items with importance → plans and eligible active imported entries (by start time) → routines → list items without importance → completed/checked.

<!-- pdac:cite id="FR-AGENDA-HOUSEHOLD-TIMELINE" digest="sha256:63d42626b1ae5adb59517418d3f3cf0f0d0092cf9a56602c1922256eafa2917b" -->

<!-- pdac:cite id="UC-AGENDA-VIEW-HOUSEHOLD-AGENDA" digest="sha256:48ba472a1b3007a05e546fc9409b20a6f48bc4c9da1ef0b62c69ccb243751f82" -->

<!-- pdac:cite id="TERM-HOUSEHOLD-TIMELINE" digest="sha256:36a5f8f4457d08ce2acd207c69aaba66f247b8fa7b1084d8330850d8af3b0331" -->

<!-- pdac:cite id="TERM-AGENDA" digest="sha256:33774c64622b00c9f63f756eb629bc119e67acc557bbc446555a6111cf790976" -->

<!-- pdac:cite id="BR-AGENDA-PROJECTION-READ-ONLY" digest="sha256:e403182084fc59ca02c67a684a1619adf896f816aea4d7ab9c40bf589c0fc874" -->

<!-- pdac:cite id="BR-AGENDA-ENTRY-PRIORITY-ORDER" digest="sha256:01ee179e2c1be8bd924a388eda85bc3ef705c8cad586dd06e93d1858a2e25090" -->

<!-- pdac:cite id="BR-CALENDAR-SHARED-EXTERNAL-ENTRIES" digest="sha256:6cf4a9050fc9ee397daa3d2669b9bc04a9cb4b98e1b65b285c8d9a696efbc089" -->

<!-- pdac:cite id="BR-LISTS-AGENDA-PROJECTION" digest="sha256:c60ba31adcbc7f86578a7252565b861dfa4ee7947ba018a1f9b9a40f82306967" -->

<!-- pdac:cite id="BR-LISTS-PLAN-LINK-DOES-NOT-PROJECT" digest="sha256:2bdc7fe6d5bc3727361258ac8d5fd7e22f16d3056002e48b7eaa663a2ff1c150" -->

<!-- pdac:cite id="SB-AGENDA-HOUSEHOLD-ALL-SOURCES" digest="sha256:6cc0744da108b831d0721c583bd408eed23fe39d4c6c4a62496104e98de52b5c" -->

<!-- pdac:cite id="SB-AGENDA-HOUSEHOLD-LIST-ITEMS" digest="sha256:4bb5ce58eb9e9aca02dc0897f38d3f6ffe17afba2dff74f55947180e313027da" -->

<!-- pdac:cite id="SB-AGENDA-HOUSEHOLD-SHARED-EXTERNAL" digest="sha256:edf5cf022f776fe490d8569af6c94313a24bc2d0d71470de566addc232f369a6" -->

<!-- pdac:cite id="BR-MEALS-AGENDA-PROJECTION" digest="sha256:fecf2e8fbd7fdf7674ba5f7d8870727b2d53f87d2da15c73e0bed19ffb4af998" -->

<!-- pdac:cite id="FR-MEALS-AGENDA-PROJECTION" digest="sha256:c647b93ceb2e80493b6ea0d5df2ab49ac174e5623a111df1a57cf0e03633561c" -->

<!-- pdac:cite id="SB-MEALS-AGENDA-SHOWS-ASSIGNED-MEAL" digest="sha256:a40268ca794a6a5d985fec6059d791c737a26fe70c48296e704d6ebe00a429d9" -->

#### Scenario: Household timeline includes events, tasks, routines, and list items

- GIVEN a family has scheduled events, pending tasks, active routines, and list items with due dates
- WHEN the household timeline is requested for a date
- THEN the Plan, task, routine, and List Item appear for that date
- AND eligible imported calendar entries appear under the applicable sharing rules

#### Scenario: Meal slots appear as distinct household Agenda entries

- GIVEN a meal slot has an assigned meal
- WHEN the household Agenda is requested for that date
- THEN the meal appears as a distinct, non-timed household entry
- AND an Unplanned slot without notes is not shown
- AND the meal is not a Plan

#### Scenario: Temporal list items project into the household timeline

- GIVEN a list item has a due date within the requested window
- WHEN the household timeline is requested
- THEN the list item appears with a list-item type discriminator
- AND it is distinguishable from tasks and plans

#### Scenario: Eligible external entries appear in the household timeline

- GIVEN a member has eligible imported external calendar entries
- WHEN a household member requests the household timeline
- THEN those entries appear with the detail permitted by the sharing and provider privacy rules

---

### Requirement: Member Agenda Projection

The system SHALL produce a member-scoped temporal read model for a requested date window.

The projection includes Plans the member participates in and household Plans with no participants, Tasks assigned to the member, Routines for the member or household scope, temporal List Items, and External Calendar Entries from that member's active connections. A Plan whose participants are only other people is not shown. External entries belong to the member whose connection owns them, are read-only and use the permitted sharing representation; full-detail entries carry a source label (e.g. "Outlook"). An external entry is included only when the connection is active, the feed is selected, the entry falls within its last completed recorded sync window when one exists, and the entry has not been tombstoned as deleted. When a legacy feed has no recorded window or a reload has invalidated it, existing entries remain available in the requested date window under their sharing and provider-privacy rules until a successful sync records a new window. The projection is read-only; it must not create or modify any record.

<!-- pdac:cite id="FR-AGENDA-MEMBER-AGENDA" digest="sha256:e38a286704259f281f9568b19b7e821dee83a4e2912049819d4fe9fc1fa1baac" -->

<!-- pdac:cite id="UC-AGENDA-VIEW-MEMBER-AGENDA" digest="sha256:05e717460ce487da57b73fa705883e3046a9fa84a8490f2e2a25a327e9c4403b" -->

<!-- pdac:cite id="TERM-AGENDA-SCOPE" digest="sha256:ceeec597aea248359259463b13030ebd9226083ab75cbc8db1103b1d119e77b7" -->

<!-- pdac:cite id="TERM-EXTERNAL-CALENDAR-ENTRY" digest="sha256:1591f204cb6607d62de4a20fcd43b8d8ed490627b564bd7c571e356299fd85fa" -->

<!-- pdac:cite id="BR-AGENDA-MEMBER-SCOPE-PLANS" digest="sha256:fb1cc45142f9871212ec0c144e92003d0cdeeb427ce92397612c38ca1f2a175a" -->

<!-- pdac:cite id="BR-AGENDA-PROJECTION-READ-ONLY" digest="sha256:e403182084fc59ca02c67a684a1619adf896f816aea4d7ab9c40bf589c0fc874" -->

<!-- pdac:cite id="BR-CALENDAR-EXTERNAL-ENTRY-VISIBILITY" digest="sha256:f5ff9e1bf15f609303b4f41707eb08eae2c98e859ccff3d7a30f470c7562f4ef" -->

<!-- pdac:cite id="BR-CALENDAR-SHARED-EXTERNAL-ENTRIES" digest="sha256:6cf4a9050fc9ee397daa3d2669b9bc04a9cb4b98e1b65b285c8d9a696efbc089" -->

<!-- pdac:cite id="BR-CALENDAR-EXTERNAL-ENTRIES-READ-ONLY" digest="sha256:d130b6af857c8505fbba73b93c59e9059fe9c40f96f0f4ec3c5cab572f654f20" -->

<!-- pdac:cite id="SB-AGENDA-MEMBER-INCLUDES-IMPORTED" digest="sha256:d931b63fe9991cc51625409b252c881ba5eb6336922881ca915b8aaa642bcd02" -->

<!-- pdac:cite id="SB-AGENDA-HOUSEHOLD-SHARED-EXTERNAL" digest="sha256:edf5cf022f776fe490d8569af6c94313a24bc2d0d71470de566addc232f369a6" -->

<!-- pdac:cite id="SB-AGENDA-MEMBER-LIST-ITEMS-READ-ONLY" digest="sha256:8231ad3d04776f037c212779854491d81a971d0eca1fd320e617a373d65c93df" -->

<!-- pdac:cite id="SB-AGENDA-MEMBER-HOUSEHOLD-PLAN-WITHOUT-PARTICIPANTS" digest="sha256:d8d590d90b5ca72952ef0cb73e71e4fe022c50e4fe547cf21da0150a1eb8af53" -->


#### Scenario: Member agenda includes personal events and imported entries

- GIVEN a member participates in an event and has an active Outlook connection with entries
- WHEN the member agenda is requested for that date
- THEN both the native event and the external entries appear
- AND external entries are read-only and full-detail entries carry a source label

#### Scenario: Member Agenda includes unassigned household Plans only

- GIVEN a household has one Plan with no participants
- AND another Plan whose only participant is a different member
- WHEN this member's Agenda is requested
- THEN the Plan without participants appears
- AND the Plan for the other member does not appear

#### Scenario: Imported entries remain available in household scope

- GIVEN a member has eligible imported external calendar entries
- WHEN a household member requests Household scope
- THEN the entries appear with their permitted representation

#### Scenario: Member agenda projected list items are not editable in-view

- GIVEN a list item with a due date appears in a member's agenda
- WHEN the member views the agenda
- THEN the list item is distinguishable from tasks and plans
- AND it is not editable from Agenda — editing navigates to the Lists surface

---

### Requirement: Calendar Subscriptions

Household members with access to the household timeline can create and manage private read-only ICS subscriptions. A subscription is scoped to either all household Plans or the Plans of one household member. It expires 12 months after creation; renewal creates a new subscription. The owner can see access metadata and revoke a subscription.

<!-- pdac:cite id="FR-CALENDAR-MANAGE-SUBSCRIPTIONS" digest="sha256:d6628e5804a8e959841593a3a5b86044b264a42b170ee6b1233c7e6e9ebd6f61" -->

#### Scenario: Member creates a household subscription

- **WHEN** a member with timeline access creates a labeled household subscription
- **THEN** DomusMind returns a private ICS URL once
- **AND** the subscription expires 12 months after creation
- **AND** the owner can see its label, scope, expiry, last successful access and access count

#### Scenario: Member creates a single-member subscription

- **WHEN** a member with timeline access selects one current household member
- **THEN** the feed contains only Plans that include that member

#### Scenario: Owner revokes a subscription

- **WHEN** the owner revokes an active subscription
- **THEN** later feed requests using its URL are denied

### Requirement: Read-only ICS Subscription Feed

An active subscription provides a read-only ICS feed of DomusMind Plans within its scope. The feed includes Plan title and timing only. Imported Outlook entries, descriptions, locations and participants are excluded. External clients cannot change DomusMind Plans.

<!-- pdac:cite id="FR-CALENDAR-SERVE-SUBSCRIPTION-FEED" digest="sha256:bc9e6ff594f9ef7ba062d7e02e5f50b42b20f7407ef9c9bbf0c5b1a6b011a454" -->

<!-- pdac:cite id="BR-CALENDAR-SUBSCRIPTION-ACCESS" digest="sha256:f7db6fc0557ada6415b104ae666d440ece7d3752dab4dcbcfff063274ce987d5" -->

#### Scenario: External client reads an active feed

- **WHEN** a client requests an active subscription
- **THEN** DomusMind returns an ICS feed with only Plan title and timing within the chosen scope
- **AND** successful access time and count are updated

#### Scenario: Inactive subscription is requested

- **WHEN** a client requests an invalid, revoked or expired subscription
- **THEN** DomusMind denies the request without returning calendar information

---

## Notes

1. **Recurring Plans** — Recurring-plan management is not current product behavior; it is planned for V2 (decided: Q-0044). This specification does not define recurrence rules or recurring occurrences.

1. **Event completion** — `CompleteEvent` is listed as a future command in the context document. No feature spec exists. The context document notes "completed events cannot change schedule" as an invariant, which implies the state exists but its behavioral lifecycle is unspecified. This spec does not include a Completion requirement; the invariant is noted here only.

2. **Plan details** — A household member may edit a scheduled Plan's title, description, or colour without changing its identity or schedule. See Plan Details Editing.

1. **Reminder scheduling vs. delivery** — Reminders are offsets relative to a Plan's start; delivery (notification infrastructure) is outside Calendar. Reminders remain unchanged when a Plan is cancelled, and cannot be added or removed after cancellation (decided: Q-0043).

2. **Cancelled Plan participants** — Participants remain unchanged when a Plan is cancelled; they cannot be added or removed after cancellation (decided: Q-0043).

1. **Phase 1 sync: pull only** — External calendar synchronization is pull-based only. Webhook subscriptions are explicitly out of scope for Phase 1.

<!-- pdac:cite id="CON-CALENDAR-OUTLOOK-PULL-ONLY" digest="sha256:c575d9e19b4520f13a09facea0c1196b6a42ec1f4554865cdb470485d46eb4b0" -->

1. **`pausedUntil` for connections** — No equivalent time-bounded pause exists in the Calendar external connection model (unlike Routine Pause in Tasks). Connections are either active or disconnected.

2. **Background refresh triggers** — Catch-up triggers fire on login and when Agenda opens in Member scope. The exact staleness threshold (distinct from the 60-minute scheduled interval) is not specified in the source documents.

---

## Source References

- `docs/04_contexts/calendar.md` — primary context document: aggregates, invariants, commands, events, boundary rules, external calendar model
- `specs/features/calendar/schedule-event.md`
- `specs/features/calendar/reschedule-event.md`
- `specs/features/calendar/cancel-event.md`
- `specs/features/calendar/add-event-participant.md`
- `specs/features/calendar/remove-event-participant.md`
- `specs/features/calendar/add-reminder.md`
- `specs/features/calendar/remove-reminder.md`
- `specs/features/calendar/connect-outlook-account.md`
- `specs/features/calendar/configure-external-calendar-connection.md`
- `specs/features/calendar/disconnect-external-calendar-connection.md`
- `specs/features/calendar/sync-external-calendar-connection.md`
- `specs/features/calendar/refresh-external-calendar-feeds.md`
- `specs/features/calendar/view-family-timeline.md`
- `specs/features/calendar/view-member-agenda.md`
- `docs/03_domain/ubiquitous-language.md` — Plan vs Event terminology, Agenda architectural invariant
