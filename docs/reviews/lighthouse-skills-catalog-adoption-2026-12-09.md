# Lighthouse skills catalog adoption: release blocker

## Decision

The catalog migration is blocked on a published Lighthouse release. Do not install
temporary packages, remove local skills, update generated workflow locks, or apply
the migration until a compatible published pair includes the reviewed catalog and
the adopter upgrade described by Lighthouse PR #800.

## Verified baseline

This inventory is from `juangcarmona/domusmind` `main` at
`f1b31eefb9ff9d8b03614a876c628a8afe62d708` (GitHub repository ID `1176806574`).
The reference checkout had unrelated local changes; this assessment used an
isolated worktree.

| Area | Current state | Adoption constraint |
| --- | --- | --- |
| Package manager | npm; root `package.json` and `package-lock.json` | Keep all Lighthouse packages as exact `devDependencies`; use npm to update both manifests. |
| Lighthouse | CLI `0.13.12`, SDLC `0.24.1`, UI `0.2.1` | Do not change UI without a documented compatibility requirement. |
| Integrations | ProductShape `0.26.1`, ArcShape `0.4.0`, OpenSpec `1.16.0` | Their generated files and integrations remain provider-owned. |
| Manifest | `lighthouse.json` pins CLI, SDLC and UI; profiles are `dotnet-backend`, `react-web-platform`, `web-bff`, `visual-theme` | Preserve these profiles and the .NET, React, BFF, authentication and data boundaries. |
| Upgrade ownership | `.lighthouse/upgrade.json` records CLI `0.13.12`, baseline `0.1.0`, and managed files | Keep this record; do not delete it to force adoption. |
| Skill ownership | `.lighthouse/skills.json` is absent on `main` | The documented upgrade treats missing ownership state as an adoption gap. No local skill may be removed without valid recorded ownership and matching hashes. |
| Commands | `.lighthouse/commands.json` points to CLI `0.13.12` and SDLC `0.24.1`; local `.claude/commands/` contains ProductShape and OpenSpec commands | Keep wrappers compositional. `review-pr` handles a candidate; `/review` retains integrated-delivery closure. |
| Local guidance | Root `AGENTS.md`, `.agents/skills/` and `.claude/skills/` contain DomusMind, ProductShape, OpenSpec and ArcShape guidance | ProductShape owns product intent; ArcShape owns architecture artifacts. The supplied prohibition on `juangcarmona/agent-toolkit` and its copies remains in force. |
| Workflow harness | 16 Lighthouse SDLC workflow source/lock files contain 48 references to harness revision `157c078635ceb17e36a4ff792c072cf02222f7f6` | Update source through the owning Lighthouse installer/compiler and regenerate locks; preserve opt-ins, pauses, permissions and consumption limits. Package installation alone does not deploy a worker harness. |
| Worker maintenance | `.github/workflows/lighthouse-worker-maintenance.yml` installs SDLC `0.24.1` | Change only through the owning workflow/package update path; do not activate automation. |

The project's checks are defined in the root scripts: `verify:foundation`,
`verify:dotnet`, `verify:web`, `verify:public`, `verify:product` and `verify`.
The backend test script accepts an explicit PostgreSQL test connection; this
blocked assessment did not restart or reconfigure shared PostgreSQL.

## Release and catalog evidence

- Lighthouse PR [#800](https://github.com/juangcarmona/lighthouse/pull/800) is
  still open and draft at `d35e7fdc05191bc3df6394853751ca554eab4278`.
- The requested `@juangcarmona/lighthouse@0.15.0` and
  `@juangcarmona/lighthouse-sdlc@0.32.0` both return npm `E404`.
- The current registry dist-tags are CLI `0.14.1` and SDLC `0.31.0`. Both tarballs
  were fetched for inspection only (not installed); their SHA-512 digests match
  npm's published integrity values. Both report `gitHead`
  `98296632d642fe7587b7d9f61abc1f8090d8ff07` (`chore: Version Packages (#795)`,
  2026-12-06), which does not contain PR #800. Their tarballs contain neither the
  18 adopter methods nor the `lighthouse-audience-guidance` and
  `lighthouse-repository-preparation` compositions. They are not substitutes.
- The prepared source revision `juangcarmona/skills@9e712556cf157527961038f8962f81e909df1c44`
  contains 18 methods, 70 resource files, and a `LICENSE` for every method. All
  18 license files are MIT. The sorted path/content SHA-256 manifest is
  `e954839d98f4a4f60231e8e0661a3a7993c3048cee7e539f2bf023c643a82909`.
  The methods are `analyze-problem`, `assess-readiness`, `create-pr`,
  `design-architecture`, `design-interfaces`, `design-software`,
  `improve-process`, `manage-product`, `plan-quality`, `prepare-repo-for-ai`,
  `propose-code-security-guardrails`, `refine-backlog`,
  `review-code-security`, `review-pr`, `verify-change`, `write-for-llms`,
  `write-like-human` and `write-maintainable-code`.
- The candidate pair's published tarball SHA-512 digests are respectively
  `6CEHC6cBYAKqDGJOgj6OjikcwerjuwRBg0UkHsdlA+SU8hI1R4sVDwmllKotO873A1716hTX/s0hzt8x4l1I1Q==`
  and
  `VFSyi7px1wVanRqUO8+2xAwWzKsn5rSdgVaGwyV92vCKvSOA8+zu0hfbFYotHVJ5UXvlxw617kc1tfASuspqhA==`.
  Integrity passing proves those tarballs match the registry metadata; it does
  not make their contents suitable for this migration.

The published CLI `0.13.12` dry run reports the same package and baseline, with
no catalog migration. `lighthouse verify` passes for that existing baseline.
Neither result validates adoption or idempotence of the unpublished migration.

## Adoption plan once a valid release exists

1. Recheck repository/package identity and inspect npm publication metadata,
   tarballs, integrity, `gitHead`, package contents, source revision, every
   resource hash and license. Require the release to include the reviewed
   catalog and migration from PR #800; pin exact compatible versions.
2. Use npm to update the existing dev dependencies and lockfile. Inspect
   transitive changes; keep UI and provider versions unless release compatibility
   requires a documented update.
3. Keep `lighthouse.json` and `.lighthouse/upgrade.json`. Run the local binary's
   all-scope dry run, review each conflict and reconcile only with recorded
   ownership evidence. Do not force adoption by deleting ownership state.
4. Apply only a valid plan, then run `lighthouse verify` and another all-scope
   dry run. Verify `.lighthouse/skills.json`, all packaged resources and hashes,
   and both compositions. The second dry run must show no remaining catalog
   changes.
5. Review and update local references to `write-for-llms`, `write-like-human`,
   `write-maintainable-code` and `design-interfaces`. Preserve ProductShape,
   ArcShape, lifecycle contracts and local guidance. Reconcile retired resources
   only when recorded ownership and hashes match; never remove global skills or
   unowned files.
6. Update harness references through the owning installer/compiler to an
   immutable published revision, regenerate generated workflow locks, and
   inspect the diff for preserved opt-ins, pauses, permissions and consumption
   limits. Worker adoption remains a separate operator action and is outside
   this change.
7. Re-read all six project verification scripts and run applicable checks with
   isolated fixtures. Do not restart shared PostgreSQL. Report source checks,
   CI, merge, package publication, deployment, worker adoption and connected-user
   acceptance as separate states.

## Checks run for this blocker report

- `npm ci --ignore-scripts`: passed using the existing lockfile; npm reported six
  existing audit findings (2 moderate, 2 high, 2 critical).
- `npx --no-install lighthouse upgrade --scope all --dry-run`: passed for the
  existing `0.13.12` baseline; no catalog migration was proposed.
- `npx --no-install lighthouse verify`: passed for the existing baseline.
- `npm run verify:foundation`: passed, including Lighthouse verification,
  architecture diagram freshness (16 PNG diagrams), and ArcShape citations.
- `npm run verify:dotnet`: build passed; 866 tests passed and the 3 PostgreSQL
  tests skipped because no test database was configured. Existing NuGet
  vulnerability warnings were reported.
- `npm run verify:web`: build, lint and all 62 tests passed. Lint reported 44
  existing warnings and no errors; npm reported 12 audit findings.
- `npm run verify:public`: build passed for 35 pages; npm reported engine
  compatibility warnings for Astro and sitemap with the installed npm 9.2.0,
  plus one moderate audit finding.
- `npm run verify:product`: passed; 1,145 citations were current, with no stale,
  tampered or unresolved citations. Existing `PRODUCT111` low-confidence draft
  warnings remain. Product Explorer generation completed.
- `markdownlint-cli2@0.23.3` on this report: passed with 0 issues.
- No apply or catalog-migration idempotence claim was possible. No merge, release,
  deployment, worker activation or runtime acceptance was performed.
