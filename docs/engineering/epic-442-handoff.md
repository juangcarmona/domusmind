# Epic #442 handoff

State of the one-family-platform epic ([#442](https://github.com/juangcarmona/domusmind/issues/442)) on 26 December 2026, and how to continue it. Read [AGENTS.md](../../AGENTS.md) first; this page adds only what a new agent cannot derive from the repository.

## Where things stand

- Product and architecture are accepted. Decisions bind through the [product model](../product/model/) and [accepted ADRs](../architecture/09-architecture-decisions/). When the documents are silent, stop and ask the owner; do not guess.
- Twelve of thirteen modules live in their own `DomusMind.Modules.<Name>` assembly with their own schema ([ADR-0023](../architecture/09-architecture-decisions/ADR-0023-own-assembly-and-schema-per-new-module.md)). [`architecture/modules-not-yet-moved.txt`](../../architecture/modules-not-yet-moved.txt) lists what remains: `Auth`, and the Telegram part of `Chats`.
- Work-trigger results reach the creator's Notices thread in Chats (#452, [CHG-NOTICES-THREAD-AND-OPERATOR-RESULTS](../product/changes/completed/chg-notices-thread-and-operator-results/change.md)).
- The Compose installation in [`deploy/`](../../deploy/) starts the core, the agents host and the databases from empty, with encrypted restic backups. [`tests/release-smoke/run.sh`](../../tests/release-smoke/run.sh) proves install, backup, wipe and restore. Removals and member restrictions stay in effect after a restore ([ADR-0027](../architecture/09-architecture-decisions/ADR-0027-keep-removals-in-a-core-wide-ledger.md) and its amendment).
- Release candidate `0.4.0-rc.1` was dispatched through `release.yml`. Check its run before anything else.

## Owner decisions not to reopen

- The #515 candidate passed a clean install, a separate upgrade rehearsal against a read-only household database snapshot and live sign-in with the existing bound account. Household members, sign-in bindings, Calendar records, routines and their targets were preserved. Off-host filesystem recovery remains a cutover check. Repository history remains tracked separately in #446.
- [#515](https://github.com/juangcarmona/domusmind/issues/515) replaces the proposed Nextcloud direction. [ADR-0030](../architecture/09-architecture-decisions/ADR-0030-store-family-files-on-a-configured-filesystem.md) defines the configured filesystem for family files and the host volumes for internal state.
- Agent integrations on nodes will be redesigned later. Do not extend them now.
- Operator-only job results go only to the trigger's creator, in the internal chat. Telegram delivery waits for private Telegram pairing.
- The verifier model of #449 is the local model behind the core gateway ([ADR-0028](../architecture/09-architecture-decisions/ADR-0028-route-every-model-call-through-the-core.md)).

## Work queue, in order

| # | Work | Notes |
| --- | --- | --- |
| 1 | Check the `0.4.0-rc.1` release run; fix the workflow if it failed | The edge and release workflows were changed in #510 and had not run on GitHub before |
| 1a | Validate configured family storage (#515) | Exercise the packaged overlay and member-directory reconciliation on an isolated candidate before production |
| 2 | Move `Auth` to its own module (#474) | Keep authentication and member identity separate ([ADR-0002](../architecture/09-architecture-decisions/ADR-0002-keep-authentication-local-and-separate-from-member-identity.md)). `InviteMember`, `ProvisionMemberAccess` and `ManageAccessInvitation` write Auth and Family in one transaction today; keep that until item 4 |
| 3 | Move Telegram out of the core (`Features/Chats/Telegram`, about 60 files, 5 workers, 11 tables) | Its transactions span the core, Lists and Documents. Remove `Chats` from the not-yet-moved list when done |
| 4 | Shared-transaction decorator of [ADR-0025](../architecture/09-architecture-decisions/ADR-0025-run-commands-and-queries-through-a-fixed-decorator-chain.md) | Replaces the shared-connection staging: `DocumentWriteLock`, `ListsSession`, the commit participants and the raw SQL locks on `family.*` tables. See section 11 |
| 5 | Documents: production `IPermittedVersionSource` registration, and a command that re-grants Telegram group search (the `lifted` writer) | Knowledge search over documents is empty in production until the registration exists |
| 6 | #449: schedule the post-activation check | Verifier model as decided above |
| 7 | #451: Telegram answers in the household language; private Telegram pairing; then Telegram delivery of operator notices | Pairing is a product slice; check the model before building |
| 8 | Chats screen (#439) so the Notices thread is visible on screen | Chats is a read-only archive on screen today |
| 9 | #454 operator drills; a timed restore on the second home | The operator runs the drill; the agent prepares the runbook |

Section [11](../architecture/11-risks-and-technical-debt/README.md) is the full list of gaps. Every item above has a row there; update the row in the change that closes it.

## How to work

- **An OpenSpec change is optional and temporary.** Create it under `openspec/changes/issue-<number>-<name>` when an issue needs planning, write tests first, and tick only the tasks that are really done. The pull request that closes the issue lists what the change leaves in the product model, the architecture or other issues, and deletes the folder.
- **One git worktree per task**, branched from `origin/main`. Never work in the main checkout. Never use bare `git stash`. Never rebase or force-push a shared branch.
- **Open PRs as non-draft.** A draft cannot be merged through the API, and the REST API cannot take a PR out of draft.
- **Merge with squash, one PR at a time.** `main` requires linear history.
- **No attribution lines** in commits, PRs or issues. The repository is public: no hostnames, IP addresses, place names or private infrastructure details. Say "the main home" and "the second home"; host-specific values belong in the owner's private infrastructure repository.
- **No deploy and no provider change** without the owner's approval.

### Checks before a PR

```bash
dotnet build DomusMind.slnx -c Release -m:1 --disable-build-servers -nodeReuse:false   # must report 0 warnings
DOMUSMIND_TEST_POSTGRES='Host=127.0.0.1;Port=<port>;Database=postgres;Username=postgres' \
  dotnet test <test project> -c Release --no-build                                      # targeted; CI runs the full suite
npx -y @prodshape/cli@0.22.0 validate
npx -y @prodshape/cli@0.22.0 citations verify --provider openspec                       # PRODUCT069 alone is environmental
npx -y @prodshape/cli@0.22.0 citations verify docs/architecture
npx -y @fission-ai/openspec@1 validate --all
npx -y @arcshape/cli@0.4.0 validate --links
npx -y markdownlint-cli2@0.23.3 <changed markdown files>
```

Start a throwaway database with `docker run -d --name <task>-pg -e POSTGRES_HOST_AUTH_METHOD=trust -p 127.0.0.1:<port>:5432 pgvector/pgvector:pg17`. Remove it with `docker rm -f -v` when done, and never remove containers or images you did not create. The Docker disk on the shared machine has filled up before.

`DevPostgresRoleTests` in `DomusMind.AppHost.Tests` fail locally when `infra/dev-postgres/init.sh` is not world-readable. Run `chmod o+rx infra/dev-postgres/init.sh; chmod o+r infra/dev-postgres/init.sql` locally and never commit that change.

### Module moves and the core snapshot

Every module move adds a no-op core migration that removes the entities from `DomusMindDbContext` without dropping their tables, and a module migration that runs `ALTER TABLE ... SET SCHEMA` with a tested Down. Two open moves always conflict on `DomusMindDbContextModelSnapshot`. After the other one merges:

1. Merge `origin/main` into your branch and take main's snapshot.
2. Delete your core migration and its Designer file.
3. Regenerate it under the same name:
   `ConnectionStrings__domusmind='<conn>' dotnet ef migrations add <Name> --project src/backend/DomusMind.Infrastructure --startup-project src/backend/DomusMind.Api --output-dir Persistence/Migrations`
4. Restore its no-op `Up` and `Down` bodies, and update the migration name in the change's `evidence.md`.
5. Build with zero warnings and commit the merge.

Templates for a move: Tasks (#504), Chats core (#503), Calendar (#505) and Family (#509).
