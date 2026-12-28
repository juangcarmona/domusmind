<!-- pdac-scope: cited -->

## ADDED Requirements

### Requirement: Each member has one Notices thread written by agents

Chats SHALL keep at most one Notices thread for each household member, created by DomusMind the first time an agent result is published to that member. The member SHALL be its only participant, so nobody else can list or read it. An agent SHALL write a result into it as a message that names the agent and answers no member message. Writing the same delivery key again SHALL store nothing more. A member SHALL NOT create a Notices thread, and a thread a member creates still needs at least two members.

<!-- pdac:cite id="TERM-NOTICES-THREAD" digest="sha256:1531980986198030cbda41959514e90b6f798c9156bd27f997e15ddaf6187030" -->
<!-- pdac:cite id="TERM-CHAT-THREAD" digest="sha256:9954626c74011f96b4129073b401a4b0cc83f95b66c2b8eddae9bd6b31434fce" -->
<!-- pdac:cite id="TERM-ASSISTANT-RESPONSE" digest="sha256:260d7b76f983b758021a5159b367a63db057b994c5e3f31be456888cdd5319fa" -->
<!-- pdac:cite id="BR-CHAT-MEMBER-ACCESS" digest="sha256:df8c2e1717f2b8bfff34d56dd17fd6457390a5a94149635661183c6d2103cfae" -->

#### Scenario: First notice creates the thread

- **WHEN** an agent publishes a result to a member who has no Notices thread
- **THEN** the thread is created with that member as its only participant and the message names the agent

#### Scenario: A repeated delivery key

- **WHEN** the same notice is published twice
- **THEN** one message is stored

#### Scenario: Another member

- **WHEN** another member lists threads or reads that thread
- **THEN** it is not returned

#### Scenario: Recipient is not a member

- **WHEN** an agent publishes to a person who is not a signed-in member of the household
- **THEN** nothing is stored
