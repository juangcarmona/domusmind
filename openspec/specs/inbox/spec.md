# Inbox Specification

<!-- pdac-scope: cited -->

## Purpose

Inbox stores household notes and assistant action requests and presents optional Plan create/update, Task, Reminder, Timeline Note and List Item add/update proposals for an authorized member's decision. A Reminder adds an offset to an existing Plan; a Timeline Note is a standalone dated family note. The household member remains responsible for every change to shared product state.

<!-- pdac:cite id="BC-INBOX" digest="sha256:e75951cc8332038fea3c1b298c6f2fd4b888372df61cb4846307b6a9bdd6c716" -->

<!-- pdac:cite id="TERM-INBOX-ITEM" digest="sha256:3703dc10e9944e9cd72a5bab91173cf0163282a2ecf845287bf280ca20657709" -->

<!-- pdac:cite id="TERM-INBOX-PROPOSAL" digest="sha256:20cdf02528ac5f953c4ca3d58c557dd4452fdbd006f788d655e8a2668c7b3f62" -->
<!-- pdac-drift ids="BC-INBOX, TERM-INBOX-ITEM, TERM-INBOX-PROPOSAL, FR-INBOX-CAPTURE, FR-INBOX-INTERPRET, FR-INBOX-REVIEW, LC-INBOX-PROPOSAL, BR-INBOX-REVIEW-AND-EXECUTION, CON-PRODUCT-CURRENT-SCOPE" summary="This whole specification describes Inbox as it is delivered today; the model has retired Inbox, and #439 removes the behaviour and this specification" -->

---

## Requirements

### Requirement: Capture household text

An authorized household member can capture a text note and retrieve the original text and its review status. Raw text is retained as household data and is visible only to authorized members of that household.

<!-- pdac:cite id="FR-INBOX-CAPTURE" digest="sha256:4e01d043c82aa66791a344e3b1110a3ec2f023db742c446288041d6998dcd5f7" -->

#### Scenario: Member captures a note

- GIVEN the member can access the household
- WHEN the member captures a text note
- THEN Inbox stores the original note for later review
- AND no Plan or Task is created by capture alone

### Requirement: Interpret notes and household Chat requests as proposals

Inbox SHALL support interpretation of captured notes and supported action requests from household Chats. It MAY suggest Plan create/update, Task, Reminder, Timeline Note and List Item add/update proposals. A private Chat request is not copied into Inbox. A Reminder proposal identifies an existing Plan and a positive offset. A Timeline Note proposal has a date and text. A List Item proposal identifies an active list the member may edit. Inbox distinguishes interpreted fields and unresolved details from the original note. Interpretation must not execute product behavior. The Inbox discloses which hosted or local target receives request text and authorized context, and identifies when fallback occurs.

<!-- pdac:cite id="FR-INBOX-INTERPRET" digest="sha256:82e3480e880a825076b2d234aaebdb739c1556be602fffe760fc84fe66182621" -->

<!-- pdac:cite id="QR-INBOX-PRIVATE-HOUSEHOLD-DATA" digest="sha256:c99869fcf965c6e4358a8b385e562ffe7a0e6e53eba33b6f2fe89c901c19f611" -->
<!-- pdac:cite id="BR-ASSISTANT-PROVIDER-FALLBACK" digest="sha256:2c98370c1a0aaaff6a236833daf18682088f617825e15cc6f789cf8718597ba9" -->
<!-- pdac:cite id="TERM-ASSISTANT-PROVIDER-TARGET" digest="sha256:e451a68c6cc7a820b44f778d51cae4247627c80ea31a0a3bc3e4b92af69829cd" -->

#### Scenario: Interpretation is unavailable

- GIVEN Inbox has stored a member's note
- WHEN the configured interpretation provider is unavailable
- THEN the note remains available
- AND no proposal is executed

### Requirement: Member decides each proposal

Each proposal is reviewed, refined, approved or rejected independently. Approval invokes the owning Calendar, Tasks or Lists behavior and still follows its authorization and validation rules. Rejection or leaving a proposal pending does not change household state.

If an approved action fails without applying its household change, the proposal SHALL return to Pending with its details retained and its failure reason visible. The member SHALL be able to correct it and explicitly approve it again. The product SHALL NOT retry the action automatically or execute an Applied proposal again.

<!-- pdac:cite id="FR-INBOX-REVIEW" digest="sha256:a6c92a4d2ea8b13eb21a9bbf7fd8e8abb07d250532d2fbc736ddd7c4c2757123" -->
<!-- pdac:cite id="LC-INBOX-PROPOSAL" digest="sha256:f80facee31e7c368cfc880494c1775b6a204ad77750288ef32805b3163719d4e" -->
<!-- pdac:cite id="SB-INBOX-RECOVER-UNAPPLIED-FAILURE" digest="sha256:cccf537ba20f99f2a0b58c2dff263b120b91de35651e9b6ad93d0555a1fcda04" -->
<!-- pdac:cite id="SB-INBOX-REAPPROVE-CORRECTED-PROPOSAL" digest="sha256:26c006da57cf9d23514b3a06ebff08941746cdeec1d2ca9e80ff328a9986c6d4" -->
<!-- pdac:cite id="SB-INBOX-APPLIED-PROPOSAL-CANNOT-EXECUTE-AGAIN" digest="sha256:e0e3703c7dc0753417138660db58cef6e641b8db44849542087351fbbe4e9afd" -->

<!-- pdac:cite id="BR-INBOX-REVIEW-AND-EXECUTION" digest="sha256:b0f9a8b3e92e4a4e3f60a358ddd8263bae3221eb878f29abbd027349d249c6ca" -->

#### Scenario: Member rejects a proposal

- GIVEN an Inbox item has a pending proposal
- WHEN the member rejects that proposal
- THEN the proposal remains visible as rejected
- AND the owning area is not invoked

#### Scenario: Member approves one proposal

- GIVEN an Inbox item has multiple pending proposals
- WHEN the member approves one valid proposal
- THEN the owning area applies only that proposal through its normal behavior
- AND other proposals remain pending until separately decided

#### Scenario: Member approves a Reminder proposal

- GIVEN a pending Reminder proposal identifies an existing Plan and a positive offset
- WHEN the member approves the proposal
- THEN Calendar adds that reminder offset to the selected Plan using its normal rules

#### Scenario: Member approves a Timeline Note proposal

- GIVEN a pending Timeline Note proposal has text and a date
- WHEN the member approves the proposal
- THEN Calendar stores a standalone dated family note
- AND the note appears in that date's household timeline


#### Scenario: Member approves a List Item addition

- GIVEN an Inbox item has a valid List Item addition proposal for an active list the member may edit
- WHEN the member approves the proposal
- THEN Lists adds the item through its normal behavior

#### Scenario: Member approves a List Item update

- GIVEN an Inbox item has a valid update proposal for an existing List Item the member may edit
- WHEN the member approves the proposal
- THEN Lists updates only the proposed fields through its normal behavior

#### Scenario: Failed unapplied action returns for correction

- GIVEN a proposal is Executing after explicit approval
- AND its owning-area action fails without applying the household change
- WHEN the failed attempt is reported
- THEN the proposal is Pending with its details retained
- AND the member sees the failure reason
- AND no automatic retry occurs

#### Scenario: Member approves a corrected proposal

- GIVEN a failed unapplied proposal is Pending
- AND an authorized member has corrected its details
- WHEN the member explicitly approves the corrected proposal
- THEN the proposal enters execution through its owning area
- AND the owning area checks its current authorization and validation rules

#### Scenario: Applied proposal cannot execute again

- GIVEN a proposal is Applied and linked to its successful result
- WHEN a member attempts to execute it again
- THEN the owning-area action is not invoked again
- AND the proposal remains Applied with its existing result
