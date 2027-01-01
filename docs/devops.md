# DomusMind DevOps

## Contribution checks

Keep product intent in [`docs/product/model/`](product/README.md), its behaviour included, architecture in [`docs/architecture/`](architecture/README.md), and significant decisions in [section 09](architecture/09-architecture-decisions/README.md). Change accepted product semantics through a validated and owner-approved Product Change; keep deployment and credentials under operator control.

Before a change is integrated, run the applicable checks below and inspect the PR checks for its current commit. Describe scope, verification and known limitations in the PR, and obtain the repository owner's review. Preserve household isolation, existing authentication boundaries and the product design.

| Area | Local check |
| --- | --- |
| Backend | `dotnet build DomusMind.slnx -c Release` and `dotnet test DomusMind.slnx -c Release` |
| Web app | `npm ci`, `npm run build`, `npm run lint` and `npm test` in `src/web/app` |
| Public site | `npm ci` and `npm run build` in `src/web/public` |
| Product and behavior | `npx --no-install prodshape validate`, `npx --no-install prodshape integration update --check`, `npx --no-install openspec validate --all` and `npx --no-install prodshape citations verify --provider openspec` |
| Architecture | `npx arcshape validate --links --citations`, the Markdown lint invocation in `docs-ci.yml`, and `npx prodshape citations verify docs/architecture` |
| Architecture enforcement | `dotnet test tests/backend/DomusMind.ArchitectureAnalyzers.Tests`, `dotnet test tests/backend/DomusMind.ArchitectureTests`, `scripts/check-broken-architecture-fixture.sh` and, in pull requests, `scripts/check-module-baseline-only-shrinks.sh` |
| Guardrails | `npm run verify:guardrails` runs the product and architecture checks used by their CI jobs and the backend guardrail tests. It needs a container runtime or `DOMUSMIND_TEST_POSTGRES` and an up-to-date `origin/main` for the baseline comparisons. |
| Browser journeys | The existing browser checks documented in [`engineering-e2e.md`](engineering-e2e.md) |

Install the pinned engineering tools first with `npm ci --ignore-scripts` at the repository root. `npx --no-install` uses that installation and puts the pinned OpenSpec CLI on `PATH` for authoritative citation population discovery.

The backend CI build runs the DMARCH analyzers on every project (attached by `Directory.Build.props`), every test project under `tests/backend` as a matrix read from the folders (the architecture tests among them), and a step that builds the deliberately broken fixtures and passes only if each fails with the expected rule IDs, and in pull requests rejects added lines in the unmoved-module baseline and any change that weakens the guardrail lists. The path filter includes `.editorconfig` and `.globalconfig`. See [architecture enforcement](architecture/08-crosscutting-concepts/architecture-enforcement.md).

CodeQL, dependency and secret scanning remain repository security controls. A skipped or missing expected security check does not prove the change has passed that check.

## API test connection lifetime

API tests use isolated databases, but disposing an EF context or a test host returns its connections to Npgsql's pools; it does not close those pools. Production-host factories previously retained their pools until collection teardown, while migration helpers and agent hosts called `ClearAllPools`, retiring connections belonging to concurrently running tests as well. Each distinct connection string otherwise permits 100 connections by default against a server whose default total is also 100.

Test hosts now stop before clearing only their own core/ledger pools; database helpers clear only the database being retired. The API server helper and shared migrated databases cap each pool at five connections. The regression `HostConnectionPoolTests` verifies that host disposal removes its idle backend while an unrelated pool retains its backend. These are test lifecycle controls, governed by the contribution checks above and [ADR-0007](architecture/09-architecture-decisions/ADR-0007-use-ef-core-directly-without-generic-repositories.md); production persistence is unchanged.

Full Release API-suite qualification on disposable `pgvector/pgvector:pg17`, with `max_connections=100` and default test parallelism (20 logical processors):

| Measurement | Before | After |
| --- | ---: | ---: |
| Passed / skipped / failed | 1258 / 8 / 0 | 1259 / 8 / 0 |
| Duration | 4 min 29 s | 4 min 39 s |
| Peak simultaneous client connections | 66 | 55 |
| Peak idle client connections | 66 | 54 |
| Peak active client connections | 8 | 5 |
| Peak distinct connected databases | 32 | 24 |

The extra passing test is the lifecycle regression; no existing test was removed or disabled. The intermittent 53300 was not reproduced in this qualification. The observed headroom does not require increasing the helper or CI server's `max_connections`.

To repeat, use a fresh disposable pgvector PostgreSQL server for each revision, supply its administrator string through `DOMUSMIND_TEST_POSTGRES`, and run `dotnet test tests/backend/DomusMind.Api.Tests -c Release`. Use a private temporary directory without inherited setgid permissions for the filesystem tests. Sample the following query every 200 ms during each complete run, excluding the monitoring connection; take each column's maximum independently (the peaks need not coincide):

```sql
SELECT count(*),
       count(*) FILTER (WHERE state = 'active'),
       count(*) FILTER (WHERE state = 'idle'),
       count(DISTINCT datname)
FROM pg_stat_activity
WHERE backend_type = 'client backend' AND pid <> pg_backend_pid();
```

Remove the disposable server and its storage after verification.

## Lighthouse adoption

Lighthouse owns the delivery harness; DomusMind retains its product model, architecture, design, runtime, and approval decisions. The canonical design remains [surface-system.md](design/surface-system.md); the Lighthouse visual profile is integration guidance, not a replacement for product styling. ProductShape, OpenSpec, and ArcShape own their generated integration assets and their respective authorities.

The repository pins Lighthouse 0.13.12, its SDLC 0.24.1, Lighthouse UI 0.2.1, ArcShape 0.4.0, ProductShape 0.31.0, and OpenSpec 1.16.0. An npm override makes Lighthouse resolve the same ArcShape 0.4.0 as the repository; revalidate this override on every Lighthouse or ArcShape upgrade. Run `npm ci --ignore-scripts` and `npm run verify` from the repository root. The published Lighthouse manifest JSON Schema does not yet list the selected `react-web-platform` and `web-bff` profiles even though its catalog and CLI accept them; editors using that schema may report false errors. The projected Lighthouse visual guide describes its own token examples; DomusMind uses its existing [application tokens](../src/web/app/src/styles/tokens.css) and surface system.

The worker harness is pinned to `157c078635ceb17e36a4ff792c072cf02222f7f6` independently of the npm toolchain versions. OpenCode implementation has at most 60 minutes, narrowed by any enclosing delivery deadline; implementation and correction steps allow 150 minutes with a 360-minute job for bounded admission, execution, checks and cleanup. Progress exposes managed command starts and bounded redacted log excerpts; failed-run reports point to runtime, command and candidate evidence. Native worker acceptance remains separate.

The SDLC workflow sources and compiled locks are prepared locally; they do not prove that a runner or automation is active. Workers check out the Lighthouse harness into `.lighthouse-harness/` because DomusMind owns `tools/`. Preserve this change when regenerating workflows and compile them with gh-aw 0.93.2. The label plan is a snapshot: regenerate and review it before any authorized provider write. Automation, runner registration, integration, merge, and deployment require explicit owner approval. The repository has adopted the Lighthouse label catalog and enables `LIGHTHOUSE_AUTOMATION_ENABLED`; an owner-added `refine` label may continue to `implement` after successful refinement, subject to the worker's admission checks and blockers. Implementation creates a draft PR for human review. The router supports completion and the optional native epic controller; Product Change automation remains disabled. Completion preserves the implementation policy and current-head owner review requirements. The implementation policy requires human review, and the declared .NET environment requests disposable PostgreSQL for backend verification.

GitHub Actions may create PRs in this repository while its default workflow permission remains read-only; publishing jobs request their own write permissions. GitHub couples the PR-creation setting with permission for Actions to approve PRs, but Lighthouse does not treat that setting as owner approval or merge authority. A worker-created PR still needs eligible CI. The adopter-owned GitHub App is provisioned by the operator. The GitHub profile declares the five existing required check contexts and the four CI workflows that run on `main`, `lighthouse/epic-*` and immutable `lighthouse/verification-*` pushes. These push workflows have no path filter so native readiness can observe all required checks on the exact integration candidate. Verification pushes never publish application images.

The router also declares Lighthouse issue control for Control Center. Its typed entry permits the repository owner to request `refine` or `propose` for an issue through the existing runner route; `.lighthouse/issue-control.json` binds the declaration to the exact router content. The entry retains the router's existing refinement-to-implementation policy and the separately enforced completion gates. Control Center still needs its own DomusMind repository and runner registration, an authorized GitHub connection, and a real user action to confirm end-to-end operation.

## Epic delivery and implementation environment

For [#235](https://github.com/juangcarmona/domusmind/issues/235), the existing plan is [#237–#244](https://github.com/juangcarmona/domusmind/issues/237). Refine the parent against the accepted Household Assets Product Change before starting delivery. Native delivery uses one shared `lighthouse/epic-235` branch, serial child PRs into that branch, and a final aggregate PR into `main`. Child integration does not publish the application image. Main integration publishes the commit image through `docker-edge.yml`; running installations require their separate update process.

The provider-generated epic workflow requires `LIGHTHOUSE_EPIC_ENABLED=true`, an authenticated refined decomposition, a capacity of one, protected epic/evidence branches, and the provisioned CI App. Installation is preparation, not evidence that native delivery has completed. SDLC 0.24.1 requires an owner review on each current child head and a separate final aggregate decision. It also authenticates bot-created children against retained creation receipts; it cannot adopt the existing owner-created #237–#244. Do not run reconciliation to duplicate those issues or fabricate native markers/receipts. Resolve that provider limitation before reconciling this epic. Until then, parent refinement can produce the technical plan without dispatching a monolithic implementation.

Implementation images are operator-owned Docker images, selected by immutable image ID in the runner's external engine configuration. They are distinct from the DomusMind application image. When repairing a missing image, first inspect it through the runner's Docker daemon, then qualify it through the pinned adapter using `.lighthouse/environment.json`, including a disposable PostgreSQL write/read and cleanup. Preserve model profiles, authentication mounts and unrelated image settings. Re-read the configuration inside the active runner after replacement. A successful preflight does not establish a completed implementation run.

## Development OIDC BFF pilot

`DomusMind.AppHost` starts a local Keycloak container, imports `infra/keycloak-dev/domusmind-dev-realm.json`, and enables the BFF only for the API's Development environment. Open the Vite app at `http://localhost:61546`. The test identities are `developer` and `development-member`, each with the development-only password `DevelopmentOnly123!` and verified emails `admin@domusmind.local` and `member@domusmind.local`. On a fresh database, initialize the application administrator with the first email through the first-run screen before signing in; Aspire creates the second local test account with an unusable random password. Neither identity has production authority.

The browser receives a Secure, HttpOnly, SameSite=Lax cookie that references an in-memory server-side ticket. The ticket store supports one development API process and revokes tickets on logout; this is not a production session-store decision. The API never returns OIDC tokens to the web app; unsafe API requests require a same-origin `Origin` and an antiforgery token. Local token endpoints return 404 in BFF mode. Keycloak asks the user to confirm its own logout because the BFF does not retain an ID token. Vite forwards its public host and scheme from loopback; any remote preview needs an HTTPS reverse proxy and an explicitly registered redirect URI. The current production runtime still uses local JWT; the approved OIDC product contract is tracked for implementation in [issue #281](https://github.com/juangcarmona/domusmind/issues/281). See [ADR-0010](architecture/09-architecture-decisions/ADR-0010-pilot-oidc-bff-in-development.md) for the development pilot.

This document explains how DomusMind is versioned, built, validated, released and operated, which together form the application lifecycle. It does not cover where the software runs or how its parts map onto infrastructure; see the [Deployment View](architecture/07-deployment-view/README.md) for that. The installation guide shipped with every release is [`deploy/README.md`](../deploy/README.md).

## Versioning

DomusMind uses semantic versioning with explicit prerelease lanes. [`release.yml`](../.github/workflows/release.yml) accepts only these shapes:

- `MAJOR.MINOR.PATCH-beta.N` (testing release)
- `MAJOR.MINOR.PATCH-rc.N` (release candidate)
- `MAJOR.MINOR.PATCH` (stable, the intended upgrade target)

| Segment | When it changes |
| --- | --- |
| MAJOR | Breaking upgrade or a required manual action, including breaking schema changes |
| MINOR | Significant capability increment |
| PATCH | Bug fix, UX refinement, packaging or operational hardening |

[`prepare-release.yml`](../.github/workflows/prepare-release.yml) is a manual helper. Given a lane (`beta`, `rc` or `stable`) and a bump (`patch`, `minor` or `major`), it computes the next version from the latest stable tag and the existing lane tags, then writes the version and the `prerelease` flag to the run summary. It does not release anything.

## Image Channels

| Channel | Producer | Tags | Mutability |
| --- | --- | --- | --- |
| Commit build | [`docker-edge.yml`](../.github/workflows/docker-edge.yml), on every push to `main` | `sha-<fullsha>` and `edge` | Commit tag identifies one source revision; `edge` moves |
| Release | [`release.yml`](../.github/workflows/release.yml), manual | `v<version>`, `<version>`, `sha-<shortsha>` | Immutable |

Both channels publish two images with the same tags, `ghcr.io/<owner>/domusmind` (the core, built from [`DomusMind.Api/Dockerfile`](../src/backend/DomusMind.Api/Dockerfile)) and `ghcr.io/<owner>/domusmind-agents` (the agents host of [ADR-0017](architecture/09-architecture-decisions/ADR-0017-platform-containers.md), built from [`DomusMind.Agents.Host/Dockerfile`](../src/backend/DomusMind.Agents.Host/Dockerfile)), each with its own GitHub Actions build cache. Each commit build records the pushed image digests and publishes a `build-<fullsha>` prerelease with the installation zip. It does not deploy to any consumer host. Use `edge` only to test the current tip of `main`. Existing installations pin an exact stable release version. The release workflow never publishes `latest`, `edge` or `MAJOR.MINOR` tags.

## Release Pipeline

`release.yml` runs by `workflow_dispatch` with three inputs: `version` (SemVer without `v`), `prerelease` (boolean) and `summary`. Its jobs are:

1. **Prepare release.** Checks that the run is on `main` and the version is allowed, rejects a tag that already exists locally or on origin, and computes the tag, short SHA, release date and image tags.
2. **Backend validation** and **Web app validation**, which run in parallel. The backend job restores, builds and tests `DomusMind.slnx` in Release. The web app job runs `npm ci` and `npm run build`.
3. **Create tag.** Creates and pushes an annotated `v<version>` tag.
4. **Build and push images.** Generates `src/web/app/src/generated/version.ts` (`APP_VERSION`, `APP_RELEASE_DATE`, `APP_COMMIT_SHA`, `APP_IS_PRERELEASE`) and `release-manifest.json`, then builds and pushes the immutable tags of the core and of the agents host with OCI `source`, `revision` and `version` labels.
5. **Publish GitHub Release.** Validates the maintained Compose file, packages the installation files with [`scripts/package-deploy.sh`](../scripts/package-deploy.sh), then publishes the release with generated notes and the summary. The release assets are `domusmind-deploy-<version>.zip` (the Compose stack, `.env.example`, the PostgreSQL initialisation, the backup scripts and the runbooks), `deploy/README.md` and `release-manifest.json`. The Aspire-generated installation bundle and its `DomusMind.Deployment` project were retired: they could express neither the PostgreSQL initialisation, the agents host nor the backup scripts, and a second copy of every setting was not maintainable.

A release can be traced through the git tag, the GitHub Release, the immutable image tags, the OCI labels and the in-app version metadata. The web app's Settings, About screen shows the version metadata. The backend has no version endpoint and logs no version at startup.

## Warnings policy

Warnings are treated as defects: a warning that reaches CI fails the build.

- .NET: `Directory.Build.props` sets `TreatWarningsAsErrors=true` and runs NuGet audit on every package, direct and transitive, at every severity (`NuGetAuditMode=all`, `NuGetAuditLevel=low`). A vulnerable package is fixed by moving to a patched version; when the vulnerable package is only transitive, pin the patched version in the referencing project with a comment naming the advisory.
- Web app: `npm run lint` runs `eslint . --max-warnings 0`, so unused `eslint-disable` directives and every rule reported as a warning fail the check.
- GitHub Actions: keep every action on a major version that runs on the current Node runtime; a "Node.js is deprecated" annotation is a defect to fix, not to ignore.
- A suppression is allowed only when a fix is impossible. It must be as narrow as possible (one line or one rule, never a blanket `NoWarn` or file-wide disable) and state the reason, the owner and a review date next to it, for example `// eslint-disable-next-line <rule> -- <reason>; owner: <login>; review: <date>`. Review the dated suppressions when the date is reached and remove them once fixed.
- The `react-hooks/set-state-in-effect`, `immutability` and `preserve-manual-memoization` suppressions in the web app are existing code awaiting a refactor; each carries a review date.

## Dependency updates

[`dependabot.yml`](../.github/dependabot.yml) opens one weekly pull request per area with its minor and patch updates, and separate ones for major updates. Packages that must move together, such as `i18next` and `react-i18next`, share a group. Security updates are grouped per area too. Dependabot skips the `lighthouse*` workflows: Lighthouse generates them, so their actions change with a Lighthouse upgrade. It also skips `@juangcarmona/lighthouse-ui`, which is pinned with the other Lighthouse packages.

## CI Workflows

| Workflow | Job (check context) | What it validates |
| --- | --- | --- |
| [`backend-ci.yml`](../.github/workflows/backend-ci.yml) | `backend build` | Aggregating gate over parallel legs: one `backend tests (<project>)` leg per test project (Domain, Application, Api, Infrastructure; each restores, builds and tests only that project, with PostgreSQL 17 as a service and a NuGet package cache) and `backend publish`, which publishes the API as a run artifact. `backend build` always reports; it passes when the legs pass or were skipped and fails when any leg failed or was cancelled |
| [`development-bff-e2e.yml`](../.github/workflows/development-bff-e2e.yml) | `Aspire, Keycloak and Vite browser security journey` | Runs the disposable two-identity OIDC BFF browser journey through Aspire and the Vite proxy (the AppHost build runs alongside the web app install; NuGet packages and Playwright browsers are cached), including forwarded Origin, CSRF, logout revocation and session expiry |
| [`image-postgres-smoke.yml`](../.github/workflows/image-postgres-smoke.yml) | `image postgres smoke` | Builds the release Dockerfile and starts the image with a disposable PostgreSQL database; verifies startup migrations, first-run setup status, API ping and the built SPA, then removes the containers, network and volumes |
| [`release-smoke.yml`](../.github/workflows/release-smoke.yml) | `release smoke` | On pull requests touching `deploy/`, the two Dockerfiles, the agents host or the smoke test, and on demand: runs [`tests/release-smoke/run.sh`](../tests/release-smoke/run.sh), which builds both images, installs the packaged stack, checks health, backs it up with restic, removes every container and volume, restores and checks health and state again. Not a required check |
| [`webapp-ci.yml`](../.github/workflows/webapp-ci.yml) | `webapp build` | `npm ci`, lint, test, build in `src/web/app` |
| [`public-site-ci.yml`](../.github/workflows/public-site-ci.yml) | `Validate Astro site` | Lint, Astro check and build in `src/web/public`; pull requests and candidate pushes |
| [`codeql.yml`](../.github/workflows/codeql.yml) | `Analyze (csharp)`, `Analyze (javascript-typescript)` | CodeQL, both with `build-mode: none` (no traced solution build); also weekly on schedule |
| [`product-ci.yml`](../.github/workflows/product-ci.yml) | `product model` | `prodshape validate`, `prodshape integration update --check` and `prodshape citations verify --provider openspec`, using the root lockfile’s ProductShape version |
| [`throwaway-specs-ci.yml`](../.github/workflows/throwaway-specs-ci.yml) | `throwaway specs` | Fails a pull request that adds a permanent spec, archives a change, or closes an issue whose `openspec/changes/issue-<number>-*` folder is still there |
| [`installation-details-ci.yml`](../.github/workflows/installation-details-ci.yml) | `installation details` | Fails a pull request that publishes a detail of one installation, in a file, a commit message or its description: a private address, or a name of its machines, places or bots. The names are in the `INSTALLATION_WORDS` secret, one regular expression per line, because a list in the repository would publish them |
| [`product-snapshot.yml`](../.github/workflows/product-snapshot.yml) | `product snapshot` | Builds the Product Explorer (`prodshape graph --format html`, `.product/generated/explorer.html`) and keeps it for 30 days as the run artifact `domusmind-product-snapshot.html`, linked from the run summary. On pull requests it also compares the definition with the base branch and keeps one comment with the result (see [Product evidence](engineering-site.md#product-evidence)). It runs on pushes to `main` that touch the model and on pull requests that do |
| [`docs-ci.yml`](../.github/workflows/docs-ci.yml) | `architecture docs` | Checks the ArcShape architecture, links, and citations (`arcshape validate --links --citations`), runs markdownlint over `docs/architecture`, and runs `prodshape citations verify docs/architecture`. Unresolved or tampered citations fail the job. Stale citations only warn |
| [`engineering-site.yml`](../.github/workflows/engineering-site.yml) | `Browser journeys`, `Build Engineering site`, `Publish Engineering site` | Runs generated-data browser coverage against the composed API, web app and PostgreSQL; publishes nightly reports and bounded evidence alongside the landing page, arc42/ADR and ProductShape snapshots. The non-cancelling publisher restores the current site manifest before updating it; see [`docs/engineering-site.md`](engineering-site.md) and [`docs/engineering-e2e.md`](engineering-e2e.md) |

[`public-site-cd.yml`](../.github/workflows/public-site-cd.yml) deploys the public site to Azure Static Web Apps on pushes to `main` that touch `src/web/public`. CI validates PRs; `docker-edge.yml` publishes a commit-addressed image and prerelease distribution on every push to `main`; `release.yml` publishes stable and versioned prerelease images on explicit dispatch.

The image smoke workflow runs on pull requests touching the backend, web app, Docker Compose installation, or the smoke-test workflow itself, and on matching pushes to `main`. It builds from the same [`DomusMind.Api/Dockerfile`](../src/backend/DomusMind.Api/Dockerfile) used by edge and release images. Its credentials and database are generated per run; it never connects to a developer or production database and does not publish the image.

### Required checks and the `changes` gate

Each gated CI workflow above (backend, webapp, public site, CodeQL, product model, product snapshot and architecture docs) starts with a small `changes` job, and its real job is gated on that job's output:

```yaml
jobs:
  changes:      # asks the API which files the pull request touches
  build:
    needs: changes
    if: needs.changes.outputs.relevant == 'true'
```

This looks redundant next to a `paths:` filter, but it is not. A path-filtered workflow reports **no check run at all**, and a required status check that never reports leaves the pull request blocked forever, so a docs-only change could never go green. A job skipped by an `if:` condition does report a check run, with conclusion `skipped`, and that **satisfies** the requirement.

So the `pull_request` triggers carry no `paths:` filter, and the `changes` job reproduces the filter instead. `push` triggers keep their filters, since required checks do not apply there. They also carry no `branches:` filter, so a pull request stacked on another feature branch runs the same checks as one into `main`; `push` triggers keep their branch filters.

Preserve these three consequences:

- Do not remove the `changes` jobs, and do not add `paths:` back to a `pull_request` trigger. Either one re-blocks unrelated pull requests.
- Job display names are the required check contexts, so renaming a job breaks branch protection until the contexts are updated to match. The backend and web app jobs are deliberately named `backend build` and `webapp build`. Both were previously called `build` and collided on a single context.
- **Do not make a required job a matrix.** The backend tests are a matrix, but only behind the plain `backend build` job, which `needs` every leg and runs with `if: always()`, so it is the one required context.
- **Do not turn a gated required job back into a matrix.** A skipped matrix job reports a single check run named after the base job, with no matrix expansion, so the per-leg contexts never report and a required check on them can never be satisfied. This is why CodeQL runs as two jobs, `Analyze (csharp)` and `Analyze (javascript-typescript)`, rather than one matrix over `language`.

The [Lighthouse GitHub profile](../.lighthouse/github.json) lists the required contexts for `main`. The `product model` and `architecture docs` jobs enforce model and architecture validation. Findings for stale citations remain advisory, including in the source and test reports. The `product snapshot` job remains optional.

The product and architecture jobs skip validation after a successful relevance check marks a change irrelevant. A failed relevance check or missing decision fails the corresponding required job.

`required_approving_review_count` is `0`. Pull requests are still required, but GitHub forbids approving your own, so on a solo-maintained repository any non-zero count makes every pull request unmergeable without an admin bypass.

The release workflow repeats the backend and web app validation steps inline rather than calling a reusable workflow.

### Superseded runs and browser journeys

A new push to a pull request cancels the runs of the previous commit in every workflow of the table above. Runs on `main`, scheduled runs and manual runs are never cancelled this way: each has a concurrency group of its own, and the publisher of the Engineering site keeps its queue. In `engineering-site.yml` the jobs that follow the journeys use `!cancelled()`, not `always()`, because an `always()` job survives the cancellation and keeps the newer run waiting. `backend build` keeps `always()`: it is a required check, and a skipped required check would pass.

`Browser journeys` runs on a pull request only when it touches the backend, the web app, the end-to-end tools, the build configuration at the root or the workflows that name the specs. In any other pull request the coverage report uses the published browser results and names their commit. The nightly run and manual runs do not apply this filter.

### Issue closure evidence

The final review records one result per acceptance criterion and links its evidence to the integrated revision. Use a CI run, a permanent test or a recorded acceptance check that actually proves that criterion. Each criterion needs evidence that covers its specific behavior.

Use a regular issue reference from a PR when more criteria remain open. A closing reference in the PR or commit allows GitHub to close the issue on merge, before the final review. Follow-up PRs can merge independently while the issue keeps its remaining criteria visible.

Lighthouse currently closes an issue after a passed final review. The criterion-by-criterion check is part of review. Enforcing the evidence mapping in both automated closure and recovery remains tracked by [#574](https://github.com/juangcarmona/domusmind/issues/574).

## Local Development and Aspire Telemetry

Run the AppHost from the repository root:

```bash
aspire run --apphost src/backend/DomusMind.AppHost/DomusMind.AppHost.csproj
```

The default start runs PostgreSQL, Keycloak, the API, the model stub, the agents host and the Vite web app in Aspire. The local Ollama model is opt-in: set `AppHost:StartOllama` to `true` to also start it; the image and the `llama3.2:3b` model are several gigabytes, so the first start takes minutes. With the default development configuration, agent requests use the model stub. The Dashboard exposes resource health, traces, metrics and logs; the Aspire Server MCP can inspect those signals while the AppHost is running.

### Development databases, credentials and Telegram

The development PostgreSQL server uses the `pgvector/pgvector:1.0.0-pg17` image (pinned: pgvector 1.0.0 on PostgreSQL 17; change the tag in `AppHost.cs` on purpose) and the data volume `domusmind-pgvector-17`. [`infra/dev-postgres/init.sh`](../infra/dev-postgres/init.sh) and [`init.sql`](../infra/dev-postgres/init.sql) run once, when the data directory is first created: they create the roles `domusmind_core` and `domusmind_agents`, the databases `domusmind` and `agents` owned by them, revoke `CONNECT` from everyone else and enable the `vector` extension in `domusmind`. Each role can connect only to its own database. The core connects as `domusmind_core`; the superuser `postgres-password` is used only by pgAdmin and the server itself.

All three passwords are secret Aspire parameters, generated on the first start and kept in the AppHost secrets store (`~/.aspire/secrets/<id>/`), never in the repository. To recreate the roles after changing the init script, delete the `domusmind-pgvector-17` volume (this deletes development data).

### Agents host, model stub and one household request

One command starts every program: the database server, Keycloak, the core (`api`), the model stub (`model-stub`), the agents host (`agents-host`) and the web app. Each program has a health check the dashboard shows (`/health`; Vite answers `/`). The core waits for the stub and Keycloak, the agents host waits for the `agents` database and the core. The stub and the host listen on ports Aspire assigns; the core keeps port 52250 and the web app 61546.

Three more secret parameters are generated on the first start: `agents-client-secret` and `agents-work-token-key` (shared by the core and the host only) and `model-stub-api-key` (shared by the core and the stub only). The host receives no model address and no database other than `agents`; the core selects the stub through `Models__Endpoints__0__*`, so a request can only be answered by an endpoint the core allows. To let the core offer a local Ollama model as well, set `AppHost:AgentsOllamaModel` to a model name (`AppHost:StartOllama` must be `true`).

To ask one question, sign in to the web app with the development member, create a household, then call `POST /api/agent-requests` with `{"text": "..."}` (optionally with an `Idempotency-Key` header of up to 100 characters: a repeat with the same key from the same member returns the first request, even when the text differs: the key identifies the request, not its content, which ADR-0018 accepts) and poll `GET /api/agent-requests/{id}`. The answer starts with `STUB:` and `answeredBy.kind` is `stub`; the core reads that from its own record of the model calls, never from the host. Stop the `model-stub` resource and ask again: the request ends `failed` with `model_unavailable` after about 40 seconds. A test tells a stub from a real model by `answeredBy.kind`.

A development start never reaches Telegram. The AppHost sets `Telegram__Enabled=false` on every project, holds no bot token, webhook or tunnel, and the Telegram transport also refuses to run in the Development environment unless `Telegram:AllowDevelopmentReceiver` is set to `true`. Never set it against a bot that serves a household.

## Installation Configuration

All installation-specific values live in a host-side `.env` next to the compose file and are never committed. Start from [`deploy/.env.example`](../deploy/.env.example).

| Variable | Purpose |
| --- | --- |
| `IMAGE_REGISTRY`, `IMAGE_OWNER` | Where the image is pulled from (default `ghcr.io/juangcarmona`) |
| `VERSION` | Image tag to run. Pin an exact release version |
| `DB_USER`, `DB_PASSWORD` | PostgreSQL superuser, used by the server and the backup scripts |
| `DB_CORE_PASSWORD`, `DB_AGENTS_PASSWORD`, `DB_REMOVALS_PASSWORD` | Passwords of the roles `domusmind_core`, `domusmind_agents` and `domusmind_removals`, each limited to its own database (created on first initialisation by `deploy/postgres/10-init.sh`) |
| `IDENTITY_AUTHORITY`, `IDENTITY_CLIENT_ID`, `IDENTITY_CLIENT_SECRET`, `DOMUSMIND_ORIGIN`, `IDENTITY_SETUP_TOKEN` | Production OIDC sign-in ([ADR-0013](architecture/09-architecture-decisions/ADR-0013-production-oidc-and-explicit-access-binding.md)); the first four are required, the setup token only until the first administrator exists |
| `AGENTS_CLIENT_SECRET`, `AGENTS_WORK_TOKEN_KEY` | Credentials shared by the core and the agents host ([ADR-0022](architecture/09-architecture-decisions/ADR-0022-agents-pull-work-and-use-typed-core-tools.md)); the key needs at least 32 characters |
| `MODEL_CHAT_MODEL`, `MODEL_EMBEDDING_MODEL`, `MODEL_ENDPOINT_NAME`, `MODEL_ENDPOINT_BASE_URL`, `MODEL_ENDPOINT_API_KEY`, `MODEL_ENDPOINT_KIND` | The one OpenAI-compatible endpoint the core offers to agents and knowledge ([ADR-0028](architecture/09-architecture-decisions/ADR-0028-route-every-model-call-through-the-core.md)); defaults to the bundled Ollama |
| `DOMUSMIND_SUBNET`, `DOMUSMIND_GATEWAY`, `AGENTS_HOST_ADDRESS`, `DOMUSMIND_BACKEND_BIND` | The Compose network (default `172.29.240.0/24`), its gateway (default `.1`, trusted for forwarded headers as a proxy on the same host) and the fixed address of the agents host (default `.10`, also trusted); the network itself is not trusted. The bind address of the published port (default loopback) |
| `TELEGRAM_ENABLED`, `TELEGRAM_APPLICATION_BASE_URL`, `TELEGRAM_SUGGESTED_CHAT_ID` | Telegram flags passed to the core; the bot token file is mounted by `telegram.override.yml` |
| `JWT_SECRET` | Signing key of at least 32 characters, generated per installation (`openssl rand -hex 32`) |
| `JWT_ISSUER`, `JWT_AUDIENCE` | Token issuer and audience (default `domusmind`; the audience defaults to the issuer) |
| `APP_PORT` | Host port (default `24365`) |
| `REVERSE_PROXY_KNOWN_PROXIES`, `REVERSE_PROXY_KNOWN_IP_NETWORKS` | Optional comma-separated trusted proxy IPs or CIDR networks, as seen by the app container |
| `REVERSE_PROXY_ALLOWED_HOSTS` | Optional comma-separated allowlist for forwarded host names |
| `SWAGGER_ENABLED` | Whether to expose Swagger in Production (default `false`) |
| `BOOTSTRAP_ADMIN_EMAIL`, `BOOTSTRAP_ADMIN_PASSWORD` | Optional headless bootstrap only; disable it after first run |
| `MICROSOFT_GRAPH_CLIENT_ID`, `MICROSOFT_GRAPH_CLIENT_SECRET`, `MICROSOFT_GRAPH_TOKEN_ENCRYPTION_KEY`, `MICROSOFT_GRAPH_REDIRECT_URI` | Optional Outlook connection. Set all values together; generate the key with `openssl rand -base64 32`, and register the exact HTTPS callback URI in the Microsoft Entra app |
| `MICROSOFT_GRAPH_TENANT_ID` | Optional tenant ID or `common` (default) for Outlook authorization |

When Outlook is enabled, the API fails before database migrations if its client credentials, exact callback URI or 32-byte Base64 encryption key are invalid. Keep the encryption key stable across restarts and back it up with the database. Changing it makes existing Outlook token caches unreadable and requires each affected member to reconnect.

PostgreSQL requirements of the Knowledge and Removals modules: the server must offer the `vector` extension ([ADR-0021](architecture/09-architecture-decisions/ADR-0021-build-knowledge-on-dotnet-libraries.md)), and the removal ledger needs a database named `removals` of its own ([ADR-0027](architecture/09-architecture-decisions/ADR-0027-keep-removals-in-a-core-wide-ledger.md)), given to the API as `ConnectionStrings__removals`; the API refuses to start without it. `deploy/docker-compose.yml` therefore uses the `pgvector/pgvector:pg17` image and, on first initialisation, creates the roles and the three databases (`domusmind` with the `vector` extension, `agents`, `removals`) through `deploy/postgres/10-init.sh`. Module schemas are created by the core's migrations at start and the agents host migrates its own database. The first household installation starts empty: nothing is migrated from an earlier volume. CI runs its PostgreSQL services on the same image.

The Outlook OAuth hardening migration clears token caches and cached access tokens created by older versions, which stored them without authenticated encryption. The connection records, selected calendars and imported entries remain. After upgrading, each member must authorize the same Microsoft account again; DomusMind replaces credentials on the existing connection and preserves its calendar data. This is a one-time reconnect requirement, not a database restore requirement.

## Update Flow

1. Read the release notes and the migration notes.
2. Back up the database (see below).
3. Update `.env` if the release requires it, and set `VERSION` to the target release.
4. Run `docker compose pull`, then `docker compose up -d`.

EF Core migrations run automatically when the application starts. Schema changes are additive by default, and a breaking schema change requires a MAJOR release with explicit upgrade notes.

## Backup and Restore

Persistent state is three PostgreSQL databases (`domusmind`, `agents` and the removal ledger `removals`), the `documents` volume and the `data_protection_keys` volume. [`deploy/backup/`](../deploy/backup/) holds a generic, scripted backup and restore built on restic: logical dumps of each database, the ledger as a snapshot of its own, the two volumes as archives, all encrypted and versioned in a repository whose target the operator provides (the second home over the private network). With the family files overlay, the core manifest identifies a separate plaintext archive of the entire family root by SHA-256 ([ADR-0030](architecture/09-architecture-decisions/ADR-0030-store-family-files-on-a-configured-filesystem.md)). `backup.sh run` takes a full copy and applies retention, `backup.sh ledger` copies only the ledger and is meant to run often, and `restore.sh` restores in the order ledger, databases, volumes and family files, then starts the stack so the core reconciles against the ledger ([ADR-0027](architecture/09-architecture-decisions/ADR-0027-keep-removals-in-a-core-wide-ledger.md)). The runbook is in [`deploy/README.md`](../deploy/README.md#backup-and-restore) and the deployment view in [section 07](architecture/07-deployment-view/README.md#backup-and-restore).

Never restore the core databases with a cluster-level or point-in-time method; do not copy the `postgres_data` volume as a backup. [`tests/release-smoke/run.sh`](../tests/release-smoke/run.sh) proves the whole flow with synthetic data (install from the packaged files, health, backup, wipe, restore, health and state).

## Operational Rules

- Pin exact versions in installations. `edge` is for testing only.
- Releases come only from `release.yml` on `main`. Release tags are never reused or moved.
- Every release has release notes, plus migration notes when it changes the schema.
- Back up before every upgrade (`deploy/backup/backup.sh run`).
- Keep the runtime to one core instance, one agents host and one PostgreSQL server. Aspire is for development only.
- Secrets live only in the host `.env`, GitHub Actions secrets or local user secrets.
- Put an HTTPS reverse proxy in front of any installation that is reachable beyond the local network.

The upgrade installs the published SDLC 0.24.0 daily-maintenance workflow through the managed upgrade route. Manual `housekeeping: true, dry_run: true` inspection retains native coverage evidence without requesting recovery. Repository variables control activation; existing completion, Product Change and recovery authority are preserved. The adopted provider check records bundled ProductShape 0.26.1 separately from the direct toolchain.

## Google Calendar configuration

Configure a dedicated delegated OAuth web client with Google Calendar API enabled. Set
`GOOGLE_CALENDAR_CLIENT_ID`, `GOOGLE_CALENDAR_CLIENT_SECRET` and
`GOOGLE_CALENDAR_REDIRECT_URI` in the deployment environment. The redirect must be
the exact DomusMind HTTPS URL ending in `/settings/oauth/google-calendar/callback`.
DomusMind encrypts the refresh token and consent verifier with ASP.NET Core Data Protection.
Preserve the application’s existing key store across restarts. An empty Google Calendar
configuration leaves the connection flow unavailable.

## Telegram operator activation

The optional [Telegram runbook](../deploy/README-telegram.md), [Compose overlay](../deploy/telegram.override.yml) and [protected configuration example](../deploy/telegram.env.example) implement the accepted API-hosted receiver/publication placement. The redacting Compose checker runs in Lighthouse foundation verification. Enabling the operator flag grants no household authority; actual pairing, own proofs, manager audience/permission and separate job enablement remain application controls. Installed health, connected bot acceptance and genuine device receipt must be recorded separately.

## Production OIDC cutover

Production requires the [OIDC runbook](../deploy/README-identity.md); its settings are read from the private `.env` by the maintained Compose file. The legacy local-password bootstrap described above applies only to development or pre-cutover versions. Do not remove the working installation until genuine owner MFA, explicit existing-account binding, DNS/TLS and browser acceptance are qualified. The production image runs as UID/GID 1000; persistent Data Protection keys and mounted private configuration must be readable by that identity.
