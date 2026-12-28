<!-- pdac-scope: cited -->

## ADDED Requirements

### Requirement: Observe nodes with source and age

The product SHALL show, for each node, what was observed, its source and age, and what is only configured. A node with no recent observation SHALL be shown as unknown with the time of its last observation, never as healthy. A configured node that was never observed SHALL be shown as configured, not as running. A node that is often offline SHALL be shown as last seen, not as failed. A reading SHALL be issued only when both the operator's grant in the core and the node's own local policy allow it; a read the core does not allow SHALL NOT contact the node.

<!-- pdac:cite id="FR-NODE-OBSERVATIONS" digest="sha256:afba9caeea95b0eb38fadd41e6fb163fe599795b0bc6351304e1964f89db2b43" -->

<!-- pdac:cite id="UC-INSPECT-PLATFORM-NODES" digest="sha256:0080d30223dc6cff32793be97d70e59e4ec2d4434ed71b541b1ff93ac8d9715c" -->

#### Scenario: Node stops reporting

- **WHEN** a node has not reported within its freshness window
- **THEN** its state is unknown and keeps the time of the last observation

#### Scenario: Configured node never observed

- **WHEN** a node is registered but has never returned a reading
- **THEN** it is shown as configured, not as running

#### Scenario: Reading not granted

- **WHEN** an agent without a grant asks about a node
- **THEN** no request is queued and the node is not contacted

#### Scenario: Node policy refuses a reading

- **WHEN** the core grants a reading that the node's local policy does not list
- **THEN** the node refuses it, reports the refusal with the policy version and hash, and the product shows it as refused

### Requirement: Changes only by listed actions after one confirmation

Only the operator's own agents SHALL create a request that changes a node, and only for an action in the closed action list, after the operator confirmed that exact change once. Anyone else asking to change a node SHALL be told the product can only observe. An action SHALL carry an idempotency key and run at most once. After an action the result SHALL say what the machine reports; when the outcome cannot be confirmed it SHALL be reported as unknown and SHALL NOT be retried. Model text SHALL NOT supply commands, paths or arguments outside the list.

<!-- pdac:cite id="BR-MACHINE-CHANGES" digest="sha256:6539b699e0f505e07a405174d6de0f73c2dc824b04471c9429d3a66595119252" -->

#### Scenario: Operator confirms a restart

- **WHEN** the operator's own agent proposes restarting a listed service and the operator confirms it once
- **THEN** one request is queued, the node runs it once and the result reports the unit state the machine shows afterwards

#### Scenario: Family member asks for a restart

- **WHEN** a request to change a node comes from anyone other than the operator's own agent
- **THEN** it is refused and no request is queued

#### Scenario: Action outside the list

- **WHEN** a request names an action, unit or argument that the closed list or the node policy does not contain
- **THEN** the node refuses it and runs nothing

#### Scenario: Outcome cannot be confirmed

- **WHEN** the node cannot confirm the state after an action
- **THEN** the result is unknown and the action is not repeated

### Requirement: Configured is not authorized

For each node and operation the product SHALL keep configured, enabled, authorized and verified as separate facts. An operation that was not reviewed, or whose definition changed since review, SHALL be refused until reviewed again. Revoking a grant or disabling a node SHALL take effect before the next request is claimed. Observing a node SHALL NOT give permission to change it.

<!-- pdac:cite id="BR-CONFIGURED-IS-NOT-AUTHORIZED" digest="sha256:41526ec53a90ed9cfe1da24249f24e8c46a793bc39bb07f6113e62a37402c60a" -->

#### Scenario: Catalogue entry changes after review

- **WHEN** the definition of a reading or action changes after the operator reviewed it
- **THEN** requests for it are refused until the operator reviews it again

#### Scenario: Grant revoked while a request waits

- **WHEN** the operator revokes a grant and a request for it is still queued
- **THEN** the node cannot claim that request

#### Scenario: Read-only grant

- **WHEN** a node has a grant to read service state but none to restart it
- **THEN** a restart request is refused

### Requirement: Node identity and outbound-only connection

Each node SHALL hold its own certificate and key and SHALL call the core outbound over mutual TLS; it SHALL open no inbound port. The core SHALL know a machine only by its node name and certificate, and SHALL NOT receive or store an address or inventory. A certificate that is unknown, revoked or bound to a different node SHALL be refused before any request is shown. When the core is unreachable the node SHALL wait and retry.

<!-- pdac:cite id="FR-NODE-OBSERVATIONS" digest="sha256:afba9caeea95b0eb38fadd41e6fb163fe599795b0bc6351304e1964f89db2b43" -->

#### Scenario: Unknown certificate

- **WHEN** a client presents a certificate that is not enrolled
- **THEN** the core refuses the connection and queues nothing for it

#### Scenario: Enrolment token is single use

- **WHEN** an enrolment token has been used or has expired
- **THEN** a second enrolment with it is refused

#### Scenario: Core unreachable

- **WHEN** the node cannot reach the core
- **THEN** it retries with backoff and listens on no port

### Requirement: Operating records hold no family content or secrets

The node's logs and metrics SHALL identify the node, release and request, and SHALL NOT contain credentials, addresses, policy contents or family text. Logs SHALL be structured and readable by Loki; metrics SHALL be in Prometheus text format and written without a listening port.

<!-- pdac:cite id="QR-PLATFORM-TELEMETRY-PRIVACY" digest="sha256:739264a0b1fb8be8fc991039276ce7b0f25a9c5cb2651c66f068c3eb07ed0338" -->

#### Scenario: Marked text through a request

- **WHEN** a request carries marked synthetic text in a field and the node handles and refuses it
- **THEN** no log line and no metric contains the marked text
