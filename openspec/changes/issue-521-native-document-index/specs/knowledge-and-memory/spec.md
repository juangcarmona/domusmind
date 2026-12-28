<!-- pdac-scope: cited -->

## ADDED Requirements

### Requirement: Index the current admitted household PDF revision

<!-- pdac:cite id="BR-SEARCH-ONLY-WITHIN-SCOPE" digest="sha256:93ba05eda81713cd5c5aa2bad211b980c46a40da38ffe877fbfdbaab03ff7b2d" -->

DomusMind SHALL index a current household PDF revision admitted by Documents. The owning module SHALL determine which exact revisions the caller may read. Retrieval SHALL return the source, revision and page of each passage. The worker SHALL use durable claims that are separate from agent work.

#### Scenario: An admitted PDF becomes searchable

- **GIVEN** a member saves an admitted household PDF with extractable text
- **WHEN** the worker completes extraction and the member searches for the text
- **THEN** the result cites the current PDF revision and its page

#### Scenario: A reader cannot retrieve an ungranted PDF

- **GIVEN** the native index contains a document whose audience excludes the caller
- **WHEN** the caller searches for an exact phrase from the document
- **THEN** the search returns no passage from that document

#### Scenario: Rebuilding respects permanent removal

- **GIVEN** a document was deleted and its removal was recorded
- **WHEN** the operator rebuilds the native index
- **THEN** the worker may re-index other current admissions and never returns passages from the deleted source
