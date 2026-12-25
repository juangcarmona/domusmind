# Evidence

<!-- pdac-scope: cited -->

Issue #449, branch `claude/epic-442-skills` (stacked on `claude/epic-442-agents`), HEAD at the start of this stage: `6ccd6abe`. Every dotnet command ran with `-m:1 --disable-build-servers -nodeReuse:false` and `DOMUSMIND_TEST_POSTGRES='Host=127.0.0.1;Port=55447;Database=postgres;Username=postgres'` against the local pgvector container `epic442-pg`, so PostgreSQL-backed tests ran and were not skipped.

<!-- pdac:cite id="BR-SKILL-ACTIVATION" digest="sha256:880015787057dd484acf11a1e0fb1cdf24146074a8ef28d3e15f1174517032ef" -->

## Commands and results

| Command | Result |
| --- | --- |
| `dotnet build DomusMind.slnx --configuration Release --no-incremental` | 0 warnings, 0 errors (baseline unchanged) |
| `dotnet test DomusMind.slnx --configuration Release --no-build` | Every project `Passed!`, 0 failed. Passed / skipped: Agents.Host 188 / 1, Api 350 / 0, AppHost 24 / 0, Application 563 / 0, ArchitectureAnalyzers 34 / 0, Architecture 117 / 0, Domain 257 / 0, Infrastructure 415 / 10, Knowledge 132 / 1, Platform 60 / 0. Total 2,140 passed, 12 skipped, 0 failed |
| `npx -y @prodshape/cli@0.22.0 validate` | 0 errors, 4 warnings across 868 artifacts. All four are outside #449: PRODUCT105 on `br-chat-assistant-read-only`, PRODUCT111 on three draft quality and use-case artifacts |
| `npx -y @prodshape/cli@0.22.0 citations verify --provider openspec` | 81 documents current (49 bound, 32 exempt, 0 unclassified); 995 citations current, 0 stale, 0 tampered, 0 unresolved |
| `npx -y @prodshape/cli@0.22.0 citations verify docs/architecture` | 182 citations current, 0 stale, 0 tampered, 0 unresolved |
| `npx --no-install arcshape validate --links --citations` | Valid arc42 documentation, 12 sections; 182 ProductShape citations verified |

Warnings against the baseline: the Release build reports 0 warnings, the same as at the end of #448 and #450. No analyzer suppression was added in this change.

## Skipped tests and why

- `RealModelTests` (Agents.Host, 1): `DOMUSMIND_REAL_MODEL_ENDPOINT` is not set. **The real-model verifier round trip did not run and is not claimed.** The host also registers `UnavailableVerifierModel` (`src/backend/DomusMind.Agents.Host/AgentsHostApp.cs:38`, `src/backend/DomusMind.Agents.Host/Skills/SkillWorkRunner.cs:37`), so no real verifier exists yet (gap G1).
- `LocalEmbeddingsTests` (Knowledge, 1): needs a real embedding endpoint. Outside #449.
- Infrastructure (10): live Yaker, Herd, Keycloak, Telegram and document-index qualification tests that need isolated external services. Outside #449.

Fix round 1 rerun (after the final change): Release build 0 warnings, 0 errors; `dotnet test DomusMind.slnx` every project passed, 0 failed (Agents.Host 198 / 1 skipped, Api 350, AppHost 24, Application 563, ArchitectureAnalyzers 34, Architecture 117, Domain 257, Infrastructure 415 / 10, Knowledge 132 / 1, Platform 60); ProductShape validate 0 errors, openspec citations 995 current, architecture citations 182 current, arcshape valid.

## Lessons from earlier tickets, checked

- Scan counts: `SkillStoreArchitectureTests.cs:19-21, 44, 53, 65` and `SkillGovernanceArchitectureTests.cs:32, 88-89` assert non-zero file or endpoint counts. The `.claude` worktree exclusion is not hit: the scans read the host and platform source paths directly.
- Baseline file: `scripts/check-module-baseline-only-shrinks.sh` relies on `architecture/modules-not-yet-moved.txt`, which exists on `claude/epic-442-agents`. The change does not modify it.
- Test databases: `RoundTrip.cs:22`, `CoordinationTrip.cs:304` and `TestDatabases.cs:41` use their own database names with `Pooling = false`.
- Full solution build and test were run once at the end of this stage, after the final commit of slice 5.

## Checklist: acceptance of #449 within this PR's focus

Status key: covered, partial, missing.

| Item | Status | Evidence |
| --- | --- | --- |
| Stored instructions and memory never become authority or grant a tool by retrieval | covered | A skill's tools come from the claim, not the text: `AgentRunner.cs:92-93`. Skill work runs under a principal with no tools and no member: `AgentAuthority.cs:43-48`. `SkillRunTests.cs` covers the tool-set rule. `SkillPoisonedRequestEndToEndTests` guards only that the host has no skill-changing tool; it cannot fail through a model that obeys the request, so it is not evidence for the poisoned-document scenario of FR-AGENT-SKILL-CHANGES (G3) |
| A proposed revision keeps provenance, schema validation, history and an evaluation against named scenarios | partial | Provenance and history: `SkillStore.cs:99` (transitions), `SkillContentValidator.cs` (format refusal), immutability trigger `20261225003317_CreateSkillStore.cs:119, 140`. Evaluation against named cases is built (`SkillVerifier.cs:30-57`, `SkillCases.cs:42`), but in production the verifier model always fails (gap G1), so a real run stays `PROPOSED` |
| An authorized activation binds the exact reviewed revision and current policy | covered | Digest-bound decisions: `DecideSkillVersion.cs:68-79` (operator or manager, non-manager refused); the host rechecks version and digest through `SkillStore.cs:99` (`expectedSha256`); policy `ActivationPolicy.cs` (Reject, Wait, Activate); stale and edited versions refused, tests in `SkillVerifierTests.cs` and `SkillDecisionEndpointTests.cs` |
| Failed, stale or untrusted proposals remain inactive | covered (stale refused under the row lock: `SkillStore.cs` `TransitionAsync`; `SkillStaleProposalEndToEndTests` waits for the decision item to complete as `refused:stale`) | `ActivationPolicy.cs` rejects when `!AllPass`; `SkillStore.cs:61` matches only proposed, waiting or active versions; proposer cannot verify: `SkillVerifier.cs:36` |
| Tested rollback restores the previous version and keeps audit and grants | covered | `RollbackSkillVersion.cs:64, 68`; `SkillWork.cs:135` (RollbackAsync); tests `SkillRollbackTests.cs` and `SkillRollbackEndpointTests.cs` assert events, tool grants and budget unchanged |
| Post-activation check that returns a worse version and notifies the operator (task 4.1 and 4.2) | partial | The check exists and is tested: `SkillWork.cs:164-184`. Nothing schedules it after an activation (gap G2), so tasks 4.2 ("post-activation check job") is only partly met |
| Operator-only switch, default off | covered | `SetAutoActivation.cs:33` (non-operator forbidden); `PlatformSettings.cs:9, 13-14` (`skills.auto_activation`, absent means off) |
| Agents cannot activate or approve; proposal has no activation field | covered (but no agent can propose in production, G3) | `ProposeSkillVersion.cs:54-61` (agent route only, only its own skill, `AutoActivation: false`); no activation field on the request |
| Family use separated from development powers | covered | Skill work has no tool and no member (`AgentAuthority.cs:43-48`); architecture scans `SkillGovernanceArchitectureTests.cs:99` (cases, verifier and policy have no runtime write path) and `SkillStoreArchitectureTests.cs` (no git, GitHub or deployment client in the store, verifier or policy) |
| Named cases only from the shipped folder | covered | `SkillCases.cs:26, 37, 42, 80` (path outside the shipped folder refused) |
| Cases, verifier and policy change only by pull request | covered | `ActivationPolicy.cs` and case files are code and repository files; scan `SkillGovernanceArchitectureTests.cs:99` |

## Product model and ADR obligations in scope

| Artifact | Status | Citation |
| --- | --- | --- |
| BR-SKILL-ACTIVATION | covered except the production verifier (G1) and the post-activation schedule (G2) | `ActivationPolicy.cs`, `SkillVerifier.cs`, `SkillWork.cs:164` |
| BR-NO-CIRCULAR-AUTOMATION | covered | `ProposeSkillVersion.cs:56`, `AgentAuthority.cs:43-48`, `ActivationPolicy.cs` |
| BR-INTERPRETATION-HAS-NO-AUTHORITY, BR-MEMORY-IS-NOT-AUTHORITY | covered | `AgentRunner.cs:92-93`; poisoned document test |
| BR-AGENT-WORK-IS-GRANTED | covered | `AgentAuthority.cs:16-36` |
| FR-AGENT-SKILL-CHANGES | covered except G1 | `openspec/changes/issue-449-instructions-and-skills/specs/agent-skills/spec.md` (requirements 1 to 4) |
| LC-AGENT-SKILL | covered | `SkillLifecycle.cs`; trigger `skill_versions_guard`; `RollbackSkillVersion.cs:64` |
| UC-CHANGE-AGENT-SKILL | partial | The core routes for proposal and decisions are built and tested, but nothing in production can start the use case: no host tool and no people-facing endpoint calls the propose route (gap G3); waiting versions have no list and no notice delivery (gap G4) |
| TERM-AGENT-SKILL | covered | Skill is a repository file or a stored version, grants no tool (`AgentRunner.cs:92-93`) |
| ADR-0022 decision 9 (files first, later versions in the agents database, verifier results, reach, rollback, pull-request-only cases, verifier and policy) | partial | Decision 9 at `docs/architecture/09-architecture-decisions/ADR-0022-agents-pull-work-and-use-typed-core-tools.md:32-37`; built except G1 and G2 |
| ADR-0022 decision 6 context providers, decision 7 web lookup | not in this ticket | Carried to the memory and web follow-ups, as the proposal states |
| ADR-0025 transaction decorator (carried from #473) | not needed here | One database for the store; cross-context changes go through queued work. Recorded in section 11 |

Docs checked against code: the agents host components view (`docs/architecture/05-building-block-view/platform-agents-host-components.md`) and sections 06, 07, 08 and 11. Its stale "designed when the skill store is built" phrase is removed, and `SkillFiles` is closed as a risk (`11-risks-and-technical-debt/README.md:160`). The spec delta is `openspec/changes/issue-449-instructions-and-skills/specs/agent-skills/spec.md`.

## Decisions taken from the docs

- Who may propose: an agent for a skill it uses, through the agent route group; a person (operator, or household manager for family-only content) through the decision endpoints. Proposing changes nothing (BR-NO-CIRCULAR-AUTOMATION; UC-CHANGE-AGENT-SKILL).
- Who may verify: only the skill verifier, under its own principal with no household grant; never the proposer (BR-SKILL-ACTIVATION rule 1).
- Who may activate: the policy, only when the switch is on, reach is small and no named case is worse; otherwise the operator, or a manager when only the family is affected (BR-SKILL-ACTIVATION rules 3, 4, 6).
- Who may roll back: the operator, or the product after worse results (LC-AGENT-SKILL).
- Never small: changes to permissions, limits, confirmation, what is said or sent to a hosted model, anything at home, documents or children, and the cases, verifier and policy (BR-SKILL-ACTIVATION rule 5).

## Operator steps

1. Set `Platform:Operators:UserIds` in configuration to the operator's authentication identity. It is empty by default, so nobody is an operator until set (gap G5).
2. Leave `skills.auto_activation` off until the operator has read verifier results for several proposals.
3. Include the `agents` database with the core database in every backup, or a restore brings back version 1 and loses rollback history (`docs/architecture/07-deployment-view/README.md`, "Skill versions in backups"). No backup tooling is built.
4. Do not treat a real-model verifier as available until `DOMUSMIND_REAL_MODEL_ENDPOINT` runs `RealModelTests` and a production verifier model is registered.
5. A pull-request change to a skill file has no effect on an existing database: only a first version is seeded. Changes to a running installation go through a proposal.

## Open gaps

These are listed in `docs/architecture/11-risks-and-technical-debt/README.md` under "Skills slice (issue #449)" (line 163 onward).

- **G1. No production verifier model.** `UnavailableVerifierModel` (`AgentsHostApp.cs:38`) always fails. A real run leaves each proposal `PROPOSED`; nothing activates or waits. Blocks acceptance item 2 in production. Needs a model route through the core (ADR-0028). Direction decided by the owner on 25 December 2026: the verifier model is the local model reached through the core's model gateway, configurable, with no hosted fallback; implementation is pending.
- **G2. Post-activation check is not scheduled.** The `check` action exists and is tested, but no component enqueues it (no `SkillActorKinds.Product` producer in Platform). It also reruns the same named cases the version just passed, so it cannot detect "worse in practice". Task 4.2b is unticked in `tasks.md`.
- **G3. No production entry point for UC-CHANGE-AGENT-SKILL.** `ProposeSkillVersion` is mapped only under the agent route group; `ToolNames` has no propose tool and nothing in `DomusMind.Agents.Host` calls `/skills/{skill}/proposals`. Only tests post to it (`SkillGovernanceRoundTripTests.cs`, `SkillLifecycleEndToEndTests.cs`). Neither an agent nor a person can start the use case in production. With G1 and G2, acceptance items 2 and 3 are exercised only by tests. A granted propose tool would also need G1, G2 and the G7 limits.
- **G4. No waiting-version list and no notice delivery.** Only notices are listed; Telegram or e-mail delivery and the manager question in the family group are not built.
- **G5. Operator identity by configuration.** The model names the operator but not how a signed-in user becomes one.
- **G6. Unverified proposals are silent.** A proposal the verifier could not evaluate stays `PROPOSED` and the operator is not told.
- **G7. Reach is rule-based** over the changed lines: a keyword denylist (the twelve topics plus share, send, tell, files, delete, pay, house, override) and a wording allowlist, so an unrecognised line is wide. Still a heuristic. No production quality signal exists to judge "worse in practice" and the post-activation check cannot detect it (G2). No approval deadline or expiry.
- **G12. Audience comes from host reason codes.** The topics `share`, `send`, `tell`, `files`, `override` and `not wording` are operator-only, so a manager cannot approve text that crosses the family boundary. The core cannot recompute them; the host can narrow the audience. A decision still needs a person and the exact digest.
- **G13. Any manager of any family may decide** a family-only version (skills apply to the whole installation; assumption under ACT-PLATFORM-OPERATOR).
- **G14. Switch snapshot and seeded files.** The switch is read at claim time; a newer repository skill file has no effect on a database that already holds a version (operator step 5). The two unshipped Platform migrations are not squashed.
- **G8. No backup tooling** for the agents database.
- **G9. One skill kind** (`skill` with a declared format). No kind taxonomy in the model.
- **G10. ADR-0025 transaction decorator** and module-by-module migration, carried from #473. Not needed for this change; needed by the first cross-context command.
- **G11. Carried from #448 and #450:** production `IIndexJobQueue` adapter, named agent grants, and the stop switch (BR-STOPPING-AGENTS). A skill version never grants them.

## Completeness decision

`done = false`. Everything in the validation commands passes, but no production path starts the governed change (G3), the production verifier is missing (G1) and the post-activation check is neither scheduled nor able to detect a worse version (G2, G7). Acceptance items 2 and 3 are exercised only by tests. Task 4.2b is unticked.

Fix round 1 fixed: the stale-activation race (refused under the row lock), the vacuous stale test, the replay match, approve from WAITING only, the rollback notice reach, and the reach estimate (allowlist added).


## Fix round 2

ReachAudience now treats `topic:share`, `topic:send`, `topic:tell`, `topic:files`, `topic:override` and `topic:not wording` as operator-only (tested in SkillDecisionEndpointTests). Full solution after this change: Release build 0 warnings, 0 errors; `dotnet test DomusMind.slnx` all projects passed (Agents.Host 198, Api 356, AppHost 24, Application 563, Analyzers 34, Architecture 117, Domain 257, Infrastructure 415, Knowledge 132, Platform 60). B1 stays open (G3): nothing in production starts UC-CHANGE-AGENT-SKILL, so the PR does not deliver the governed change end to end. SkillPoisonedRequestEndToEndTests stays deferred until a propose tool exists.
