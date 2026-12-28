# Design

<!-- pdac-scope: cited -->

Engineering design for ADR-0022, ADR-0023, ADR-0026 and ADR-0028. Product behaviour is in the spec delta.

<!-- pdac:cite id="BR-AGENT-WORK-IS-GRANTED" digest="sha256:b8a02fc348511bdf54d1358af7636458854d799f8a0d9dea7c51d858e058d698" -->

## Principal derivation

`IAgentAuthority.DeriveAsync(AgentCaller)` (Platform.Contracts) is called by every agent endpoint through the route group's endpoint filter, never by handlers. It reads the stored item and its root and returns `AgentPrincipal` or a refusal:

- agent: `item.Agent`, which must be in the code-defined catalogue (`owl`, `beaver`); an unknown name is refused;
- member: the requester stored on the root (existing `IWorkRequesters` source), never a request field;
- grant: `RequestGrant(rootId)` through `IAgentGrants`, the single seam for named grants later;
- allowed tools: the catalogue entry of the agent, intersected with the root's grant;
- budget: remaining calls, tokens and children read from the root row.

Refusals, in order: token item differs from the route item (403), item missing (404), generation differs or lease expired (409), root cancelled or deadline passed (409), budget exhausted (429 for model calls and delegation only). A tool not in the allowlist is refused with 403 without revealing whether the tool exists.

## Work tree and budget (schema `platform`)

New columns on `work_items`: `parent_id`, `root_id` (self for a root), `depth`, `requester`, `routing` (`local_only` or `hosted_allowed`), `document_derived`, `cancelled_at`. New table `work_budgets` (one row per root): limits and used counters for model calls, tokens and children, updated with one atomic `UPDATE ... WHERE used + @n <= limit RETURNING` so two concurrent children cannot overspend. New table `work_contributions` (root, child, agent, part label, status) without text.

Delegation (`DelegateWork` use case, one file with its endpoint): idempotency key unique on (root, key); inputs are checked against the catalogue (the parent agent may delegate to that child agent, depth 0 to 1 only); the child inherits requester, audience, routing and root. Cancelling the root sets `cancelled_at` on the root and marks queued children cancelled; running children are refused on their next call (409) and their results are not shown.

The parent run reads child outcomes with `ReadChildResult`, which returns the child's answer only when the child is completed and the root is live. Revocation or cancellation before showing the result suppresses it (BR-AGENT-WORK-IS-GRANTED). `CompleteWork` for the root also checks the root is live and that every contribution has a status.

## Routing

`ModelRouting.Decide(agent, input)` runs when the root is created (before the first call) and stores the decision: `local_only` when the agent catalogue entry has a document tool or search, or the request or loaded history carries the document mark; otherwise `hosted_allowed`. Children inherit and can only tighten (`document_derived` set when Knowledge returns passages). `EndpointSelection` takes the stored routing; `hosted_allowed` still selects only configured, manager-allowed hosted endpoints, of which none exist yet, so the answer is local or refused. No fallback.

## Typed tools (agents host)

`DomusMind.Agents.Contracts` gets tool request/response records and `ToolNames`. The claim response lists the allowed tool names; `ToolSet.Build(claim, coreClient)` creates only those `AIFunction`s (`AIFunctionFactory.Create`) with one-line descriptions. Tools: `search_knowledge(query)` for Beaver, `ask_specialist(agent, question, key)` and `read_specialist_result(key)` for Owl. Each calls the core client with the work token and an idempotency key. The host holds no household data between runs and no tool carries identity.

The host claims child items like any work (pull). Owl's run waits by polling `read_specialist_result` with a bounded backoff inside the root deadline; if a child is not completed in time, Owl's answer says the part is missing. No synchronous call between agents exists.

## Attribution

`work_contributions` is read for the root when the request is read (`GetAgentRequest` adds `contributions`: agent, part label, status). Owl's prose names agents using the same record; the core, not the host, states who answered (as #447 did for the model endpoint).

## Tests

Platform tests use PostgreSQL (Testcontainers pgvector or `DOMUSMIND_TEST_POSTGRES`), a throwaway database per test class with `Pooling=false`. Architecture scans assert non-zero file and endpoint counts. Host tests use the development model stub and a fake specialist. One end-to-end run of the real `Program.cs` with the agents host in-process covers delegation, cancellation, duplicate request and failure of one part.

## Slice 1 notes (as built)

- `MapAgentRoutes` and its work-item filter are internal to Platform because the Contracts assembly must reference nothing (`The_Platform_Contracts_assembly_references_nothing`). Platform routes use them; the Knowledge and ModelGateway agent routes still bind `AgentWorkAccess.Policy` and resolve the requester through `IWorkRequesters`. Moving them onto `IAgentAuthority` is open and belongs to slice 3 (model endpoint) and slice 4 (Knowledge search).
- The lease check also refuses a claim the reaper already returned to the queue or failed (`outcome_code = lease_lost`, same generation). A host that itself reports `lease_lost` and repeats the call gets 409 on the repeat.
- `RequestGrant` allows every catalogue tool of the family agents; the intersection with the agent's own tools is what the principal carries.

## Slice 2 notes (as built)

- Contribution status is not stored: `work_contributions` holds root, child, ordinal, agent, part label and time, and the status is read from the child item with a join, so it cannot disagree with it. The ordinal orders the parts and numbers the default label `part-N`.
- Budget defaults are 12 model calls (the designed two-part run with tool-using Beavers needs about 7), 20000 tokens and 2 children (`Agents:Budget`). They are a recorded gap: the docs name one shared limit but no figures. `TrySpendAsync` is the only way a counter changes; a check constraint keeps used within limit.
- `DelegateAsync` runs in one transaction: lock the root row, insert the child (unique key `delegation:{root}:{key}`), spend one child, insert the contribution. A repeat returns the first child and spends nothing; a refused spend rolls the child back. `CancelTreeAsync` locks the same root row first, so a delegation cannot slip a child past a cancel.
- Cancelling marks every live item of the tree with `cancelled_at`. Queued parts become `cancelled`; running parts stay `claimed`, every call they make is refused with 409 (the item check in `WorkCall`), claim skips them, heartbeat, complete and fail refuse them in SQL, and the reaper ends a cancelled claim when its lease lapses.
- `CancelWork` is a member endpoint (`POST /api/agent-requests/{id}/cancel`, 204, 404 for another member or a part, 409 when already finished). `GetAgentRequest` answers 404 for a delegated part, so a member never reads a specialist's raw output, and reports `cancelled` and the contributions.
- Superseded by slice 3: `CreateAgentRequest` stores `ModelRouting.Decide(...)` on the root.
- Open: `GetAgentRequest` shows contribution statuses of the stored rows; the root answer text that names agents is Owl's (slice 4).

## Slice 3 notes (as built)

- `ModelRouting.Decide(agent, input)` (Platform, internal) runs in `CreateAgentRequest` and is stored with `EnqueueRequest.Routing`. Owl is local only because it may delegate to Beaver, whose `search_knowledge` is a document tool; an unknown agent is local only. The member's own text is never a document mark: marks come from passages the core returned. With today's catalogue every request is local only; `hosted_allowed` is reachable only by an agent without document tools, which does not exist yet.
- `IWorkModelCalls` (Platform.Contracts) is the seam for the model endpoint and Knowledge: `RoutingOfAsync` (root routing tightened by the root's document mark and the part's own routing, null for a claim that is not live), `TryChargeCallAsync`, `RecordTokensAsync`, `MarkDocumentDerivedAsync`. Liveness is the same `WorkCall.CheckAsync` as every agent call plus status `claimed`.
- `ChatCompletion` order: lease check, routing from the root, endpoint selection for that routing (no endpoint: `no_allowed_endpoint`, no charge), one conditional `UPDATE` charging a call (refused when calls or tokens are spent: 429 `budget_exhausted`, recorded as `budget_exhausted` without endpoint), upstream call, tokens added clamped to the limit. A failed upstream call still counts as a call. Because tokens are known only after the answer, the token limit is enforced at the next call and one call may bring the total to the limit, never past it.
- `EndpointSelection.Select(model, routing)`: a hosted endpoint needs `hosted_allowed` and `ManagerSelected(endpoint)`, which is false until the manager's selection exists (ADR-0028 decision 2, open gap). The one-argument `Select` (embeddings) is local only. There is no fallback.
- Knowledge agent search marks the root and the part `document_derived` when it returns at least one passage and the claim is live.
- Migration `AllowBudgetExhaustedOnModelCalls` widens the status check of `models.model_calls`.
- Not covered by a test: an agent search that returns no passages leaves the mark unset (the fake embeddings in the endpoint test return a passage for any query).

## Slice 4 notes (as built)

- `ToolSet.Build(claim, core, options, state)` creates a function only for a name in `claim.AllowedTools`; an unknown name is ignored. Descriptions are one line under 140 characters. No tool takes a member, an agent or a scope.
- Key of `ask_specialist`: `d` plus 32 hex characters of SHA-256 over item id, agent and question, so the same delegation is always the same key and a retry creates one child. The answer to the model carries the key; `read_specialist_result` takes it.
- `read_specialist_result` polls every `Agents:SpecialistPollInterval` (2 s) and stops waiting `Agents:SpecialistWaitReserve` (20 s) before the claim's deadline. A part still pending, failed or cancelled is reported as "missing" to the model, which the Owl skill version 2 turns into a visible gap. The deadline is the child's own claim deadline as the claim states it; it equals the root deadline for a root claim, which is the only claim that reads.
- 401, 404 and 409 from any tool call cancel the run (`RunState.MarkLeaseGone`) and the runner returns `LeaseGone`, so the host reports nothing. 403, 429, 400 and 503 are short plain answers to the model and the run goes on.
- Skills: Owl is `skills/owl/v2.md` (v1 kept as history), Beaver `skills/beaver/v1.md`; `SkillFiles` maps the version per agent in code until a skill store exists (#449).
- The Knowledge agent search now derives the principal through `IAgentAuthority` instead of `IWorkRequesters`: the member is `principal.MemberId`, a tool that is not `search_knowledge` is refused with an empty 403, and a claim that is not running (`IWorkLeases`) is refused with 409. `IWorkRequesters` is still used by the memory and handoff routes (open: move them onto the principal in a later ticket).
- A delegated part is claimed by the host like any other item (no change to claim); the round-trip test shows Beaver running a part under the development stub. The stub does not call tools, so the end-to-end tool loop with a model that calls `search_knowledge` is slice 5 (a scripted upstream).


## Slice 5 notes (as built)

- The end-to-end tests (`CoordinationEndToEndTests`, `CoordinationTrip`) start the real `Program.cs` through `WebApplicationFactory` over PostgreSQL (core and removals databases, throwaway, dropped afterwards, `Pooling=false`) and the real agents host in the same process. Replaced: the household reader (one household for every member), `IAgentGrants` (switchable, to revoke), and the model endpoint (a scripted handler for Owl in front of the real development stub for Beaver's parts, because the stub never calls tools).
- The first run found a real defect: the host ran one claim loop, so Owl held it while it waited for parts nobody claimed, and the request failed at its deadline. Fix: `Agents:Concurrency` claim loops (default 4).
- A part that fails is retried by the queue like any item (2 attempts) and each attempt spends a model call from the shared budget; with the default of 6 calls, two parts and one retry use all of it.
- A revoked grant refuses every later call with 403, including the completion, so the request ends `expired` at its deadline with no answer. It does not end earlier because the host's failure report is refused too.
- The real-model round trip did not run (`DOMUSMIND_REAL_MODEL_ENDPOINT` unset).
- One flaky Platform test was fixed: two parts queued in the same fake-clock instant were claimed in no fixed order.
