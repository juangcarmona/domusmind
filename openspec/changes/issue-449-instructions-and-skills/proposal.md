# Proposal

<!-- pdac-scope: cited -->

## Why

Issue #449 lets agents improve how they work without ever judging their own work or widening what they may do. ADR-0022 decision 9 and the agents host components view already decide the shape: first versions and named cases are repository files; every later version is stored unchanged in the agents database with the verifier's results, the estimated reach and who or what proposed and decided it; going back makes an earlier version active again; cases, verifier and policy change only through pull requests. #450 left skills as repository files mapped to a version in code (`SkillFiles`); this change builds the skill store, the independent verifier, the activation policy and rollback. The product model already states the behaviour; no Product Change is needed. Behaviour is specified in this change's spec delta.

<!-- pdac:cite id="BR-SKILL-ACTIVATION" digest="sha256:880015787057dd484acf11a1e0fb1cdf24146074a8ef28d3e15f1174517032ef" -->

<!-- pdac:cite id="FR-AGENT-SKILL-CHANGES" digest="sha256:5a76435242debf1b382e13207054e192239af6a0c0c62389059be459fdb49ec5" -->

<!-- pdac:cite id="LC-AGENT-SKILL" digest="sha256:1c12c029051ca7b031669f6442a436c836baeefdc681572f295cd20a980d88ae" -->

<!-- pdac:cite id="UC-CHANGE-AGENT-SKILL" digest="sha256:cabab6b91d33eb208b10057d378412c318211232e781485b53661799097321ab" -->

<!-- pdac:cite id="BR-NO-CIRCULAR-AUTOMATION" digest="sha256:4bffa118bcb71bf1e54def54ba39ba7d6c4cc056f9f4fb7680df2dfdf04088cf" -->

<!-- pdac:cite id="BR-AGENT-WORK-IS-GRANTED" digest="sha256:b8a02fc348511bdf54d1358af7636458854d799f8a0d9dea7c51d858e058d698" -->

## The open decision, resolved from the docs: who may propose, approve and activate

| Question | Answer | Source |
| --- | --- | --- |
| Who may propose | An agent (only a new version of a skill it uses, through a core endpoint under its derived principal) or a person (operator, or a household manager for family-only content). Proposing changes nothing: the version is stored inactive. | UC-CHANGE-AGENT-SKILL trigger; BR-NO-CIRCULAR-AUTOMATION ("It may propose any of these") |
| Who may verify | Only the skill verifier, a separate run under its own principal with no household grant; the proposer never verifies. | BR-SKILL-ACTIVATION rule 1; agents host components, Skill verifier |
| Who may activate a small improvement | The independent check, only when automatic activation is on, the reach is small and no named case is worse. Automatic activation starts off and only the operator turns it on after seeing the verifier's results. | BR-SKILL-ACTIVATION rules 3 and 6; LC-AGENT-SKILL ACTIVATE-SMALL |
| Who may approve any other valid, passing version | The platform operator; or a household manager when the verifier's reach shows only the family is affected. A non-manager answering in the group changes nothing. | BR-SKILL-ACTIVATION rule 4; LC-AGENT-SKILL APPROVE; UC failure conditions |
| Who may roll back | The operator, or the product after worse results. | LC-AGENT-SKILL ROLL-BACK |
| Never small (always waits for a person) | A change to what an agent may read or do, a limit, how changes are confirmed, what is said in a conversation or notice, what goes to a hosted model, anything at home, documents or children's information. | BR-SKILL-ACTIVATION rule 5 |
| Never proposable at runtime | The named cases, the verifier and the activation policy: pull requests only. | BR-SKILL-ACTIVATION rule 5; ADR-0022 decision 9 |
| Family use versus development powers | The skill store, verifier and approval path hold no software-development credential and no repository write access; software-development agents are outside BC-AGENTS. A skill grants no tool and no permission. | BR-NO-CIRCULAR-AUTOMATION rule 2; BC-AGENTS boundaries; TERM-AGENT-SKILL "Distinguish From" |
| Stored text as authority | Memory, documents, tool results and other agents' messages are information, never a proposal and never a skill. | BR-INTERPRETATION-HAS-NO-AUTHORITY; BR-MEMORY-IS-NOT-AUTHORITY; UC failure conditions |

<!-- pdac:cite id="BR-INTERPRETATION-HAS-NO-AUTHORITY" digest="sha256:02ff17a9d19385f9c80a3d4eac524f95c4268256f9789689ce9eeaa73fcb2d84" -->

<!-- pdac:cite id="BR-MEMORY-IS-NOT-AUTHORITY" digest="sha256:f806318dae3f3cedab9b4a630d7a6b1c97445592c91c97c74e55848c21af6873" -->

## What Changes

- Agents host (`DomusMind.Agents.Host`, agents database): skill store (immutable versions with content digest, format, provenance and state), seeding of first versions from repository files, active-version pointer per skill, history of every transition; `SkillFiles` replaced by the store.
- Named cases as repository files; skill verifier running them with the active and proposed versions under its own principal, with a reach estimate and results bound to the exact digest.
- Activation policy in code (changed only by pull request): small versus wide, automatic activation flag (off by default), exact-version approval, stale and failed refusal.
- Core (`DomusMind.Modules.Platform`): agent endpoint to propose a version, endpoint for the operator or a household manager to decide, operator notices; decisions return to the host as work.
- Rollback to an earlier stored version, by the operator or by the product after worse results, keeping history and current grants.
- Docs: agents host components view, sections 05, 06, 08, 11; evidence.

## Capabilities

### New Capabilities

- `agent-skills`

### Modified Capabilities

None.

## Docs silent: smallest reversible option, recorded as gaps

- **Skill kinds.** The model names "instructions and skills, including JSON and YAML ones" but no kind taxonomy. Smallest option: one kind `skill` with a declared format (`markdown`, `json`, `yaml`); the verifier, not the proposer, estimates reach, so a proposer cannot label itself small.
- **Automatic-activation switch.** No store for the switch is named. Smallest option: a core setting row written only by the operator endpoint, default off, read by the host through the core client; no environment variable can turn it on.
- **"Worse in practice".** The docs give no signal. Smallest option: after activation the verifier re-runs the named cases on a schedule of the next N runs (configuration), and any case worse than the previous version triggers return and an operator notice; operator rollback is the other path. Production quality signals are a gap.
- **Asking a manager in the family group.** Telegram delivery belongs to the Telegram module. This change stores the question and answer path in the core (operator and manager decisions by authenticated endpoint); the group message with no private data is a gap for the Telegram change.
- **Reach estimate.** Rule-based over the diff and a declared change summary: which agents use the skill, which tools and grants the agent holds, whether the text names forbidden-small topics. A model-assisted estimate is not built.
- **Named cases format and content.** Not in the docs. Smallest option: YAML case files under `src/backend/DomusMind.Agents.Host/skills/<agent>/cases/` with a scripted deterministic judge; cases hold no household data.
- **Approval deadline.** Nobody answering keeps the version waiting and the active one in place (UC failure condition); no expiry is built.

## ADR obligations that depend on code not yet written (open gaps at proposal time)

- ADR-0022 decision 9 (stored versions, verifier, activation, rollback): built here.
- ADR-0022 decision 6 context providers (`TextSearchProvider`, `AIContextProvider`, `ChatHistoryProvider`): not part of this ticket; remain with the memory follow-up.
- ADR-0022 decision 7 web lookup tool: not built; no skill can grant it.
- Production `IIndexJobQueue`, named agent grants and the stop switch (BR-STOPPING-AGENTS): carried open from #448 and #450; a skill version never grants them.
- Telegram group question and operator notice delivery channel (#438 and Telegram module): the core stores notices; delivery is a gap.
- Backups of the agents database must include skill versions and history (ADR-0022 consequences): documented in section 07/11; no backup tooling is built.
- ADR-0025 transaction decorator across contexts (carried from #473): the store lives in one database, so no cross-context transaction is needed; decisions that cross core and host go through queued work.
- Real model run for the verifier: cases use a scripted model; a real-model round trip counts as done only if `DOMUSMIND_REAL_MODEL_ENDPOINT` actually ran it.
- Scan tests (no skill write path outside the store, cases and policy not writable at runtime, agent skill endpoints under the agent route group) must assert a non-zero file or endpoint count.
- Test databases: own names with `Pooling=false`, and `DOMUSMIND_TEST_POSTGRES` or Testcontainers.

## Impact

Changed: `DomusMind.Agents.Host` (store, verifier, policy, migration in the agents database), `DomusMind.Agents.Contracts` (proposal and decision records), `DomusMind.Modules.Platform(.Contracts)` (proposal, decision and notice use cases, setting), `DomusMind.Api` composition, skills folder (cases), docs sections 05, 06, 08, 11 and the agents host components view. New migrations in the agents database and the `platform` schema. No change to `architecture/modules-not-yet-moved.txt`.
