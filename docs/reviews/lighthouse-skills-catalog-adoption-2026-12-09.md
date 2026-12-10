# Lighthouse skills catalog adoption

## Selected published release

The requested Lighthouse `0.15.0` and SDLC `0.32.0` are still unpublished. The compatible published pair is CLI `@juangcarmona/lighthouse@0.15.1` and SDLC `@juangcarmona/lighthouse-sdlc@0.33.0`; both resolve UI `@juangcarmona/lighthouse-ui@0.2.2`. The CLI pins ProductShape CLI `0.26.1`, which is aligned with DomusMind's installed ProductShape integration. DomusMind retains ArcShape `0.4.0` and OpenSpec `1.16.0`. All package versions are exact in `package.json` and `package-lock.json`.

The CLI and SDLC tarballs publish from gitHead `3521281334a4041270d7db3986373a2c3402fe24`, four commits ahead of and containing Lighthouse PR #800 merge `78dddc9f4f0f99f4b1b75580fc3349ab4b119a7a`. The release's catalog declares `juangcarmona/skills` repository ID `1480468681`, revision `9e712556cf157527961038f8962f81e909df1c44`, 18 skills, 70 resource files, and MIT license files for all 18. Tarball integrity matched npm metadata; each catalog resource matched its upstream Git blob and declared SHA-256. No temporary tarball was installed.

## Migration and preserved project policy

The managed upgrade added `.lighthouse/skills.json`, adopted all 18 methods and their resources/licenses, and projected the Lighthouse audience-guidance and repository-preparation compositions. It updated the Lighthouse projections and manifest without removing old skills or unmanaged files. `AGENTS.md` is not rewritten by the upgrade; it was reviewed separately. DomusMind's ProductShape model remains under `docs/product/model/`; ArcShape remains authoritative for `docs/architecture/`; UI guidance remains subordinate to `docs/design/surface-system.md` and the existing app tokens. The .NET, React web, authenticated BFF, identity/data boundaries, ProductShape citations, diagrams, lifecycle gates and profile selections remain in force. No database or service changes were made. No `juangcarmona/agent-toolkit` content was installed, loaded, followed or restored.

Command wrappers remain compositional: `review-pr` reviews candidate PRs, while `/review` retains integrated-delivery closure. Lighthouse lifecycle contracts and selected profiles remain in place. UI and writing skill references were reviewed alongside the new `write-for-llms`, `write-like-human`, `write-maintainable-code` and `design-interfaces` methods.

## Workflow harness pin: blocked on policy reconciliation

The existing workflows contain 48 references to harness revision `157c078635ceb17e36a4ff792c072cf02222f7f6`. The package-owned installer/compiler previewed revision `3521281334a4041270d7db3986373a2c3402fe24`, but its generated diff also changes operational policy: router cadence from 5 to 30 minutes, artifact retention from 14 to 90 days, adds manual recovery inputs/paths and resource-consumption variables, and changes workflow subscriptions and client-control conditions. Those are beyond an immutable revision pin and cannot be accepted as a routine regeneration while preserving the requested opt-ins, pauses, permissions and consumption limits. The preview was compiled only in an isolated temporary fixture; no generated workflow or lock was copied into the repository and no automation was activated. The old harness pin remains pending a package-owner option or a separately reviewed policy reconciliation.

## Verification

- `npx --no-install lighthouse upgrade --scope all --apply` completed without conflicts or managed-file removals.
- `npx --no-install lighthouse verify` passed.
- A second `npx --no-install lighthouse upgrade --scope all --dry-run` showed the adopted catalog and projections unchanged, demonstrating migration idempotence.
- Release metadata, tarball integrity, gitHead, catalog revision, resource hashes and licenses were checked against npm and upstream Git.
- `env -u DOMUSMIND_TEST_POSTGRES -u SOFA_TEST_DATABASE npm run verify` passed: foundation/architecture, .NET build and tests (866 passed; 3 PostgreSQL integration tests skipped because no isolated test database was configured), web build/lint/tests (62 passed; 44 existing lint warnings), public site build (35 pages; Node/npm engine warnings), and ProductShape/OpenSpec validation (1,145 citations current, 0 stale/tampered/unresolved). Existing low-confidence ProductShape draft warnings remain. Dependency audit warnings were reported by npm and .NET restore; no dependency remediation was included in this catalog change. Markdown lint passed for AGENTS.md, docs/devops.md and this report.

Package installation and local validation do not establish worker adoption, CI success on the final PR head, merge, publication, deployment or user acceptance. This change does not merge, publish, deploy or activate automation.
