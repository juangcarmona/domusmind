<!-- pdac-scope: cited -->

## ADDED Requirements

### Requirement: The core derives who is acting on every agent call

The core SHALL issue a short-lived work token that names a work item and its lease generation, and on every agent call SHALL look the item up again and derive the agent, the member it acts for, the grant, the allowed tools and the remaining budget from its own records. Nothing the agents host sends SHALL widen that principal. A call SHALL be refused when the lease expired or its generation changed, when the work was cancelled, or when the grant was revoked. A tool that is not granted to the agent SHALL be refused. Memory, skills, configuration, an animal name and another agent's message SHALL grant nothing. Agent endpoints SHALL be reachable only by the agent principal, and web endpoints SHALL refuse a work token.

<!-- pdac:cite id="BR-AGENT-WORK-IS-GRANTED" digest="sha256:b8a02fc348511bdf54d1358af7636458854d799f8a0d9dea7c51d858e058d698" -->

#### Scenario: Expired lease

- **WHEN** a run calls a tool after its lease expired, with a token whose generation still matches
- **THEN** the core refuses the call and the host stops the run without completing it

#### Scenario: Name does not select authority

- **WHEN** a request names Beaver but the stored item names Owl, or a host sends another member in a header
- **THEN** the core uses the stored agent and member and ignores what was sent

#### Scenario: Tool not granted

- **WHEN** Owl calls `search_knowledge`, which is granted only to Beaver
- **THEN** the call is refused and the refusal does not say whether the tool exists

#### Scenario: Revoked before the next read

- **WHEN** the grant behind a run ends while the run is working
- **THEN** the next read is refused and no unfinished result is shown

### Requirement: Owl delegates admitted work and returns one attributed answer

Owl SHALL be able to delegate part of an admitted family request to a specialist, Beaver in this first collaboration, as a child of the same work item. The specialist SHALL check the same permission for the same requester and audience. The result SHALL record who did each part and SHALL be shown as Owl's single answer. When a part failed or was refused, the answer SHALL say which part is missing and SHALL mention a refusal only when that does not reveal that something exists. A specialist SHALL NOT delegate further.

<!-- pdac:cite id="FR-AGENT-COLLABORATION" digest="sha256:614ab0959bba2acf03243318988ae4db8b1b5c08ac9aa2afabc1ae57cd01fc11" -->

<!-- pdac:cite id="BR-OWL-SPEAKS" digest="sha256:674b5628a71081f219fca83bb4d0601807830696c799ece5c85907d5c2982af8" -->

<!-- pdac:cite id="UC-ASK-WHAT-THE-FAMILY-KNOWS" digest="sha256:877fbfd4ac011bd2bfae2f66a10469698da264f938c567879ff27a7d72c5735a" -->

#### Scenario: Two parts, one answer

- **WHEN** a member asks a question that Owl splits into two delegated parts
- **THEN** the member gets one answer from Owl, and asked who worked on it, the contributions name each agent and what it did

#### Scenario: One part fails

- **WHEN** one specialist fails
- **THEN** the answer says which part is missing and does not present itself as complete

#### Scenario: Hidden material stays hidden

- **WHEN** Beaver finds nothing the requester may read, because the matching paper is private to someone else
- **THEN** Owl says that nothing was found in what it can read and does not say that anything was withheld

### Requirement: One shared budget, cancellation and no duplicate effect

All parts of a request SHALL share one limit of model calls, tokens and children, and SHALL stop when the request is cancelled or its deadline passes. No specialist SHALL start new work and no partial result SHALL be shown as complete after cancellation. The same delegation or the same request arriving twice SHALL create its child work once, and any household change SHALL happen once.

<!-- pdac:cite id="FR-AGENT-COLLABORATION" digest="sha256:614ab0959bba2acf03243318988ae4db8b1b5c08ac9aa2afabc1ae57cd01fc11" -->

<!-- pdac:cite id="BR-AGENT-WORK-IS-GRANTED" digest="sha256:b8a02fc348511bdf54d1358af7636458854d799f8a0d9dea7c51d858e058d698" -->

#### Scenario: Concurrent children cannot overspend

- **WHEN** two children of one request spend the last model call at the same time
- **THEN** exactly one call is admitted and the other is refused

#### Scenario: Cancel stops every part

- **WHEN** the person cancels while a specialist is running
- **THEN** the specialist's next call is refused, no new child starts and no answer is shown

#### Scenario: Retried delegation

- **WHEN** the host sends the same delegation twice with the same key, after an uncertain delivery
- **THEN** one child exists and both calls return it

### Requirement: Model calls go only through the core and document runs stay local

Every model call of every part SHALL go through the core. The core SHALL decide before the first call of a request whether it may use a hosted model, and SHALL allow only local endpoints when the agent may use any document tool or search, or when the request or loaded history holds document content. Children inherit the decision and can only tighten it. If no allowed endpoint can answer, the call SHALL be refused and the product SHALL NOT use another provider. Each call SHALL be charged to the request's budget.

<!-- pdac:cite id="BR-HOUSEHOLD-CONTENT-PROCESSING" digest="sha256:e4b8dd259463b3e22d475fca4b3b6b6fb073cf02ae90750278a31a6082ceca65" -->

#### Scenario: Document tool means local

- **WHEN** a request is handled by an agent that holds a document search tool and only a hosted endpoint is configured
- **THEN** the call is refused with no allowed endpoint and no hosted call is made

#### Scenario: Child cannot loosen

- **WHEN** a child of a local-only request asks for a hosted model
- **THEN** the child is local-only too

### Requirement: Research and development integrations stay separate

Family roles deployed here SHALL NOT activate any operator, research or software-development agent. The agent catalogue SHALL hold only family agents, and a family agent SHALL NOT inherit another kind of permission.

<!-- pdac:cite id="BR-AGENT-WORK-IS-GRANTED" digest="sha256:b8a02fc348511bdf54d1358af7636458854d799f8a0d9dea7c51d858e058d698" -->

#### Scenario: Catalogue holds family agents only

- **WHEN** the catalogue is enumerated
- **THEN** every entry is a family agent and none can change machines or the repository
