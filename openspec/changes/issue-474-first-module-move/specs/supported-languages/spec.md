<!-- pdac-scope: cited -->

## ADDED Requirements

### Requirement: Supported languages

The product SHALL expose the list of active supported languages without authentication, ordered by sort order, each with its code, culture, English and native display names, default flag and sort order. A language that is not active SHALL NOT appear. The household primary language SHALL be accepted only when it is an active supported language. The list, its path and its response shape SHALL NOT change when the capability moves into its own module.

<!-- pdac:cite id="FR-FAMILY-HOUSEHOLD-SETTINGS" digest="sha256:94e07897d583f80a43204e30bc80e09a1b30ded8bfd6e2530511fcf59a53f55f" -->

<!-- pdac:cite id="UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS" digest="sha256:02bcf9e53ed209f8dc97caaeed5cfcf48df10325ce8c2bf2fe0cc678ad750ee1" -->

#### Scenario: Anonymous visitor lists languages

- **WHEN** an unauthenticated client requests `GET /api/languages`
- **THEN** the response is 200 with the active languages ordered by sort order

#### Scenario: Inactive language is hidden

- **WHEN** a language is marked inactive
- **THEN** it is absent from the list and cannot be set as a household primary language

#### Scenario: Data survives the move into the module schema

- **WHEN** the Languages migration runs on a database that already holds supported languages
- **THEN** every row is present in schema `languages` and none remains in `public`, and the Down migration restores them
