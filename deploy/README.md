# DomusMind - household installation

DomusMind runs as a Docker Compose stack of one host:

| Service | Purpose | Image |
| --- | --- | --- |
| `postgres` | The three databases: `domusmind` (core), `agents` (agents host) and `removals` (the removal ledger, [ADR-0027](../docs/architecture/09-architecture-decisions/ADR-0027-keep-removals-in-a-core-wide-ledger.md)) | `pgvector/pgvector:pg17` |
| `domusmind` | The core: web app, API, sign-in, Telegram, knowledge, the model gateway | `domusmind` |
| `agents-host` | The agents ([ADR-0017](../docs/architecture/09-architecture-decisions/ADR-0017-platform-containers.md)); it only calls the core | `domusmind-agents` |
| `ollama`, `ollama-model` | Optional local model server and its one-shot model download | `ollama/ollama` |

The core and the agents host are released together under the same tag. A fresh `docker compose up -d` creates the roles, the three databases and the `vector` extension, and the core's migrations create every module schema at start. The install starts empty.

## Prerequisites

- Docker Engine 24+ with the Compose plugin (`docker compose version`), on a host that restarts Docker at boot.
- An external OIDC provider with MFA and an HTTPS reverse proxy you operate: DomusMind serves plain HTTP and refuses any other origin in Production. See [the identity runbook](README-identity.md).
- Disk and memory for the local models when you keep Ollama (`llama3.2:3b` and `nomic-embed-text` are downloaded on first start), or an OpenAI-compatible endpoint you operate.
- For backups: `restic`, Python 3 and `flock` on this host and a reachable target (see [Backup and restore](#backup-and-restore)).

## Install

```bash
# 1. Download domusmind-deploy-<version>.zip from the GitHub Release and unpack it into an operator-owned directory.
#    Keep that directory readable and traversable by others (0755): the PostgreSQL container reads postgres/10-init.sh
#    from it. Only .env is private.
cp .env.example .env && chmod 600 .env

# 2. Edit .env. Every value marked REQUIRED must be set: VERSION (an exact release without the leading v), the four
#    database passwords, the OIDC settings, JWT_SECRET, AGENTS_CLIENT_SECRET and AGENTS_WORK_TOKEN_KEY.
#    Generate secrets with: openssl rand -hex 32

# 3. Check the resolved configuration, then start.
docker compose config --quiet
docker compose up -d --wait

# 4. Route the HTTPS frontend to http://127.0.0.1:${APP_PORT}, open DOMUSMIND_ORIGIN and complete the first-run setup
#    with the private IDENTITY_SETUP_TOKEN (see README-identity.md). Remove the token afterwards.
```

`docker compose ps` reports the health of every service: `postgres` (`pg_isready`), `domusmind` (the image probes `/api/system/ping`), `agents-host` (the image probes `/alive`) and `ollama`. The compose file passes through the sign-in settings, Telegram flags, Microsoft Graph settings, the model gateway and the agents credentials; nothing needs editing in `docker-compose.yml`.

### Family files on a host filesystem

Append `:docker-compose.family-files.yml` to `COMPOSE_FILE` and set `DOMUSMIND_FAMILY_FILES_DIR` to the absolute path of the mounted family filesystem. This setting moves the family file bytes. The PostgreSQL databases, application keys and document access snapshots stay in the Compose volumes.

On the Docker host, confirm the expected filesystem with `findmnt --mountpoint "$DOMUSMIND_FAMILY_FILES_DIR"` before creating `.domusmind-family-files` at its root. Keep the root private and writable by UID/GID 1000. On exFAT, the mount options must provide directory mode `0700` and file mode `0600`. Set the path and the mount marker in the deployment. DomusMind creates `common`, `input`, `output` and `users` only when the marker is present.

Managed PDFs go under `common` with their existing household and revision IDs. Access still comes from the document record. Personal directories follow the household member's display name and stable member ID. Files placed directly in those directories or in `input` are outside the current document intake workflow.

For a fresh deployment, point the candidate at a dedicated test directory on the filesystem first. Follow [Backup and restore](#backup-and-restore) and qualify an off-host restore before switching production storage.

In a single-household installation, managers can move the four family-files directories to an empty folder within the mounted root under **Settings → Household → Family storage**. A blank folder selects the mounted root itself. DomusMind resumes an interrupted move before reopening the files. To use a different disk or host mount, change the deployment configuration. Move the folders back to the mounted root before downgrading to a version that always reads from that root.

### Models

The core is the only caller of models ([ADR-0028](../docs/architecture/09-architecture-decisions/ADR-0028-route-every-model-call-through-the-core.md)). By default it uses the bundled Ollama server through its OpenAI-compatible API: `MODEL_CHAT_MODEL` answers agents and `MODEL_EMBEDDING_MODEL` feeds knowledge search. To use another OpenAI-compatible gateway or server instead, start with the override and set the endpoint in `.env`:

```bash
# in .env
COMPOSE_FILE=docker-compose.yml:docker-compose.external-interpreter.yml
MODEL_ENDPOINT_BASE_URL=http://gateway.example:8080/v1
MODEL_ENDPOINT_API_KEY=...
MODEL_CHAT_MODEL=...
MODEL_EMBEDDING_MODEL=...
MODEL_EMBEDDING_DIMENSIONS=...
MODEL_EMBEDDING_REVISION=...
```

Set the dimension to the local model's output size. The index records the model alias, dimension and revision together. Set a new revision whenever the weights or preprocessing behind an unchanged alias change. DomusMind cannot detect that retargeting through the OpenAI-compatible API.

A non-empty index from an older release has no recorded profile. On first upgrade with this check, or after a profile change, semantic reads and index writes stay unavailable until an explicit rebuild. Existing explicit text-only queries remain subject to normal permissions. An empty index records the current profile on its first successful write.

Rehearse this change on isolated database and file copies using the target image and local embedding endpoint. Back up the original data before the deployment. With the API and agents stopped, run the target image against the copied databases using its normal configuration:

```bash
docker compose stop agents-host domusmind
docker compose run --rm domusmind --rebuild-knowledge-index
docker compose up -d domusmind agents-host
```

The rebuild clears derived passages and source registrations, reapplies the removal ledger and queues admitted current versions again through discovery when native indexing is enabled. Wait for indexing, then verify an authorized source is found and a withdrawn source stays absent. Keep the previous image and matching model profile with the original backup for rollback.

The update that removes Inbox deletes its tables. A backup made before it keeps them. New note creation uses Agenda and does not require an interpreter.

### Reverse proxy and trust

The container listens on HTTP port 8080, published on `${DOMUSMIND_BACKEND_BIND}:${APP_PORT}` (loopback by default). The core trusts forwarded headers only from the agents host, which has a fixed address on the Compose network (`AGENTS_HOST_ADDRESS`, default `172.29.240.10`), and from the network gateway (`DOMUSMIND_GATEWAY`, default `172.29.240.1`), which is how a proxy on the same host appears; no other container on the network is trusted. The agents host reaches the core by its internal address while addressing the public origin. Add proxies that reach DomusMind from elsewhere with `REVERSE_PROXY_KNOWN_PROXIES` or `REVERSE_PROXY_KNOWN_IP_NETWORKS`, and set `REVERSE_PROXY_ALLOWED_HOSTS` to the host name of `DOMUSMIND_ORIGIN`. If `DOMUSMIND_SUBNET` collides with a network you use, choose another before the first start and set `DOMUSMIND_GATEWAY` and `AGENTS_HOST_ADDRESS` inside it. Do not trust a network that includes untrusted clients.

The proxy must overwrite `X-Forwarded-For`, `X-Forwarded-Proto` and `X-Forwarded-Host`, pass `text/event-stream` responses without buffering and redirect HTTP to HTTPS:

```nginx
location / {
    proxy_pass http://127.0.0.1:24365;
    proxy_set_header Host $host;
    proxy_set_header X-Forwarded-For $remote_addr;
    proxy_set_header X-Forwarded-Proto $scheme;
    proxy_set_header X-Forwarded-Host $host;
    proxy_buffering off;
}
```

Swagger UI is off by default in Production. Set `SWAGGER_ENABLED=true` only on a trusted network.

## Optional integrations

- **Telegram.** `TELEGRAM_ENABLED` defaults to `false`. Enable it only after the [Telegram runbook](README-telegram.md); `telegram.override.yml` mounts the bot token file.
- **Outlook calendar.** Set `MICROSOFT_GRAPH_CLIENT_ID`, `MICROSOFT_GRAPH_CLIENT_SECRET`, `MICROSOFT_GRAPH_TOKEN_ENCRYPTION_KEY` and `MICROSOFT_GRAPH_REDIRECT_URI` together, register the exact redirect URI in the Microsoft Entra app, and keep the Base64 key stable (`openssl rand -base64 32`). `MICROSOFT_GRAPH_TENANT_ID` defaults to `common`.

## Image tags

The release workflow publishes these exact tags for both `domusmind` and `domusmind-agents`:

| Tag | Meaning | Guidance |
| --- | --- | --- |
| `1.2.3` | Exact stable release version; the same image also has `v1.2.3` and `sha-<shortsha>` tags | Use an exact stable version for a household installation |
| `1.2.3-beta.1`, `1.2.3-rc.1` | Exact prerelease versions; also tagged `v<version>` and `sha-<shortsha>` | Testing only |
| `edge` | Latest successful build of `main`; also `sha-<fullsha>` | Short-lived testing only; moves on each build |

The project does not publish `latest`, `MAJOR.MINOR` or `alpha` tags. `docker compose` refuses to start while `VERSION` is empty.

## Updates

```bash
backup/backup.sh run           # always back up first
# set VERSION in .env to the new exact release
docker compose pull
docker compose up -d --wait
```

Migrations run automatically when the core and the agents host start. Read the release notes first.

## Volumes

| Volume | Contents | Backed up |
| --- | --- | --- |
| `postgres_data` | PostgreSQL: the three databases | As logical dumps, never as a volume copy |
| `documents` | Family documents (PDF originals) | Yes |
| `data_protection_keys` | ASP.NET Core Data Protection keys: saved assistant credentials and tokens are unreadable without them | Yes |
| `ollama_data` | Downloaded model weights; they hold no household data | No: downloaded again |

## Deploy a verified image pair

The release notes for a commit build identify the full commit and both GHCR image digests. After the checks for that exact commit pass, an installation-side job can run the packaged script from the existing Compose directory. Pass the same project, environment file and overlays used by the running installation.

```bash
./verified-deploy.sh "$COMMIT" "$CORE_DIGEST_REF" "$AGENTS_DIGEST_REF" "$PING_URL" -- \
  -p "$COMPOSE_PROJECT_NAME" --env-file "$COMPOSE_ENV_FILE" \
  -f docker-compose.yml -f "$INSTALLATION_OVERRIDE"
```

Set `PING_URL` to the installation's trusted HTTPS `/api/system/ping` URL. The script pulls the exact digests, requires both OCI revision labels to match the supplied commit, and preflights the Compose configuration. It writes the image pins to `verified-images.yml`, switches only the core and agents services, and checks their actual image IDs, container health, and the HTTPS response. Include `-f verified-images.yml` last when managing the stack afterwards.

The installation owner supplies the trigger and production host access. The caller must qualify the exact build before invoking this command and complete any release-specific migration or backup steps. A failed postflight exits nonzero and keeps the attempted pins for recovery, since startup may already have migrated the database.

## Backup and restore

The scripts in [`backup/`](backup/) keep encrypted, versioned snapshots in a [restic](https://restic.net) repository. With the family files overlay, the same run also writes a separate plaintext archive as required by [ADR-0030](../docs/architecture/09-architecture-decisions/ADR-0030-store-family-files-on-a-configured-filesystem.md).

Operator inputs, in `backup/backup.env` (copy `backup/backup.env.example`, mode 0600):

- `RESTIC_REPOSITORY`: the target, for example a repository on the second home over the private network (`sftp:<user>@<address>:/path`). The key of that account lets this host append snapshots; protect it accordingly.
- `RESTIC_PASSWORD_FILE`: the repository passphrase. Keep a copy outside both homes: without it the backup cannot be read.
- Optionally `COMPOSE_FILE` in `.env` when you use an override, `KEEP_DAILY`, `KEEP_WEEKLY`, `KEEP_MONTHLY` and `LEDGER_KEEP_LAST`.

What is backed up, and how:

| Snapshot tag | Contents |
| --- | --- |
| `core` | `pg_dump` custom-format dumps of `domusmind` and `agents`; the `documents` and `data_protection_keys` volumes as tar archives; a manifest with checksums and, for the overlay, the family archive's SHA-256 |
| `ledger` | The `pg_dump` of `removals`, the removal ledger, on its own |

The ledger is its own snapshot because it must outlive a restore of the core: it is restored first, and a content removal recorded after an older backup stays removed.

```bash
backup/backup.sh init      # once: create the encrypted repository on the target
backup/backup.sh run       # full backup; applies retention (7 daily, 4 weekly, 12 monthly by default)
backup/backup.sh ledger    # ledger only: cheap, run it every few minutes or on every removal
backup/backup.sh verify    # restic check of the repository
```

Schedule `run` daily and `ledger` far more often with the host's scheduler (a systemd timer or cron). A full run stops the running core and agents host, copies files and volumes, dumps the databases and then the ledger, and restarts the services it stopped before uploading snapshots. Keep external writers paused throughout the copy. A ledger-only run needs no interruption.

With the family files overlay, set `FAMILY_BACKUP_DIR` in `backup.env` to an existing private absolute directory on the mounted backup target, outside the family root. Verify both mounts before running the scripts. Use the same Compose project and `COMPOSE_FILE` as the installation, including the overlay. A full backup checks the installed container against that configuration and requires the private root and its marker.

The archive covers the entire family root, including hidden relocation state and personal directories. Its name is `<sha256>.tar`, matching `family_sha256` in the core manifest. Keep every archive referenced by a retained core snapshot. Restic retention and `verify` cover the repository only. Manage the plaintext archives separately and allow space for a full archive on the target and in restore staging.

### Restore runbook

Restore onto a host that has this directory, the same `.env` and a working Docker. On a replacement host run `docker compose up -d postgres` first only if you want to check the roles; `restore.sh` does it for you. The steps are fixed in this order:

For family files, stop external writers and prepare an empty private root with only the mount marker, preserving any existing tree separately. Configure the overlay and mount the archive directory. Before changing the databases, the script checks the storage mode and verifies the selected archive against the core manifest.

1. **The ledger.** Before stopping the application, the restore compares complete records from the running ledger and the selected separate snapshot. It keeps the running ledger if the histories are equal or the snapshot is missing recent records. It installs the snapshot on a fresh host or if it contains every live record and adds more. Divergent histories and comparison errors stop the restore. Use `--keep-ledger` to restore the core with a readable live ledger when no usable snapshot is available. To deliberately replace a newer live ledger with its older snapshot, use `--replace-newer-ledger`. The script reports the number of records that will be lost and requires you to type `replace-ledger`, even with `--yes`.
2. **The DomusMind databases.** `domusmind` and `agents` are recreated and restored from the `core` snapshot.
3. **The files.** `documents` and `data_protection_keys` are emptied and restored. With the overlay, the verified archive is extracted into the marked family root before startup.
4. **Start.** The core and the agents host start. The core reconciles every module against the ledger before it opens reads of removable content; until it has finished those reads answer that they are unavailable. Check `docker compose logs domusmind` and `docker compose ps`.

```bash
backup/restore.sh                      # latest core and ledger snapshots, asks for confirmation
backup/restore.sh --snapshot <id> --ledger-snapshot <id>
backup/restore.sh --keep-ledger --yes  # use the live ledger without fetching a snapshot
backup/restore.sh --help
```

Restore only with these logical dumps. Never restore the core databases with a cluster-level or point-in-time method: it would roll the ledger back together with the data it protects. The agents host keeps skill versions in its own database; restoring it together with the core keeps every version and rollback ([section 07](../docs/architecture/07-deployment-view/README.md#backup-and-restore)). A person-facing restore rehearsal on another machine, timed, is recommended before the household depends on the backups. [`tests/release-smoke/run.sh`](../tests/release-smoke/run.sh) automates the same flow with synthetic data.

## Authentication and recovery

The production [identity runbook](README-identity.md) covers the confidential client, exact callbacks, operator initialization, invitations, backups, cutover and recovery. Local passwords are not available in Production; `JWT_SECRET` remains required for retained internal registrations and grants no browser access.

## Troubleshooting

```bash
docker compose logs -f domusmind agents-host   # logs
docker compose config --quiet                  # configuration check (names the missing REQUIRED values)
docker compose ps                              # health of every service
```
