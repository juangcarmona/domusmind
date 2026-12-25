# Proposal

<!-- pdac-scope: cited -->

## Why

Issue #450 lets Owl hand part of an admitted family request to a specialist and return one attributed answer, without an animal name, a skill, a memory or another agent's message ever widening authority. ADR-0022 and ADR-0028 and the agents host components view already decide how; #447 built the host, the queue claim, the work token and the model endpoint for one agent without tools. This change adds the missing core derivation, the shared budget, the typed tools and the delegation. The product model already states the behaviour; no Product Change is needed. Behaviour is specified in this change's spec delta.

<!-- pdac:cite id="BR-AGENT-WORK-IS-GRANTED" digest="sha256:b8a02fc348511bdf54d1358af7636458854d799f8a0d9dea7c51d858e058d698" -->

<!-- pdac:cite id="FR-AGENT-COLLABORATION" digest="sha256:614ab0959bba2acf03243318988ae4db8b1b5c08ac9aa2afabc1ae57cd01fc11" -->

<!-- pdac:cite id="BR-OWL-SPEAKS" digest="sha256:674b5628a71081f219fca83bb4d0601807830696c799ece5c85907d5c2982af8" -->

<!-- pdac:cite id="BR-HOUSEHOLD-CONTENT-PROCESSING" digest="sha256:e4b8dd259463b3e22d475fca4b3b6b6fb073cf02ae90750278a31a6082ceca65" -->

## First bounded collaboration (the issue's open decision)

The product model names no "first" collaboration, so the smallest one that its text and the built modules support is taken: **Owl delegates the document and knowledge part of a family question to Beaver** (UC-ASK-WHAT-THE-FAMILY-KNOWS; TERM-FAMILY-AGENT gives Beaver "the home's things, papers, guarantees"), for example "what do we know about the boiler?". Beaver searches with its one granted tool over the Knowledge module, and Owl composes one answer that names Beaver's contribution, or says that the part is missing. The collaboration is read-only, so it creates no household change; idempotency is still enforced for the delegation itself. Squirrel (meals, shopping) and Elephant (Agenda) cannot be added yet because Lists and Calendar are not moved modules with an agent route group (ADR-0023 decision 5). The mechanism is built for any number of specialists; tests use two delegations to cover the "two parts, one fails" scenario with Beaver and a deterministic fake specialist.

<!-- pdac:cite id="UC-ASK-WHAT-THE-FAMILY-KNOWS" digest="sha256:877fbfd4ac011bd2bfae2f66a10469698da264f938c567879ff27a7d72c5735a" -->

<!-- pdac:cite id="BR-SEARCH-ONLY-WITHIN-SCOPE" digest="sha256:93ba05eda81713cd5c5aa2bad211b980c46a40da38ffe877fbfdbaab03ff7b2d" -->

## What Changes

- Platform module: agent authority derived on every call (agent, member, grant, allowed tools, remaining budget) from the stored item; calls refuse an expired lease, a cancelled root and an exhausted budget.
- Platform queue: child work items (parent, root, depth), one budget per root (model calls, tokens, children, deadline), idempotent delegation, cancellation of a root stops every part.
- Model gateway: the routing decision (local only or hosted allowed) is stored on the root before its first call and applies to every child; each call is charged to the root budget.
- `DomusMind.Agents.Contracts`: typed tool requests and responses, the allowed tool list on the claim, the delegation and attribution records.
- Agents host: per-run `AIFunction` tool set built from the claim, `ask_specialist` and `search_knowledge` tools over the core client, Beaver skill, Owl skill version 2 and child runs pulled like any other work.
- Agent route group helper (ADR-0022 decision 4) used by Platform and Knowledge endpoints; the Knowledge search endpoint for agents resolves scope for the requester through the derived principal.

## Capabilities

### New Capabilities

- `agents-coordination`

### Modified Capabilities

None.

## Open decisions of the issue, resolved from the docs

| Open decision | Answer | Source |
| --- | --- | --- |
| First bounded collaboration | Owl delegating the document and knowledge part to Beaver (see above) | FR-AGENT-COLLABORATION; BR-OWL-SPEAKS; UC-ASK-WHAT-THE-FAMILY-KNOWS; TERM-FAMILY-AGENT |
| Who decides who is acting | The core: a short-lived token names item and lease generation, every call re-derives agent, member, grant, tools and budget from the stored item; nothing the host sends widens it | ADR-0022 decision 3 |
| Pull or push | Pulled; children are ordinary queued items the host claims | ADR-0022 decision 1; ADR-0018 |
| Tool technology | Typed `AIFunction` over HTTP with shared types from `DomusMind.Agents.Contracts`; not MCP | ADR-0022 decisions 2 and 8 |
| Where agent endpoints live | In the use-case file of the capability, under an agent route group, allowed only to the agent principal, same command and handler as the web | ADR-0022 decision 4; ADR-0026 |
| Budget and cancellation | One budget per root item; a child is a child of the same item; cancelling the root stops every part | ADR-0022 decision 5; BR-AGENT-WORK-IS-GRANTED |
| Tools offered | Only the granted tools of that agent, rebuilt per run, short descriptions; the core enforces the same allowlist on every call; a large task is another agent offered as one tool | ADR-0022 decision 6 |
| Model calls and local-only routing | Only through the core; decided before the first call of the root: local when the agent may use any document tool or search, or the request or loaded history holds document content; never a fallback provider | ADR-0028 decisions 1, 3 and 4 |
| Synchronous versus durable asynchronous collaboration | Durable: the parent waits on child items in the queue; no mandatory topology; a specialist is a delegation, not a fixed pipeline | acceptance 3; ADR-0018 decision on durable work; ADR-0022 decision 5 |
| Duplicate effect on failure or uncertain delivery | Delegation and completion carry an idempotency key; a repeated key returns the first result; the first collaboration changes nothing | ADR-0022 (core client idempotency key); FR-AGENT-COLLABORATION scenario 4 |
| Agent skill versions in the agents database | Unchanged: Owl and Beaver skills are repository files (first versions); stored versions and the verifier stay out of this change | ADR-0022 decision 9; #449 |
| Research and development/factory integrations | Not activated; separate capabilities and human gates; no operator Pack agent is registered | acceptance 4; BR-STOPPING-AGENTS exceptions |

## Docs silent: smallest reversible option, recorded as gaps

- Default budget per root: 12 model calls, 20000 tokens, 2 children, depth 1, deadline of the root item. The docs name one shared limit but no figures. Configuration `Agents:Budget`; measured, not fixed, in the evidence.
- Lease expiry versus deadline: a call after `lease_expires_at` is refused with 409 even when the generation matches; the host heartbeats to keep it (ADR-0022 decision 3 "a token from an expired lease is refused"). How a running run learns of expiry is left open by the L3 view ("Not decided here"); the host learns by the 409 on its next call and stops (decided here, reversible).
- Attribution storage: the core stores for each root a list of contributions (agent, part label, status) with no text; Owl's answer text carries the prose. The wire shape is a small record list, not a new domain term.
- Grant: no named-agent-grant model exists yet (risk table: "The grant model"). The derived grant is "the admitted request of the requester", which covers only reads the requester can read. A named grant cannot be created until that model exists. The derivation has one seam (`IAgentGrants`) that returns the request grant.
- Document marking of history (ADR-0028 decision 4): the core marks a root `document_derived` when any child returns passages; routing was already local-only because Beaver holds a document tool.
- Delegation depth is one (Owl to a specialist); a specialist cannot delegate. This also prevents cycles and is reversible by configuration.

## ADR obligations that depend on code not yet written (open gaps)

- ADR-0022 decision 9 (stored skill versions, verifier, activation): not built; #449 follows. Skills stay repository files.
- ADR-0022 decision 6, "Knowledge search runs as a tool the model calls": built here for Beaver only; context providers (`TextSearchProvider`, `AIContextProvider`, `ChatHistoryProvider`) belong to #449.
- ADR-0022 decision 7, web lookup tool: not built; no web tool is granted to anyone.
- ADR-0028 decision 2, manager's selection of a hosted provider: not built, so no hosted endpoint is selectable. Routing records the rule and the stored decision; a hosted path cannot be exercised end to end here and is tested only through a fake selection.
- ADR-0025 transaction decorator across two DbContexts (carried from #473): child creation and budget update stay inside the Platform DbContext, so no two-context transaction is needed.
- BR-STOPPING-AGENTS (stop switch): listed under #450 in the risks table; it is not needed by the first collaboration and is not built here. It stays an open gap with the same table entry. Cancellation of a root is built and is the mechanism a stop switch would reuse.
- BR-OWL-SPEAKS in Telegram and web ("who worked on it" in the web app): the attribution record and the answer text are built; the Telegram and web rendering belong to #438, and the request endpoint stays a development vehicle.
- Acceptance 4 (research, development/factory): satisfied by absence and by a test that the agent catalogue holds only family agents; no integration is built.
- Agent route group scan: the scan must find a non-zero number of agent endpoints in Platform and Knowledge (lesson from #474 and #448).
- Real model: the end-to-end test uses the development model stub; a real-model round trip counts as done only if `DOMUSMIND_REAL_MODEL_ENDPOINT` actually ran it (lesson from #447).
- Test databases: each test run uses its own databases with `Pooling=false` (lesson from #447 and #448), and `DOMUSMIND_TEST_POSTGRES` or Testcontainers.

## Impact

Changed: `DomusMind.Modules.Platform(.Contracts)`, `DomusMind.Modules.ModelGateway`, `DomusMind.Modules.Knowledge` (agent search route and scope for the requester), `DomusMind.Agents.Contracts`, `DomusMind.Agents.Host` (tools, skills, child runs), `DomusMind.Api` (composition), AppHost (budget configuration), docs sections 05, 06, 08, 11 and the agents host components view, `architecture/` baselines if a scan list changes. New migration in schema `platform`. No change to `architecture/modules-not-yet-moved.txt`.
