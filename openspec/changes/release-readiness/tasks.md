# Tasks

<!-- pdac-scope: none reason="Procedural implementation checklist for the release readiness change; behaviour is in the spec delta." -->

## 1. Images and stack

- [x] 1.1 Dockerfile for the agents host; documents directory (0700) in the core image.
- [x] 1.2 `agents-host` forwards the core origin (`Core:Origin`), with a unit test.
- [x] 1.3 `deploy/docker-compose.yml`: pgvector, three roles and databases, agents host, model gateway, OIDC, documents volume, Telegram and Graph pass-through, health checks; identity overlay folded in.
- [x] 1.4 `deploy/postgres/10-init.sh`, `.env.example`, external-interpreter override.

## 2. Backup and restore

- [x] 2.1 `deploy/backup/` scripts (restic): `init`, `run`, `ledger`, `verify`; `restore.sh` in ledger, databases, volumes, start order.
- [x] 2.2 `tests/release-smoke/run.sh` and the `release smoke` workflow.

## 3. Pipeline and debt

- [x] 3.1 Edge and release workflows build and tag the agents image and publish the installation archive (`scripts/package-deploy.sh`).
- [x] 3.2 Retire `DomusMind.Deployment` and the Aspire bundle; delete `nginx.conf.template`; close the Graph and release-tag rows of section 11.

## 4. Documentation and validation

- [x] 4.1 Update section 07, section 11, `docs/devops.md`, `deploy/README.md`, `README-identity.md`.
- [x] 4.2 `evidence.md`; build with 0 warnings, targeted tests, the release smoke, ProductShape, OpenSpec, ArcShape and markdownlint checks.
