# Proposal

<!-- pdac-scope: cited -->

## Why

Epic [#442](https://github.com/juangcarmona/domusmind/issues/442) integrates the platform into one product. On 26 December 2026 the owner decided to ship the first household release without Nextcloud, so documents stay on DomusMind's own volume, and to start with no data to migrate. The maintained Compose stack still described the earlier platform: it started only the core, created only the `domusmind` and `removals` databases, had no agents host (the agents host had no image at all), passed no model gateway or agents credentials, and could not start in Production without a private overlay. Backups were a manual `pg_dump` of one database. This change makes a fresh `docker compose up` give a working installation of the current `main` and adds an encrypted, versioned, scripted backup and restore that follows the restore order of ADR-0027.

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->

<!-- pdac:cite id="QR-PLATFORM-RECOVERY" digest="sha256:71c71b3216c6f51bfeb8a98b26119192a4eb4cd04b648b0ca9f478658ddbc943" -->

No Product Change is needed: the product model already states the recovery behaviour. Behaviour of the deployment is specified in this change's spec delta.

## What Changes

- `deploy/docker-compose.yml` runs `postgres` (pgvector), `domusmind`, a new `agents-host` and the optional local models. A first-start script creates one role and one database per program (`domusmind`, `agents`, `removals`) and the `vector` extension; module schemas come from migrations at start.
- A new image `domusmind-agents` ([`DomusMind.Agents.Host/Dockerfile`](../../../src/backend/DomusMind.Agents.Host/Dockerfile)) is built and published beside the core under the same tags by the edge and release workflows.
- The Compose file now carries Production sign-in (`oidc-bff`), the model gateway endpoint, the agents credentials, the documents volume, Telegram flags and the Microsoft Graph settings. The identity overlay is folded into it and removed.
- The agents host sends the core's HTTPS origin as forwarded headers (`Core:Origin`), and the core trusts the Compose network, so the host can use the internal address while the Production origin boundary stays unchanged.
- `deploy/backup/` adds restic-based `backup.sh` and `restore.sh`: separate logical dumps of each database, the removals ledger as its own snapshot, the Data Protection keys and documents volumes, encrypted and versioned, restoring ledger first, then databases, then volumes, then starting the stack.
- `tests/release-smoke/run.sh` and the `release smoke` workflow install from the packaged files and images built from the checkout, back up, wipe every volume, restore and compare health and state.
- The release and edge workflows ship `domusmind-deploy-<version>.zip` built by `scripts/package-deploy.sh`. The Aspire-generated installation bundle and `DomusMind.Deployment` are removed: they could not start current `main`.
- Section 07, section 11, `docs/devops.md` and the deploy READMEs describe the above. The orphaned `nginx.conf.template` is deleted and the stale rows about Graph pass-through and release tags are closed.

## Open gaps at proposal time

- The documents deletion ledger does not feed the removals ledger, so a document deleted after a backup returns on restore (section 11).
- The ledger shares the PostgreSQL server with the core databases; the backup keeps it apart, the topology does not.
- No timed restore on the second home and no supervised power-off have been done; the real target, passphrase custody and schedule are operator inputs.
- The edge and release workflows changes have not run on GitHub.
