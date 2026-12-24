<!-- pdac-scope: cited -->

## ADDED Requirements

### Requirement: Household request answered through the platform

The platform SHALL queue a household member's request to the agents in the core's database, let the agents host claim it through the core's API, answer it with a model reached only through the core, and return the answer to the member. The core SHALL NOT call the agents host, and the agents host SHALL NOT call a model or a database of the core directly. The outcome SHALL state which model endpoint answered and whether it was a stub or a real model.

<!-- pdac:cite id="UC-CHAT-ASK-ASSISTANT" digest="sha256:e66df42eb85e087fea2b76508e54a34508dd8ac39bbefc902e9d03a6a7faf19d" -->

<!-- pdac:cite id="BR-HOUSEHOLD-CONTENT-PROCESSING" digest="sha256:e4b8dd259463b3e22d475fca4b3b6b6fb073cf02ae90750278a31a6082ceca65" -->

#### Scenario: Request answered by the stub

- **WHEN** a signed-in member posts a request and the agents host and the stub are running
- **THEN** the request ends `completed`, the answer is present and `answeredBy.kind` is `stub`

#### Scenario: Request answered by a real model

- **WHEN** the configured endpoint is a real model endpoint
- **THEN** the request ends `completed` and `answeredBy.kind` is `real`

#### Scenario: The host cannot choose who answered

- **WHEN** the agents host reports `real` after the core's own record shows a stub answered
- **THEN** the member sees `answeredBy.kind` `stub`, because the core derives it from its record of the model calls

#### Scenario: Another member cannot read the request

- **WHEN** a different member asks for the request
- **THEN** the response is not found

### Requirement: Claimed work is a lease

An agent work item SHALL be claimed by at most one holder at a time through a lease with a generation. The holder SHALL renew the lease while it works. An expired lease SHALL return the item to the queue while attempts remain, and a call carrying an older generation SHALL be refused. A claimed item SHALL carry no authority beyond its own item: every call SHALL be checked against the item as stored.

<!-- pdac:cite id="BR-AGENT-WORK-IS-GRANTED" digest="sha256:b8a02fc348511bdf54d1358af7636458854d799f8a0d9dea7c51d858e058d698" -->

#### Scenario: Two hosts claim at once

- **WHEN** two claimers ask for work while one item is queued
- **THEN** exactly one receives it

#### Scenario: Lease expires

- **WHEN** the holder stops renewing
- **THEN** the item becomes claimable again with a higher generation and the first holder's complete call is refused

#### Scenario: Idle host is woken

- **WHEN** the host is waiting on a long poll and a request is queued
- **THEN** the host receives it within one second

### Requirement: Failure is visible and bounded

When the model endpoint cannot answer, no allowed endpoint exists, the lease is lost or the agents host does not claim the item before its deadline, the request SHALL end in a named final state within its deadline, SHALL change nothing else, and SHALL show its outcome code to the member.

<!-- pdac:cite id="UC-CHAT-ASK-ASSISTANT" digest="sha256:e66df42eb85e087fea2b76508e54a34508dd8ac39bbefc902e9d03a6a7faf19d" -->

#### Scenario: Model gateway is down

- **WHEN** the upstream model endpoint refuses connections
- **THEN** the request ends `failed` with `model_unavailable` before its deadline

#### Scenario: Agents host is down

- **WHEN** no host claims the item before its deadline
- **THEN** the request ends `expired` with `agents_unavailable`

#### Scenario: No endpoint may answer

- **WHEN** no configured endpoint is allowed for the call
- **THEN** the call is refused with `no_allowed_endpoint` and no other provider is tried

### Requirement: Telemetry carries no household content

Request text, answers and prompts SHALL NOT appear in logs, traces, metrics, the call records or the agents database.

<!-- pdac:cite id="BR-HOUSEHOLD-CONTENT-PROCESSING" digest="sha256:e4b8dd259463b3e22d475fca4b3b6b6fb073cf02ae90750278a31a6082ceca65" -->

#### Scenario: Marker text

- **WHEN** a request contains a unique marker string
- **THEN** the marker appears nowhere in captured telemetry, `models.model_calls` or the agents database
