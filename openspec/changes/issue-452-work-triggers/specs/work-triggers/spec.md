<!-- pdac-scope: cited -->

## ADDED Requirements

### Requirement: A new schedule starts disabled and a preview runs nothing

A new trigger SHALL be saved disabled. A preview SHALL show the next occurrences of a schedule and time zone and SHALL NOT create an occurrence, queue work or call a model. Changing the job, schedule or time zone of a saved trigger SHALL disable it. Only supported jobs SHALL be accepted.

<!-- pdac:cite id="BR-TRIGGER-IS-NOT-PUBLICATION" digest="sha256:72c714aed3cfcef806f47cedd71f29e0b23ad12a5b982b7904c58cf530f6494d" -->
<!-- pdac:cite id="LC-WORK-TRIGGER" digest="sha256:ed9596817a2a9efc410245f7e22e150b6c4c77588c328d925c197f43125fe81d" -->

#### Scenario: Preview then save

- **WHEN** the operator previews a daily schedule and then saves it
- **THEN** the preview created no occurrence, and the saved trigger is disabled and starts no work until it is enabled

#### Scenario: Unsupported job

- **WHEN** the operator saves a trigger for a job that is not supported
- **THEN** it is refused and nothing is stored

### Requirement: Source, execution and publication grants are independent

A trigger SHALL hold three separate grants: to read its source, to run its job and to publish its result. Enabling a trigger SHALL change none of them. An occurrence SHALL run only under the grants current when it starts, and SHALL record them.

<!-- pdac:cite id="BR-TRIGGER-IS-NOT-PUBLICATION" digest="sha256:72c714aed3cfcef806f47cedd71f29e0b23ad12a5b982b7904c58cf530f6494d" -->
<!-- pdac:cite id="BR-AGENT-WORK-IS-GRANTED" digest="sha256:b8a02fc348511bdf54d1358af7636458854d799f8a0d9dea7c51d858e058d698" -->

#### Scenario: Enabled without a source grant

- **WHEN** an enabled trigger without a source grant reaches its time
- **THEN** the occurrence records "not allowed", no source is read and no model is called

#### Scenario: Run grant without publication grant

- **WHEN** a result is ready for a trigger without a publication grant
- **THEN** it stays a draft and publishing it is refused

### Requirement: Each occurrence runs at most once

A scheduled occurrence SHALL be identified by its trigger and local calendar slot, so it SHALL run once across restarts, several processes and a change of owner. A repeated local time SHALL run once, at the first instant, and a nonexistent local time SHALL be recorded as skipped and run nothing. Two occurrences of one trigger SHALL never run together. An occurrence not started within 30 minutes of its time SHALL NOT run late by itself. A manual run SHALL be a separate occurrence and SHALL NOT use a scheduled slot.

<!-- pdac:cite id="FR-WORK-TRIGGERS" digest="sha256:3c5becd708e018ce126d92bd17ac9b6b3986d99d035ce8ce8660c0df7a67cf52" -->
<!-- pdac:cite id="BR-TRIGGER-IS-NOT-PUBLICATION" digest="sha256:72c714aed3cfcef806f47cedd71f29e0b23ad12a5b982b7904c58cf530f6494d" -->

#### Scenario: Restart at the scheduled minute

- **WHEN** the scheduler scans twice, from two processes, for the same due slot
- **THEN** one occurrence exists and the job ran once

#### Scenario: Clocks change

- **WHEN** a local time occurs twice, or does not occur, on the day of a clock change
- **THEN** the repeated time yields one occurrence and the nonexistent time is recorded as skipped and runs nothing

#### Scenario: Manual before scheduled

- **WHEN** the operator runs the job once before its scheduled time
- **THEN** both occurrences happen and are recorded apart, one manual and one scheduled

#### Scenario: Overlap

- **WHEN** a slot is due while an occurrence of the same trigger is still running
- **THEN** the later occurrence does not run, is recorded as not run, and the person responsible is told

### Requirement: A run that could not happen is explained and retried once

When an occurrence cannot run in time, the product SHALL show it to the person responsible with the cause or that the cause is not known, and SHALL offer a retry. A retry SHALL run once, after the current state and grants are checked again. Pressing it twice SHALL run once.

<!-- pdac:cite id="FR-WORK-TRIGGERS" digest="sha256:3c5becd708e018ce126d92bd17ac9b6b3986d99d035ce8ce8660c0df7a67cf52" -->
<!-- pdac:cite id="UC-MANAGE-WORK-TRIGGER" digest="sha256:399ce276b70612f2fb707d42a58e95cc60763f755e555047ae17139812868583" -->

#### Scenario: Retry twice

- **WHEN** the person presses Retry twice on one occurrence that did not run
- **THEN** one retry occurrence exists and the job ran once

#### Scenario: Retry after revocation

- **WHEN** a grant was revoked after the occurrence failed and the person retries
- **THEN** the retry is recorded as not allowed and nothing runs

### Requirement: Source outcomes are distinct

An occurrence SHALL record "nothing new", "source unavailable" or "not allowed" as different outcomes. When the source has nothing new, no model SHALL be called and nothing SHALL be sent.

<!-- pdac:cite id="BR-TRIGGER-IS-NOT-PUBLICATION" digest="sha256:72c714aed3cfcef806f47cedd71f29e0b23ad12a5b982b7904c58cf530f6494d" -->

#### Scenario: Nothing new

- **WHEN** the source version equals the last summarised version
- **THEN** the occurrence is recorded as nothing new, no work item exists and no delivery is created

#### Scenario: Source cannot be read

- **WHEN** the source cannot be read
- **THEN** the occurrence is recorded as source unavailable, not as nothing new

### Requirement: Ownership changes keep one owner per occurrence

A trigger SHALL have one owner who is a member of its household. Transferring or rolling back ownership SHALL NOT create, repeat or cancel an occurrence, and every occurrence SHALL record the one owner it was created under.

<!-- pdac:cite id="FR-WORK-TRIGGERS" digest="sha256:3c5becd708e018ce126d92bd17ac9b6b3986d99d035ce8ce8660c0df7a67cf52" -->

#### Scenario: Transfer and rollback

- **WHEN** ownership moves to another member and is then rolled back
- **THEN** the occurrences created in between name the owner of their time and no slot ran twice

### Requirement: Publication is separate, at most once, and checked when uncertain

A result SHALL be a draft until a person chooses to publish that occurrence and the trigger holds a publication grant. A publication SHALL be claimed before it is sent and SHALL NOT be sent again. When the outcome of a send is uncertain, it SHALL be checked before anything else is sent.

<!-- pdac:cite id="BR-TRIGGER-IS-NOT-PUBLICATION" digest="sha256:72c714aed3cfcef806f47cedd71f29e0b23ad12a5b982b7904c58cf530f6494d" -->

#### Scenario: Uncertain delivery

- **WHEN** a send ends with an unknown outcome and the person publishes again
- **THEN** the delivery is checked first and nothing is sent while the check cannot tell

### Requirement: Existing family schedules keep their authority

The family Telegram publication schedules, the calendar refresh and routines SHALL keep their own authority, fences and occurrence keys. A work trigger SHALL NOT read, change or replace them.

<!-- pdac:cite id="BR-TELEGRAM-JOB-POLICY" digest="sha256:e46cac42fd8d700ab1ab8c3981e5cddab3c02babf995978f71f66213768232e4" -->

#### Scenario: Agenda schedule unchanged

- **WHEN** work triggers are in use
- **THEN** the existing household Agenda publication timing and its tests behave as before
