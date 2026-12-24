# Evidence

<!-- pdac-scope: none reason="Implementation evidence for the issue-447 change; no product behaviour." -->

## Slice 1: Aspire 17, databases, credentials and Telegram guard

### Versions (read from NuGet on 2026-12-24)

| Package | Version | Note |
|---|---|---|
| `Aspire.Hosting.AppHost`, `.Dotnet`, `.PostgreSQL`, `.JavaScript`, `.Testing` | 17.0.2 | latest stable on NuGet |
| `CommunityToolkit.Aspire.Hosting.Ollama` | 13.4.0 | newest stable; only 17.0.x betas exist. It compiles and the model builds with it under Aspire 17. Its runtime behaviour under Aspire 17 was **not** verified (the manual run used `Inbox:Interpreter:Provider=None`, so no Ollama container started). It stays the default provider until the stub arrives (slice 4); if it fails at runtime it becomes opt-in as designed. |
| `YamlDotNet` | 18.1.2 | pinned directly in the AppHost and its test project to clear NU1903 |
| `DomusMind.Deployment` | stays on `Aspire.AppHost.Sdk` 13.6.1 | the release workflow runs `aspire publish` on it; moving the release tooling is outside this ticket. Gap: it must move to Aspire 17 with the release pipeline. |

`Aspire.AppHost.Sdk` 17 reports ASPIRE012 (obsolete SDK). `DomusMind.AppHost` therefore uses `Microsoft.NET.Sdk` with explicit package references, and the core is added with `AddDotnetProject("api", path)` (the generic `AddProject<T>` is obsolete). Aspire 17 keeps generated parameters in `~/.aspire/secrets/<userSecretsId>/Development.json`; existing values from the old user-secrets store were carried over.

### Decisions recorded

- Passwords cannot be templated in a `.sql` file loaded from `docker-entrypoint-initdb.d`, so `infra/dev-postgres/init.sh` passes `DOMUSMIND_CORE_PASSWORD` and `DOMUSMIND_AGENTS_PASSWORD` to `init.sql` as psql variables. Both files are bind-mounted; no password is in the repository.
- The data volume is renamed `domusmind-pgvector-17`. The previous volume belongs to the plain `postgres:17.6` server without roles; init scripts only run on an empty data directory.
- Aspire still issues `CREATE DATABASE` for each `AddDatabase` resource; it logs `database "domusmind" already exists` once and continues. Harmless.
- The role isolation test starts its own Testcontainers pgvector container with the real init script: roles are cluster-wide and the init script only runs on a fresh data directory, so the shared `DOMUSMIND_TEST_POSTGRES` server is not used for it. The AppHost model tests need no Docker.
- Guard: `TelegramBotApi.Enabled` is false in the Development environment unless `Telegram:AllowDevelopmentReceiver` is true; the token read path uses the same property, so no worker and no direct call can reach Telegram.

### Red results

- `TelegramDevelopmentGuardTests`: 2 of 4 failed for the right reason (one Telegram HTTP call made in Development); the production and explicit-switch controls passed.
- `DomusMind.AppHost.Tests`: 6 of 8 model tests failed on assertions (image `postgres`, one database, no role parameters, no mounts, no `Telegram__Enabled`); the role tests failed because `infra/dev-postgres` did not exist. Two model tests passed before Green by design (non-empty model, no tunnel or webhook resource).

### Green results

- `dotnet build DomusMind.slnx --configuration Release --no-incremental`: 0 errors; `MSBuild` warning summary 14 before the two fixes below (CS0618 in the test helper and NU1903 in the new test project), none of the remaining ones new: ASPIRE004 and the NU1902/NU1903 advisories on `DomusMind.Deployment` (Aspire 13.6.1) and the AppHost were all present at baseline. Baseline recorded in the ticket: 18.
- `dotnet test DomusMind.slnx`: Api 211, AppHost 13, Application 563, Analyzers 34, Architecture 35 (+1 pre-existing documented skip), Domain 257, Infrastructure 414 (+10 pre-existing skips that need external Yaker, Herd or restricted services). PostgreSQL-backed tests ran against the local pgvector container.
- Manual run of the AppHost with Docker (web, core, database, Keycloak; provider `None`): all resources started, `postgres` ran `10-init.sh` once, the core migrated 62 tables as `domusmind_core`, `domusmind_core` was refused on `agents` ("User does not have CONNECT privilege"), `vector` was installed and a distance query returned 1. The web app answered 200 on its port. The run was stopped and its containers removed.

### Open after slice 1

- Ollama runtime under Aspire 17 unverified (see table).
- `DomusMind.Deployment` still on Aspire 13.6.1.
- Persisted passwords stay in the AppHost secrets store; deleting that store without deleting the volume leaves roles with the old passwords (documented in `docs/devops.md`).
