# Confirmed repository preparation

Issue [#661](https://github.com/juangcarmona/domusmind/issues/661) extends the isolated executor under ADR-0019, ADR-0022 and ADR-0028. `BR-OPERATOR-REPOSITORY-PREPARATION` and `UC-PREPARE-OPERATOR-REPOSITORY` own its product boundary. This section describes the selected design; it does not establish that the profile is enabled or qualified.

## Admission and confirmation

Operation owns a preparation preview and its confirmation. Platform owns the operator profile and root work. No family agent or reading-only tool gains preparation. The first preparation profile is `suricata-repository-v1`, separate from `suricata-evidence-v1`; its installation and central grants default disabled.

An administrator enrolls one curated UTF-8 source snapshot locally, identified by repository full name and numeric ID, a full Git base revision, snapshot digest, allowed relative paths and a versioned fixed test recipe. The exported snapshot contains no `.git`, owner configuration, credentials or operational checkout mount. Enrollment is explicit: the agent cannot clone an arbitrary URL or choose a host path. Source metadata is availability, never a permission grant.

The preview binds operator, selected node, workspace ID, source/base/digest, engine/profile and policy revisions, question digest, test recipe, limits and expiry. A concrete operator confirmation allows disposable preparation writes only. A changed input invalidates confirmation before reservation. Operation emits the confirmed preparation event; Platform creates its one deterministic root work. The host invokes one typed preparation function. It does not choose a CLI command or bypass confirmation. Duplicate delivery reconciles the same identity without another start.

A successful preparation is a reviewable artifact. It is not authority for phase 6 application. That later slice must bind a new concrete confirmation to the exact artifact and current target preconditions.

## Bounded source and workspace

`DomusMind.Node.Protocol` owns closed preparation DTOs and limits. `DomusMind.Node.Execution` validates snapshots and constructs immutable file-change evidence. `DomusMind.Node.Executor` owns a fixed workspace custody plan. These are additions to the existing node, not another registry or provider gateway. The diagnosis protocol remains unchanged; unsupported preparation versions refuse rather than weakening diagnosis permissions.

The first source snapshot permits at most 32 explicitly enrolled regular UTF-8 files, 16 KiB per file and 512 KiB total. Relative paths have a restricted portable alphabet, no dot-prefixed segments, traversal, backslashes or symlinks. Allowed paths include any permitted new files; the engine cannot broaden the list. The runtime verifies the exact snapshot and test recipe digest before creating the workspace.

The CLI keeps its read-only root, network-none, fixed UID, dropped capabilities, no-new-privileges and existing CPU/RAM/process/time/model budgets. Only `/workspace` is writable source. The CLI starts in the separate read-only evidence directory, outside the source tree, so workspace files do not become its project configuration; the qualified adapter must verify that boundary before admission. There are no writable host bind mounts or machine credentials. Source writes use a Docker local `tmpfs` volume with an 8 MiB kernel size limit, 256-inode limit and `noexec,nosuid,nodev`; prepared interpreted code runs only through the separately fixed test recipe. The volume is not the container writable layer.

On Bastion's containerd-backed overlayfs, `--storage-opt size=64m` was accepted but a disposable probe wrote 80 MiB. Acceptance of that flag is therefore not capacity evidence. A separate local tmpfs-volume probe rejected writes at 8 MiB and exhausted a configured 64-inode bound. The versioned custody plan was then qualified with its selected 8 MiB / 256-inode envelope. See Docker's [tmpfs mount semantics](https://docs.docker.com/engine/storage/tmpfs/) for size/inode options and volatile lifetime.

## Workspace custody and recovery

A separate fixed custodian container keeps the named volume mounted after the engine stops, including after launcher or node disconnection. It runs only the pinned runtime's sleep process, with no network, executable source, host mount, control socket or credentials. Its identity and volume labels bind the preparation GUID. It is not another CLI and cannot resume the engine. The independent execution guard still stops the CLI at its deadline; it does not delete the custodian or workspace.

Before admission, the launcher uses the existing capacity guard and counts retained preparations. At most 16 may retain workspaces or review artifacts. Exhaustion refuses new work; there is no eviction of uncertain or unreviewed changes. Each volume has its own hard size/inode bound; the aggregate bound is explicit. Root-owned durable intent is written before volume creation, and ambiguous create/start receipts are reconciled by exact identity, never retried as another preparation.

After engine/test termination is proven, a trusted collector reads the retained workspace through a fixed read-only mount. It accepts only the confirmed paths, regular files and bounded UTF-8 contents, and records unexpected files or incomplete collection as unverified. It computes the immutable changes, inventory and manifest against the confirmed snapshot; it never trusts an engine-supplied patch as observed evidence. The artifact is created privately with create-new, flush and an immutable digest before disposable cleanup. It is sent through the existing node/core authority boundary and stays private to the operator.

A disconnected node or launcher does not discard the workspace. Recovery proves the one engine stopped, collects the existing volume and delivers the same execution's remaining evidence. A missing stop/capture remains Unknown. The volume is volatile: host reboot or daemon loss that unmounts it can destroy uncaptured files. Recovery then reports artifact unavailable, preserves its durable identity and never invents success or reruns. This profile does not promise host-failure durability for uncaptured changes. Captured private artifacts survive through their durable store.

Cleanup requires retained capture, proven stopped processes and no dependent container/mount. It removes only the exact labelled custodian/volume and task-owned staging. Unknown or unpublished state is retained for explicit resolution. No prune, shared checkout deletion or production-volume changes occur.

## Test and review evidence

The fixed test recipe is enrolled outside writable source and bound to the preview. It runs in a separate constrained container with the captured source read-only, no network, model socket, Node key or owner credentials. The command, recipe digest, start/end, exit code and bounded output digest are witnessed by the trusted runtime. A successful exit does not prove that untrusted source exercised every assertion. Engine-reported tests are a separate unverified field. No package installation, arbitrary shell command or model-selected test executable is admitted.

The review shows repository/base/source identity, allowed paths, actual additions/modifications/deletions and untracked inventory, artifact digest, witnessed test outcome, unverified claims and execution provenance. Diff text and output are untrusted, escaped and bounded. Model usage comes only from Core receipts. Failed or incomplete preparations remain reviewable as such; they cannot be applied as a successful artifact.

## Qualification gates

Before enabling: confirm actual size and inode enforcement, custody across engine termination and launcher loss, refused traversal/symlinks/unexpected files, bounded collection, captured artifact immutability, current source/profile checks, cross-owner refusal, cancellation/replay without a second CLI, actual core-mediated preparation and a witnessed fixed test. Resident root installation and owner-login conversational acceptance remain separate gates from disposable technical qualification.

<!-- pdac:cite id="BR-OPERATOR-REPOSITORY-PREPARATION" digest="sha256:c4cac6c8a089e9252d167ee7251c6edc29926f50b92eb0b319a6bf9120f1361f" -->

## Current branch evidence

The owning Product Change is applied on the integration branch, separately from merge acceptance and installation. `RepositorySnapshotTests`, `RepositoryArtifactTests` and `RepositoryArchiveTests` cover immutable source binding, byte/path limits, actual additions/modifications/deletions, witnessed versus reported tests, and rejection of linked, duplicate, unexpected, malformed or truncated archive data. The ordinary Node suite passed 228 tests, with the explicit live custody probe skipped by default.

With `DOMUSMIND_REPOSITORY_CUSTODY_LIVE=1`, `WorkspaceCustodyQualification` used the fixed cached image and actual Docker local volume plan. Writes reached ENOSPC for both bytes and inodes; the separate read-only custodian retained source after the writer exited. A bounded actual Docker tar capture produced an immutable change artifact. Its containers and volume were removed after capture and identity checks. This is custody/collection evidence, not an OpenCode preparation or resident root installation.

The Operation preparation aggregate has a single-use concrete confirmation and a concurrency revision. Its event contains only attribution and digests, while Platform reads the private instruction through the confirmed-preparation port. Both module contexts enlist in the existing event-log transaction before the queue reaction. PostgreSQL tests observed one exact root and budget after success and event replay, and no confirmation, event, work or budget after an injected queue-reaction failure. Other tests refuse changed inputs, expired previews and concurrent confirmations. No public preparation admission is enabled by these components.
