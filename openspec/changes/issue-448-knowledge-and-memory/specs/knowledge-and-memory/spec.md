<!-- pdac-scope: cited -->

## ADDED Requirements

### Requirement: Search considers only the permitted scope

Knowledge search SHALL accept only a permitted-scope value that the knowledge module's scope resolver creates, and SHALL fix the permitted sources and exact versions before matching and ranking. Anything outside the scope SHALL NOT influence results, order, counts or excerpts. A request without a scope SHALL be refused and an empty scope SHALL return nothing. Vector search SHALL be exact over the permitted rows and SHALL be combined with full-text search. When meaning-based search cannot run, the result SHALL say so and SHALL NOT return text matches in its place. Every passage SHALL name its source, version and place.

<!-- pdac:cite id="BR-SEARCH-ONLY-WITHIN-SCOPE" digest="sha256:93ba05eda81713cd5c5aa2bad211b980c46a40da38ffe877fbfdbaab03ff7b2d" -->

<!-- pdac:cite id="BR-KNOWLEDGE-CLASSIFICATION" digest="sha256:2db6d4cc04c605d3a8e03bce9e17380bf184fd747df9a346f14c7e27e9617000" -->

#### Scenario: Hidden document does not shape results

- **WHEN** a synthetic document is outside the caller's permitted versions and matches the query better than every permitted passage
- **THEN** neither its text, its position, the result count nor any excerpt reflects it

#### Scenario: Scope cannot be forged

- **WHEN** code outside the knowledge module tries to create a permitted scope
- **THEN** it does not compile (the type has no public constructor) and an architecture test names the resolver as the only creator

#### Scenario: Meaning-based search unavailable

- **WHEN** the embedding model cannot answer
- **THEN** the result states that meaning-based search is unavailable and holds no passages

#### Scenario: Replaced version

- **WHEN** a document is replaced after a search started
- **THEN** the old version is not returned and the new one appears only when the scope names it

### Requirement: Memory entries carry ownership, lifetime, provenance and scope

Agent memory SHALL be stored by type (private note, session context, handoff, decision, result) with an owner, source, audience and end date on every entry. A private note SHALL be readable only by its owner. Decisions and results SHALL start as proposals and become accepted only as an exact version accepted by a person with authority. Memory SHALL authorize nothing and SHALL NOT hold household facts as current truth. Each entry that came from household information SHALL record the owning module, record and version it came from; on every read the module SHALL compare that source with the owning module's current version through its contract, and an entry whose source changed or was removed SHALL be marked to be checked again and SHALL NOT be returned as usable. Listing and direct reading of memory SHALL work without a model.

<!-- pdac:cite id="BR-MEMORY-IS-NOT-AUTHORITY" digest="sha256:f806318dae3f3cedab9b4a630d7a6b1c97445592c91c97c74e55848c21af6873" -->

<!-- pdac:cite id="FR-AGENT-MEMORY" digest="sha256:93148217f100bfb09e936cd2d4f4282840805045e50f981dee295dd4f0b4caba" -->

<!-- pdac:cite id="BR-REMEMBERED-FACTS" digest="sha256:11291ac486db895ce9539bbaca678e8510b54c83e3272069a90a3a746f12d8b3" -->

#### Scenario: Source corrected

- **WHEN** the household record a memory came from is corrected
- **THEN** the memory is marked to be checked again and is not used until it is

#### Scenario: Expired memory

- **WHEN** a memory passes its end date
- **THEN** reads treat it as absent and it is purged

#### Scenario: Decision stays a proposal

- **WHEN** a recipient acknowledges a result
- **THEN** the result is still a proposal until an authorized person accepts that exact version

### Requirement: Handoffs are complete, exact and finite

A handoff SHALL list the exact entries it needs, be addressed to a named recipient and be sealed. Opening it SHALL deliver every listed entry by identifier, never a selection of similar passages, and none of the sender's private notes: a private note SHALL NOT be listed in a handoff, and a sender who wants to pass the thought on records it again as session context. If a listed entry expired, was withdrawn or cannot be read by the recipient, the handoff SHALL be reported as incomplete and the unreadable entries SHALL NOT be shown. Receiving a handoff SHALL NOT approve its proposals or perform its pending work. A corrected handoff SHALL be a new version that must be received again.

<!-- pdac:cite id="UC-CONTINUE-AGENT-WORK" digest="sha256:c4be8a37f14a678ee37e5d046a9303b8a85880710d8240915ebcea017d604402" -->

#### Scenario: Two sessions exchange a handoff

- **WHEN** a session with one model seals a handoff for a session with another model and the recipient opens it
- **THEN** the recipient receives every listed entry and none of the sender's other private notes

#### Scenario: Expired entry

- **WHEN** a listed entry has expired when the handoff is opened
- **THEN** the handoff is reported incomplete

#### Scenario: Acknowledgement is not approval

- **WHEN** the recipient acknowledges a handoff that holds a proposal and pending work
- **THEN** the proposal stays unapproved and the work stays unperformed

### Requirement: Removals stay in effect after rebuild and restore

The core SHALL keep one removal ledger in its own database, apart from the core database. A ledger record SHALL name what was removed and never its content, and SHALL grant no access. The knowledge module SHALL reconcile against the ledger at start, after a restore and after an index rebuild, purging or blocking every named source and the passages, summaries and memory derived from it. Knowledge reads SHALL stay closed until the latest record has been applied, and SHALL stay closed with an operator report if the ledger cannot be read. A permanently retired source SHALL NOT be publishable again, even before it was first published.

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->

<!-- pdac:cite id="QR-PLATFORM-RECOVERY" digest="sha256:71c71b3216c6f51bfeb8a98b26119192a4eb4cd04b648b0ca9f478658ddbc943" -->

#### Scenario: Older database restored

- **WHEN** a synthetic source is removed, then the knowledge schema is replaced by a copy taken before the removal and the module starts
- **THEN** the source and everything derived from it stay denied and reads open only after reconciliation

#### Scenario: Ledger unreadable

- **WHEN** the ledger database cannot be read
- **THEN** knowledge reads are refused and the operator is told

#### Scenario: Index rebuilt

- **WHEN** all passages are deleted and re-indexed from current sources
- **THEN** a withdrawn, expired or retired source is not re-indexed

### Requirement: Extraction is bounded background work

Text extraction SHALL run as background work, one document at a time, with a time limit; a document that exceeds it SHALL fail visibly and SHALL NOT block the next one. Replacing a document version SHALL replace its passages in the transaction that records the version. Household document text and questions about it SHALL use a local model only.

<!-- pdac:cite id="BR-HOUSEHOLD-CONTENT-PROCESSING" digest="sha256:e4b8dd259463b3e22d475fca4b3b6b6fb073cf02ae90750278a31a6082ceca65" -->

#### Scenario: Slow document

- **WHEN** extraction of a synthetic document exceeds the limit
- **THEN** that work fails with a retryable outcome and the next queued document is processed
