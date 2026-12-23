# Document description

<!-- pdac-scope: cited -->

## ADDED Requirements

### Requirement: Describe a committed document revision

The system SHALL generate a revision-bound description in a durable background job and enforce the current document policy. Current document administrators MAY correct it; retries SHALL preserve their corrections. Original retrieval and indexed evidence SHALL remain independent of description generation.

<!-- pdac:cite id="CON-PRODUCT-CURRENT-SCOPE" digest="sha256:df23ed5a94e78cb1a8e47fe970fdd768746efb4dc05a46cb4bf00c33533574be" -->

#### Scenario: An administrator corrects the description during generation

- **GIVEN** the original is available and a synopsis job is running
- **WHEN** a current document administrator saves a revision-checked correction
- **THEN** a late model response does not overwrite that correction

#### Scenario: The file or permitted audience changes

- **GIVEN** inference received an admitted current file
- **WHEN** the file is replaced, its policy narrows or the document is deleted before publication
- **THEN** the earlier result is discarded and no prior description is exposed as current
