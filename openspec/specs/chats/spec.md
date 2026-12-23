# Chats Specification

<!-- pdac-scope: cited -->

## Purpose

This specification covers web Chats; the separate [Telegram specification](../telegram/spec.md) governs external group invocations and publications. Web Chats lets household members coordinate in persistent household or participant-scoped private conversations. Members may explicitly address `@dm` to ask questions grounded in information available to them or stage supported Plan and List Item changes as Inbox proposals for explicit review.

<!-- pdac:cite id="BC-CHATS" digest="sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19" -->
<!-- pdac:cite id="TERM-CHAT-THREAD" digest="sha256:2202944c0ede90363e4e2c091c408d3e0d8229e748bb56939d47579ac5f46318" -->
<!-- pdac:cite id="TERM-CHAT-MESSAGE" digest="sha256:38f6565f9927a43bcd3c6da52be95191a64d5421fdaecd8429c2e9eaacadda4c" -->
<!-- pdac:cite id="TERM-ASSISTANT-RESPONSE" digest="sha256:8db4bfbdfe4527ccf64f2b791163fd563787dac8d098766655eba3f8816d13a7" -->
<!-- pdac:cite id="TERM-ASSISTANT-PROVIDER-TARGET" digest="sha256:e451a68c6cc7a820b44f778d51cae4247627c80ea31a0a3bc3e4b92af69829cd" -->
<!-- pdac-drift ids="BC-CHATS, TERM-CHAT-THREAD, TERM-CHAT-MESSAGE, TERM-ASSISTANT-RESPONSE" summary="Purpose describes shared conversations between members and an optional `@dm` assistant; the model makes each thread a private conversation between one member and the agents (#439)" -->

## Requirements

### Requirement: Create and use conversation threads

An authorized household member SHALL be able to create a household conversation or a private group with selected household members. The creator SHALL be included as a participant. Members SHALL be able to list only their own threads, read their messages, and post messages. A member outside a private group SHALL receive no thread metadata or message content.

<!-- pdac:cite id="FR-CHAT-MANAGE-THREADS" digest="sha256:059bf489e279d4155fa67822e9b92b16d0fa2d975ce96f80b94c6822d430ba35" -->
<!-- pdac:cite id="BR-CHAT-MEMBER-ACCESS" digest="sha256:df8c2e1717f2b8bfff34d56dd17fd6457390a5a94149635661183c6d2103cfae" -->
<!-- pdac:cite id="UC-CHAT-USE-CONVERSATIONS" digest="sha256:12e1a2b26668e20638db0d364e57ee0c210b5a26c23c99bab55fcbdd7e51f2c2" -->
<!-- pdac:cite id="QR-CHAT-PRIVATE-CONTENT" digest="sha256:5edf8e45690acc32381890ef05c78bb36a1b32441fec357922108dd477635c85" -->
<!-- pdac-drift ids="FR-CHAT-MANAGE-THREADS, BR-CHAT-MEMBER-ACCESS, UC-CHAT-USE-CONVERSATIONS, QR-CHAT-PRIVATE-CONTENT" summary="Spec has household conversations and private groups; the model has only one member's own threads, which household managers can read when the member is a child (#439)" -->

#### Scenario: A member creates a household conversation

- GIVEN an authenticated member can access a household
- WHEN the member creates a household conversation
- THEN the creator and household members can find the conversation
- AND participants can exchange persistent messages

#### Scenario: A nonparticipant requests a private conversation

- GIVEN a private group contains the current member and selected household members
- WHEN another household member requests its messages
- THEN the API denies access without returning conversation content

### Requirement: Invoke the assistant explicitly

Chats SHALL invoke the assistant only when a member message begins with an explicit `@dm` mention and answer from information available to the invoking member. A supported Plan or List Item create/update request in a household thread MAY produce an unreviewed Inbox proposal after required details are known. The assistant SHALL NOT invoke domain commands; each proposal needs explicit Inbox approval. Private-thread requests are not copied into Inbox. Responses identify the provider target and any fallback.

<!-- pdac:cite id="FR-CHAT-ASK-ASSISTANT" digest="sha256:efe823ebbcd4108fc6dd783f61f9833c0400645f6736c59e2756a8ffd08b659d" -->
<!-- pdac:cite id="BR-CHAT-ASSISTANT-READ-ONLY" digest="sha256:448795bb447986548ba1c0cf9e9aa432ab4a1779885f831273a34b8b64e1a3b6" -->
<!-- pdac:cite id="UC-CHAT-ASK-ASSISTANT" digest="sha256:e66df42eb85e087fea2b76508e54a34508dd8ac39bbefc902e9d03a6a7faf19d" -->
<!-- pdac:cite id="TERM-INBOX-PROPOSAL" digest="sha256:20cdf02528ac5f953c4ca3d58c557dd4452fdbd006f788d655e8a2668c7b3f62" -->
<!-- pdac-drift ids="FR-CHAT-ASK-ASSISTANT, UC-CHAT-ASK-ASSISTANT, BR-FAMILY-ACTION-CONFIRMATION, BR-CHAT-ASSISTANT-READ-ONLY, TERM-INBOX-PROPOSAL" summary="Spec needs `@dm`, stages Inbox proposals and never changes records; in the model every message is for the agents, small reversible changes apply at once with Undo and a Plan is confirmed once (#439)" -->

#### Scenario: A member posts an ordinary message

- GIVEN a member is in a conversation
- WHEN the member posts a message without a leading `@dm`
- THEN the message is stored
- AND the assistant does not respond

#### Scenario: A member asks a household question

- GIVEN a member is in a conversation and the configured assistant is available
- WHEN the member posts a question beginning with `@dm`
- THEN Chats stores the member message and an assistant response in the same thread
- AND the response refers only to authorized household information

#### Scenario: A member asks for a supported household change

- GIVEN a member addresses `@dm` in a household thread with a request to create or update a Plan or List Item
- WHEN the required details are available
- THEN Chats creates an unreviewed Inbox proposal
- AND no Plan or List Item changes until an authorized member approves it in Inbox

#### Scenario: The assistant clarifies an incomplete request

- GIVEN a member requests a Plan or List Item change with required details missing
- WHEN the member addresses `@dm` in a household thread
- THEN the assistant asks a focused clarification
- AND no Inbox proposal is created until required details are known

#### Scenario: A member asks for a private-thread change

- GIVEN a member addresses `@dm` in a private thread with a request to change household data
- WHEN the assistant responds
- THEN the assistant directs the member to capture the request in Inbox
- AND Chats does not copy private thread content into Inbox

#### Scenario: The configured assistant provider is external

- GIVEN the selected assistant provider is outside the deployment
- WHEN the member opens Chats
- THEN the surface identifies that assistant questions and their household context are sent to that provider



### Requirement: Configure provider targets and disclose routing

The household manager SHALL be able to configure and order one to three hosted or local assistant targets. Credentials SHALL remain secret. The product SHALL disclose what text and authorized context each target receives and identify which target handled a request and whether fallback occurred. Fallback SHALL be limited to retryable provider availability or capability failures.

<!-- pdac:cite id="FR-ASSISTANT-CONFIGURE-PROVIDERS" digest="sha256:cbc68a46b1c8cdec569c82e15ae1ae4de01a615795e09a8f543c24e2ad215d99" -->
<!-- pdac:cite id="UC-ASSISTANT-CONFIGURE-PROVIDERS" digest="sha256:4368dc7f90d60dfc87ce6d3313e2865ec897854ece9e4cbc1f064356c53a4820" -->
<!-- pdac:cite id="BR-ASSISTANT-PROVIDER-FALLBACK" digest="sha256:2c98370c1a0aaaff6a236833daf18682088f617825e15cc6f789cf8718597ba9" -->
<!-- pdac:cite id="QR-ASSISTANT-PROVIDER-PRIVACY" digest="sha256:53c54e57872a7a64589fc061ad86f73f462ff8e234652657ed0b76d068c86b1d" -->

#### Scenario: The primary provider is unavailable

- GIVEN the household has an ordered primary and secondary provider target
- WHEN the primary target times out for an assistant request
- THEN the next eligible target may handle the request
- AND the response identifies the target used and that fallback occurred

#### Scenario: The assistant returns a valid clarification

- GIVEN a request is missing required details
- WHEN the assistant asks a clarification question
- THEN the request is not sent to a fallback target

#### Scenario: A member inspects provider data use

- GIVEN the household has hosted or local provider targets configured
- WHEN a member views the assistant's provider information
- THEN the member can see what request text and household context those targets receive
- AND saved credentials are not exposed
