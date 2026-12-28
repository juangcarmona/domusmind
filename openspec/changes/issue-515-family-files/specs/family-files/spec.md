## ADDED Requirements

<!-- pdac-scope: cited -->
<!-- pdac:cite id="BC-HOUSEHOLD-DOCUMENTS" digest="sha256:395583149e6ee3081b35d7b479f34b58a50a848823531323797a78651c3324b6" -->

### Requirement: Configured family files root

The deployment MUST be able to configure a family-files root. DomusMind MUST create `common`, `input`, `output` and `users` only when the configured root is available and contains its deployment marker. Internal databases and application keys retain their own storage.

#### Scenario: The expected filesystem is available

- **GIVEN** a configured private filesystem root with its deployment marker
- **WHEN** DomusMind reconciles family files
- **THEN** the four directories exist directly under the root
- **AND** managed PDFs use paths derived from their existing identifiers under `common`

#### Scenario: The marker is missing

- **GIVEN** a configured path without its deployment marker
- **WHEN** DomusMind starts or attempts file operations
- **THEN** it creates no family-files directories at that path
- **AND** it reports managed file storage as unavailable

#### Scenario: A manager checks family storage

- **GIVEN** family file storage is configured
- **WHEN** a household manager opens Household settings
- **THEN** the app shows the configured host path and its availability
- **AND** an ordinary member cannot read the host path

#### Scenario: A manager changes the storage folder

- **GIVEN** the family files are available and the requested destination is an empty folder directly beneath the configured mount, or the mount root
- **WHEN** a household manager saves the new folder in Household settings
- **THEN** DomusMind moves `common`, `input`, `output` and `users` without overwriting existing entries
- **AND** document IDs and links still open the same files at the new location
- **AND** restarting after an interruption resumes the move before file operations are made available

### Requirement: Personal directories follow the member name

DomusMind MUST correlate personal directories by stable member identity. It MUST reconcile changes to the committed display name without overwriting another directory.

#### Scenario: Rename with existing content

- **GIVEN** a household member with a personal directory and existing files
- **WHEN** the display name changes and the next reconciliation runs
- **THEN** the directory uses the new name and the same member identity
- **AND** its existing files remain available at the new location

#### Scenario: Interrupted directory move

- **GIVEN** a personal directory was left under an intermediate name carrying its member identity
- **WHEN** reconciliation runs again
- **THEN** it moves that directory to the current name and preserves its files
