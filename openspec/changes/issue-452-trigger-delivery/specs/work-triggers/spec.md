<!-- pdac-scope: cited -->

## ADDED Requirements

### Requirement: The result of an operator-only job reaches only the member who created the trigger

A published result of an operator-only job SHALL be delivered only to the member who created the trigger, in that member's Notices thread, written by the agent that ran the job. It SHALL NOT be delivered to another operator, another member, the family group or a Telegram conversation. A later owner of the trigger and the person who publishes SHALL NOT change the recipient. If the creator is no longer a household member, the delivery SHALL fail and reach nobody else.

<!-- pdac:cite id="BR-TRIGGER-IS-NOT-PUBLICATION" digest="sha256:d7a4bcf25e48bd66612f2a9be8792ece17af7be6da1280416325ef25bf1eae40" -->
<!-- pdac:cite id="TERM-NOTICES-THREAD" digest="sha256:1531980986198030cbda41959514e90b6f798c9156bd27f997e15ddaf6187030" -->

#### Scenario: Another operator publishes

- **GIVEN** a member created a trigger and its publication grant is set
- **WHEN** the other operator publishes the occurrence
- **THEN** the result appears in the creator's Notices thread, signed by the agent, and nowhere else

#### Scenario: Ownership moved

- **GIVEN** the trigger was transferred to another member
- **WHEN** an occurrence is published
- **THEN** the result still goes to the member who created the trigger

#### Scenario: The creator left the household

- **WHEN** an occurrence is published and its creator is no longer a household member
- **THEN** the delivery fails with a recipient cause and no other member receives the result

#### Scenario: Publishing twice

- **WHEN** the same occurrence is published twice
- **THEN** exactly one notice is stored

#### Scenario: Telegram

- **WHEN** an operator-only result is published
- **THEN** nothing is sent to Telegram, and the publication path accepts a Telegram channel later without a change to the use case
