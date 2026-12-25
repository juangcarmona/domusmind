# Evidence

<!-- pdac-scope: cited -->

Issue #449, branch `claude/epic-442-skills` (stacked on `claude/epic-442-agents`). All commands ran with `-m:1 --disable-build-servers -nodeReuse:false` and `DOMUSMIND_TEST_POSTGRES` pointing at the local pgvector container, so PostgreSQL-backed tests ran.

<!-- pdac:cite id="BR-SKILL-ACTIVATION" digest="sha256:880015787057dd484acf11a1e0fb1cdf24146074a8ef28d3e15f1174517032ef" -->

## Commands and results

| Command | Result |
| --- | --- |
| `dotnet build DomusMind.slnx --configuration Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test DomusMind.slnx --configuration Release` | 0 failed. Passed: Agents.Host 188 (1 skipped), Api 350, AppHost 24, Application 563, ArchitectureAnalyzers 34, Architecture 117, Domain 257, Infrastructure 415 (10 skipped), Knowledge 132 (1 skipped), Platform 60 |
| `npx -y @prodshape/cli@0.22.0 validate` | 0 errors, 4 warnings across 868 artifacts (PRODUCT105 on `br-chat-assistant-read-only`, three PRODUCT111 on draft artifacts), all pre-existing |
| `citations verify --provider openspec` | 81 documents current, 995 citations current, 0 stale, 0 tampered, 0 unresolved |
| `citations verify docs/architecture` | 182 citations current, 0 stale, 0 tampered, 0 unresolved |
| `npx --no-install arcshape validate --links --citations` | Valid arc42 documentation, 12 sections, 182 citations verified |

## Warnings against the baseline

The Release build reports 0 warnings, the same as at the end of #448 and #450. No suppression was added.

## Skipped tests and why

- `RealModelTests` (Agents.Host, 1): `DOMUSMIND_REAL_MODEL_ENDPOINT` is not set. **The real-model verifier round trip did not run and is not claimed.** The production host also registers a verifier model that always fails (gap below), so there is no real-model verifier to run yet.
- `LocalEmbeddingsTests` (Knowledge, 1): needs a real embedding endpoint.
- Infrastructure (10): live Yaker, Herd and Keycloak qualification tests that need isolated external services or a Linux private volume.

## Slice 5 Red step

The end-to-end tests (`SkillLifecycleEndToEndTests.cs`: propose, verify, wait, approve, next run uses it, roll back; automatic activation then next run; poisoned request; stale proposal) were written first. They passed on first run because slices 1 to 4 had already built every behaviour, so no Red failure message exists for them; one test failed first for a test-side reason (it read the skill table before the host had migrated), fixed by waiting for the notice. The new architecture scan `Cases_verifier_and_policy_have_no_runtime_write_path` first failed on `SkillCases.cs` because its pattern matched in-memory `.Add(`; the pattern was narrowed to file and database writes. It was then shown to fail when a `File.WriteAllText` line was appended to `ReachEstimator.cs` (reverted). The scan asserts it sees all four governed files and the second scan asserts at least six case files.

## Doc claims checked against the code

Each claim added to the components view and sections 05, 06, 07, 08 and 11 was checked against the code: one trigger holds immutability and the lifecycle (`skill_versions_guard`), events and evaluations are append-only, the action names (`propose`, `approve`, `reject`, `rollback`, `check`), the endpoints, the `Platform:Operators` section, the `skills.auto_activation` setting, the notice kinds and `UnavailableVerifierModel`. A first draft said two triggers and that a person can propose; both were corrected.

## Acceptance against the issue and the spec

- Immutable stored versions with digest, provenance and history; one active; seeding from the repository: slice 1.
- Named cases from the shipped folder only; verifier under no work token; proposer never verifies; reach rule: slice 2.
- Agent proposal under its derived principal; activation policy; operator and manager decisions; switch off by default and operator-only; stale and edited versions refused: slice 3.
- Rollback and post-activation check: slice 4.
- End to end through the real core and the real host, family use versus development powers scans, docs: slice 5.

## Open gaps

Listed in `docs/architecture/11-risks-and-technical-debt/README.md` under "Skills slice (issue #449)": operator identity by configuration, no production verifier model and no real-model run, no notice for an unverified proposal, no people-facing propose endpoint, no notice delivery or listing of waiting versions beyond notices, nothing schedules the post-activation check, rule-based reach with no production quality signal and no approval deadline, no backup tooling, one skill kind, and the carried ADR-0025 transaction decorator.
