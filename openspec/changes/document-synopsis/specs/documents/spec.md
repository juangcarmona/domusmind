# Document description

<!-- pdac-scope: cited -->

## ADDED Requirements

### Requirement: Describe a committed document revision

The system SHALL generate a revision-bound description in a durable background job and enforce the current document policy. Current document administrators MAY correct it; retries SHALL preserve their corrections. Original retrieval and indexed evidence SHALL remain independent of description generation.

<!-- pdac:cite id="CON-PRODUCT-CURRENT-SCOPE" digest="sha256:ccb930a3bc6bba4de9538ab5d46424c5c2b8941982f57230df2aebff4b4dae4e" -->

#### Scenario: An administrator corrects the description during generation

- **GIVEN** the original is available and a synopsis job is running
- **WHEN** a current document administrator saves a revision-checked correction
- **THEN** a late model response does not overwrite that correction

#### Scenario: The file or permitted audience changes

- **GIVEN** inference received an admitted current file
- **WHEN** the file is replaced, its policy narrows or the document is deleted before publication
- **THEN** the earlier result is discarded and no prior description is exposed as current
