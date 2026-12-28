# Evidence

<!-- pdac-scope: none reason="Execution evidence for a deployment change; product behaviour is unchanged." -->

## What was checked against the code

- The agents host had no image and the core Production origin boundary ([`ProductionOriginBoundary.cs`](../../../src/backend/DomusMind.Api/Auth/ProductionOriginBoundary.cs)) answers 421 to any request that is not HTTPS for `Bff:Origin`. The agents host therefore sends `X-Forwarded-Proto` and `X-Forwarded-Host` for `Core:Origin`, and the core trusts the Compose subnet. The release smoke shows the host's token exchange and long-polling `ClaimWork` succeeding against the Production core.
- The Aspire bundle (`DomusMind.Deployment`) passed only `ConnectionStrings__domusmind`, while the core refuses to start without `ConnectionStrings__removals`; it was retired.
- The document store accepts only a private (0700) directory owned by the app; the core image creates `/var/lib/domusmind/documents` that way and the volume inherits it.
- The removals schema is `removals` inside the `removals` database (`removals.records`, history table `removals."__EFMigrationsHistory"`).

## Release smoke (`tests/release-smoke/run.sh`)

Run on this branch after merging `origin/main` (which includes the Family module move, #509), with both images built from the checkout and restic taken from `restic/restic:0.18.1`: passed. It proved, with synthetic data only:

1. `docker compose config` names a missing required value.
2. From the packaged files, `docker compose up -d --wait` brings `postgres`, `domusmind` and `agents-host` to healthy; the three databases exist, `vector` is installed in `domusmind`, module schemas and the `agents` and `removals` histories exist, and the agents role cannot connect to the core database.
3. Setup initialisation through the Production origin boundary answers 201 and the household reports initialised.
4. `backup.sh init`, `run`, `ledger` and `verify` give one `core` and two `ledger` snapshots, and a marker text in the documents volume appears nowhere in the repository (encrypted).
5. Every container and volume is removed; `restore.sh` restores in ledger, databases, volumes order and starts the stack; all services are healthy, the household is still initialised, the ledger record exists, the core table set is the same, and the documents and Data Protection volumes have identical checksums, modes and owners.

## Other checks

- `dotnet build DomusMind.slnx -c Release -m:1 --disable-build-servers -nodeReuse:false`: succeeded, 0 warnings, 0 errors.
- `dotnet test tests/backend/DomusMind.Agents.Host.Tests --filter CoreOriginHeadersTests`: 4 passed.
- `shellcheck` (stable image) on `lib.sh`, `backup.sh`, `restore.sh` and `run.sh`: clean apart from one style note on an empty assignment.
- ProductShape `validate`: 0 errors (4 existing warnings); `citations verify --provider openspec`: 1094 current, 0 stale, only PRODUCT069 (OpenSpec CLI not on `PATH`, environmental); `citations verify docs/architecture`: current; `openspec validate --all`: 49 passed; `arcshape validate --links`: valid; markdownlint-cli2 0.23.3 on the changed files: 0 issues.

## Not done here

- No deployment to any machine, no provider change, no push of images. The edge and release workflow changes have not run on GitHub.
- No restore on another machine, no supervised power-off, no scheduling of the backups (section 11).
