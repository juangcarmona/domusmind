# Tasks

<!-- pdac-scope: cited -->

Every command uses `-m:1 --disable-build-servers -nodeReuse:false` and `DOMUSMIND_TEST_POSTGRES='Host=127.0.0.1;Port=55447;Database=postgres;Username=postgres'`. Each slice is Red then Green and leaves build and tests passing. Capture each Red test's actual failure message. Build and test only affected projects inside a slice; the whole solution once at the end of a slice. Test databases use their own names and `Pooling=false`. Every scan test asserts a non-zero count.

<!-- pdac:cite id="BR-SKILL-ACTIVATION" digest="sha256:880015787057dd484acf11a1e0fb1cdf24146074a8ef28d3e15f1174517032ef" -->

## 1. Skill store: immutable versions, seeding, loading

- [x] 1.1 Red: tests for migration (`HasPendingModelChanges` false), UPDATE of content or digest and DELETE refused by the database, one active version per skill, store-computed digest, invalid JSON, YAML, oversize or binary content refused, repository seed idempotent and a differing repository file reported not applied, runner loads the active version and a running run keeps its version, an active skill naming a tool adds no tool, a poisoned document text produces no version.
- [x] 1.2 Green: `skills`, `skill_versions`, `skill_events` migration in the agents database, `SkillStore`, lifecycle state guard, seeder, `SkillFiles` replaced by the store.

## 2. Named cases, verifier and reach

- [x] 2.1 Red: cases loaded only from the shipped folder (path outside refused), scan finds a non-zero number of case files, verifier runs under no work token and cannot call a household endpoint, proposer equals verifier refused, evaluation bound to digest, per-case no-worse comparison, reach is Small only for text-only change with no never-small topic on one agent, never-small topics and a tool or limit change are Wide.
- [x] 2.2 Green: case files and loader, `SkillVerifier` with scripted model and deterministic judges, `ReachEstimator`, `skill_evaluations` migration.

## 3. Proposal intake, activation policy and decisions

- [x] 3.1 Red: agent proposal endpoint (agent route group, only a skill the agent uses, no activation field); `ActivationPolicy` table-driven tests (switch off waits, on activates, wide waits, failing or invalid rejected); stale and edited versions refused; operator and household-manager decision endpoints (manager only for family-only reach, non-manager changes nothing, an agent principal refused); only the operator can turn the switch on, default off; a decision arrives as work and the host rechecks exact version and digest; operator notice written on automatic activation.
- [x] 3.2 Green: `ProposeSkillVersion`, `DecideSkillVersion`, `SetAutoActivation`, `ListOperatorNotices` use cases (one file each with its endpoint) in Platform, `skill_decision` work kind, host handler, `ActivationPolicy`, settings and notices migration in the `platform` schema.

## 4. Rollback and post-activation check

- [x] 4.1 Red: rollback restores the earlier stored content, retires the current one, keeps events, tool grants and budget unchanged; rollback by a non-operator refused; post-activation re-check finding a worse case returns to the earlier version and notifies the operator; at most one active after each step.
- [x] 4.2a Green: rollback transition, `skill_decision` rollback kind, notice.
- [ ] 4.2b Post-activation check job: the `check` action exists and is tested, but nothing enqueues it (G2), and it reruns the same named cases the version just passed, so it cannot detect "worse in practice" (G7). Not met.

## 5. End to end, family versus development separation, documentation, evidence and validation

- [x] 5.1 End-to-end run of the real `Program.cs` with the agents host in process: propose, verify, wait, approve, next run uses it, roll back, automatic activation with the switch on, poisoned document, a stale proposal; architecture tests that the store, verifier and policy reference no git, GitHub or deployment client and that cases, verifier and policy have no runtime write path (non-zero counts); optional real-model verifier round trip only if `DOMUSMIND_REAL_MODEL_ENDPOINT` actually ran it.
- [x] 5.2 Update the agents host components view, sections 05, 06, 08, 11 and 07 (backup of skill versions); remove "designed when the skill store is built"; close the `SkillFiles` risk row and record the gaps above; check every claim against the code and count build warnings against the baseline.
- [x] 5.3 `evidence.md`: commands, results, warning count, skipped tests with reasons, gaps; refresh citations of changed documents.
- [x] 5.4 `dotnet build DomusMind.slnx --configuration Release` with no new warnings; `dotnet test DomusMind.slnx` with PostgreSQL tests running; ProductShape `validate`, `citations verify --provider openspec`, `citations verify docs/architecture`; `npx --no-install arcshape validate --links --citations`.
