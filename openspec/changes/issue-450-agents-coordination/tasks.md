# Tasks

<!-- pdac-scope: cited -->

Every command uses `-m:1 --disable-build-servers -nodeReuse:false` and `DOMUSMIND_TEST_POSTGRES='Host=127.0.0.1;Port=55447;Database=postgres;Username=postgres'`. Each slice is Red then Green and leaves build and tests passing. Build and test only affected projects inside a slice; the whole solution once at the end of a slice. Test databases use `Pooling=false` and their own names. Scan tests assert a non-zero count.

<!-- pdac:cite id="BR-AGENT-WORK-IS-GRANTED" digest="sha256:b8a02fc348511bdf54d1358af7636458854d799f8a0d9dea7c51d858e058d698" -->

## 1. Derived agent principal and agent route group

- [x] 1.1 Red: Platform tests for expired lease with matching generation, changed generation, unknown agent name, host-sent member or agent ignored, tool outside the allowlist refused without revealing it, web endpoint refuses a work token, agent endpoint refuses a web principal; architecture test that every agent route sits in a use-case file under the agent route group and that the scan finds a non-zero number of agent endpoints.
- [x] 1.2 Green: `AgentCatalogue` (owl, beaver, tools per agent), `IAgentAuthority` and `IAgentGrants` in Platform.Contracts, `AgentPrincipal`, endpoint filter and `MapAgentRoutes` helper; move existing agent endpoints onto it; claim response carries the allowed tool names.
- [x] 1.3 Green: lease expiry check in `WorkCall`; refresh citations touched.

## 2. Work tree, shared budget, cancellation, attribution

- [x] 2.1 Red: migration test (`HasPendingModelChanges` false); concurrent budget spend admits exactly the limit; same delegation key twice yields one child; depth limit; cancel root refuses running children and cancels queued ones; child inherits requester and routing; contributions store no text.
- [x] 2.2 Green: migration adding tree columns, `work_budgets`, `work_contributions`; `DelegateWork`, `ReadChildResult` and `CancelWork` use cases (one file each with its endpoint); `GetAgentRequest` returns contributions; root `CompleteWork` checks the root is live.

## 3. Routing decision and budget charging at the model endpoint

- [x] 3.1 Red: document-tool agent is local-only before the first call; hosted-only configuration refuses with `no_allowed_endpoint` and makes no call; child cannot loosen; each call is charged and the call over budget is refused; knowledge passages mark the root `document_derived`; calls recorded without content.
- [x] 3.2 Green: `ModelRouting.Decide` at root creation, stored routing, `EndpointSelection` takes it, `ChatCompletion` charges the budget atomically, no fallback.

## 4. Typed tools and delegation in the agents host

- [x] 4.1 Red: host tests that the tool set holds only granted tools with short descriptions, `search_knowledge` calls the Knowledge agent search as the requester, `ask_specialist` and `read_specialist_result` use idempotency keys, the host stops on 409, Owl waits for a child within the root deadline and reports a missing part.
- [x] 4.2 Green: tool and contract records in `DomusMind.Agents.Contracts`, `ToolSet`, core client methods, Beaver skill and Owl skill version 2 as repository files, child runs claimed like other work; Knowledge agent search resolves scope for the requester through the derived principal.

## 5. End to end, documentation, evidence and validation

- [x] 5.1 End-to-end run of the real `Program.cs` with the agents host in-process and the development model stub: two parts and one answer with attribution, one part failing, cancellation, the same request twice, revoked grant before the answer; optional real-model round trip only if `DOMUSMIND_REAL_MODEL_ENDPOINT` ran it.
- [x] 5.2 Update sections 05, 06, 08, 11 and the agents host components view (remove items now decided from "Not decided here", close the matching risk rows, record the open gaps); check every claim against the code and count build warnings against the baseline.
- [x] 5.3 `evidence.md`: commands, results, warning count, skipped tests with reasons, gaps; refresh citations of changed documents.
- [x] 5.4 `dotnet build DomusMind.slnx --configuration Release` with no new warnings; `dotnet test DomusMind.slnx` with PostgreSQL tests running; ProductShape `validate`, `citations verify --provider openspec`, `citations verify docs/architecture`; `npx --no-install arcshape validate --links --citations`.
