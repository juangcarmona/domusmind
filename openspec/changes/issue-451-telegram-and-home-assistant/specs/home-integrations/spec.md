<!-- pdac-scope: cited -->

## ADDED Requirements

### Requirement: Each connection and operation has independent authority

Each Home Assistant connection SHALL have its own identity and reviewed operations. Configured, enabled, authorized and verified SHALL be separate facts. A changed or unreviewed operation, disabled connection or revoked grant SHALL prevent the next use and prevent an unfinished result from being shown. Addresses and credentials SHALL not appear in prompts, agent inputs, results or logs.

<!-- pdac:cite id="BR-CONFIGURED-IS-NOT-AUTHORIZED" digest="sha256:41526ec53a90ed9cfe1da24249f24e8c46a793bc39bb07f6113e62a37402c60a" -->

#### Scenario: Revocation during a read

- **WHEN** a simulated Home Assistant read begins and the connection is disabled before its result is released
- **THEN** the result is withheld and another connection remains usable

### Requirement: The operator assigns a home connection to one household

A platform operator SHALL assign a configured connection to one household before its manager may open it. An unassigned connection or one assigned to another household SHALL be refused for opening, closing, reading and actions. Assignment to another household SHALL be refused once assigned.

<!-- pdac:cite id="BR-HOME-ACCESS" digest="sha256:a234962f02316f9e59f396493e0efc1b424c9c9f3ac1e689089873af13db6a3d" -->

#### Scenario: Another manager tries to open an assigned connection

- **WHEN** a manager of another household requests to open a connection assigned to this household
- **THEN** the request is refused without changing the assignment or opening

#### Scenario: An unassigned connection is opened

- **WHEN** a manager requests to open a configured connection without an assignment
- **THEN** the request is refused

### Requirement: A home reading has an exact source and age

A reading SHALL resolve one authorized home, room and entity. Ambiguous or unavailable readings SHALL be reported as such, with no outside weather or guessed presence. A successful reading SHALL include value, unit, source and observation time; no fixed age threshold makes a value stale. Each home SHALL expose coverage and reasons for gaps.

<!-- pdac:cite id="FR-HOME-READINGS" digest="sha256:ed74ccc6146a3b18ee170d0894e768dc42fa901a4fc13eaf278c8c6ce22804e7" -->
<!-- pdac:cite id="BR-HOME-ACCESS" digest="sha256:a234962f02316f9e59f396493e0efc1b424c9c9f3ac1e689089873af13db6a3d" -->

#### Scenario: Two matching rooms

- **WHEN** two authorized homes contain a room with the same requested name
- **THEN** the result asks which home, without selecting a reading

#### Scenario: Unreachable presence source

- **WHEN** the selected Home Assistant instance is unreachable
- **THEN** presence is unknown, with no substituted result

### Requirement: Telegram and agent access remain bounded by the core

The core SHALL remain the only Telegram receiver and SHALL check actor and audience before home data is disclosed. Agents SHALL use only work-bound typed core tools; the core SHALL recheck their grant on every operation. Device actions SHALL require the requesting member's confirmation and uncertain outcomes SHALL not trigger a repeat.

<!-- pdac:cite id="BR-HOME-ACCESS" digest="sha256:a234962f02316f9e59f396493e0efc1b424c9c9f3ac1e689089873af13db6a3d" -->

#### Scenario: Repeated Telegram confirmation

- **WHEN** the same simulated Telegram confirmation is delivered twice
- **THEN** at most one Home Assistant action is sent
