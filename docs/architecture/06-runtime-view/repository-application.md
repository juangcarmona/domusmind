# Confirmed exact-artifact application

Issue [#662](https://github.com/juangcarmona/domusmind/issues/662) supplies the separate application boundary anticipated by [repository preparation](repository-preparation.md). `BR-OPERATOR-ARTIFACT-APPLICATION` and `UC-APPLY-OPERATOR-ARTIFACT` own the outcome. This is the selected phase 6 design; implementation and qualification evidence must be recorded separately before enabling it.

## First fixed operation

`suricata-apply-file-v1` replaces exactly one existing enrolled repository file using the immutable preparation artifact's actual after bytes. An eligible artifact has one modification, no additions/deletions/untracked files, witnessed fixed tests exiting 0, and a completed, stopped preparation. Both Core and the privileged helper validate eligibility. There is no patch parser, coding engine, model call, Git command, hook, commit, push, deployment or service action in application.

The first installation enrolls one dedicated administrator-controlled Git checkout with a detached 40-hex HEAD. The root-owned target definition binds a target GUID, installation revision, repository full name/numeric ID, exact base revision, checkout directory and one portable relative source path. Paths exist only in administrator configuration. The helper reads HEAD directly; symbolic branch refs and indirect `.git` files are outside this first profile. Other checkout forms refuse rather than invoking Git.

The source is a regular, non-executable UTF-8 file of at most 16 KiB, owned by the helper administrator with plain 0644 permissions. Symlinks, untrusted parents, multiple hard links and extended attributes/ACLs refuse. The enrolled file is inside a dedicated source subdirectory, not the checkout root. An administrator creates the fixed private 0700 `.domusmind-application` recovery directory inside that file's parent and excludes it from Git source inventory. It holds at most one bounded pending file per retained application. Staging and target share the same mount, including under systemd confinement, so rename is atomic. Private recovery staging is not another prepared source file. Specialized ownership and metadata are outside this operation.

Only this helper writes an enrolled target while its policy is enabled. It serializes its own applications with a target lock. Administrators must disable the profile before other checkout/file writers operate and re-enroll changed targets. This is not a filesystem-wide compare-and-swap against arbitrary privileged writers. The helper rechecks HEAD, identity, permissions and exact prior bytes immediately before replacement; concurrent out-of-band administration is an unsupported installation condition.

## Ownership, admission and confirmation

Operation owns a separate application aggregate, private concrete preview, one confirmation and immutable observed receipt. It reads the retained preparation and execution evidence without modifying that aggregate. Platform owns the configured operator/application profile and the `operator-artifact-application` root work. Confirmation emits an attributable event through the existing shared event-log transaction; Platform enqueues the exact deterministic root atomically. The transaction mechanism is shared with preparation, not copied into another core-data accessor.

A preview binds owner, preparation/execution identity, exact artifact digest and diff, repository/base, selected node, enrolled target and target revision, expected before/after hashes, fixed operation, policy/profile/runtime hashes, limits and expiry. It identifies the source path and target label without disclosing host paths. The current operator must retain private review access, application permission and independent node policy. Another owner or family/personal work cannot inspect or confirm it.

Application has its own reviewed execution capability, disabled installation flag, operator profile revision and local policy. None is inferred from preparation or diagnosis. Availability reports target identity/base/content hashes and runtime readiness, not file bodies, and never grants permission. Admission requires the expected prior state; continuation uses stable enrollment/policy identity so the successful replacement does not revoke itself merely by producing the expected new bytes. The local pre-effect check remains authoritative.

The host invokes one typed no-argument application function derived from confirmed work. Application work has no model authority; both the node model endpoint and Core's work model route refuse it. The CLI never receives an application function or target authority.

## Node and privileged-helper flow

The existing outbound mTLS node and durable execution state are extended with the third closed profile. Separate versioned application availability/claim/recovery/receipt routes cannot select diagnosis or preparation work. Node-local policy binds the one target GUID and is checked afresh. A persisted node intent precedes the helper request; replay only reconciles. Ordinary readings remain independent.

The authenticated Unix control socket accepts only fixed application metadata: execution/generation, specification digest, retained preparation execution/artifact reference, target identity/revision, hashes and bounded lease. It accepts no executable, path, source body or command. The helper resolves the retained private artifact and configured target itself, verifies the successful preparation evidence and artifact digest, and rechecks every precondition.

Application uses a separate durable helper journal; it never creates an engine or test container. A create-new, flushed intent precedes staging or replacement. The helper creates the bounded private pending file, flushes it, preserves the supported mode, rechecks authority and target, atomically renames on the same filesystem and flushes the target directory. It then reads the actual resulting file and HEAD and privately persists a bounded immutable receipt. The source artifact is not rewritten.

Root control configuration and runtime hashes bind the actual installed helper bytes, fixed operation/limits and the complete administrator target mapping. Changing the mapping cannot silently reuse an old preview. Node policy and central grants remain separately revocable. The actual shared helper service's filesystem allowlist must include only the selected target parent (including its private recovery directory); a writable file bind alone is insufficient for atomic rename. Resident root installation remains an explicit gate.

## Completion and uncertainty

Core first retains an attributable receipt on the application aggregate, even after lost authority, then attaches successful completion evidence to the execution in a separate command only while authority remains current. Success requires the actual expected postcondition, a stopped/finished operation and completed root work. Application needs no model receipt; model activity is refused. The UI keeps preparation review, application preview and observed application result distinct, and hides private data on account/grant changes.

A crash before a receipt, stale lease, interrupted filesystem operation, postcondition mismatch or missing completion proof is Unknown. A receipt proves an observed outcome at its timestamp, not that no later administrator can change the file. Matching requested bytes after a crash does not establish that this application ran. Recovery reads retained intent/receipt and available target state; it never repeats the write, launches an engine or runs tests.

File I/O, fsync and rename can enter non-interruptible kernel work. The bounded lease is checked before commitment but is not a promise to preempt an in-flight syscall. Cancellation before the effect prevents it; cancellation or authority loss during commitment retains observed evidence or Unknown without blind rollback. Stopped confirmation waits until the handler has finished or its prior process is demonstrably gone.

An unresolved application blocks another application to the same target revision. First-version resolution is administrative: inspect the target and retained evidence with the profile disabled, then explicitly re-enroll a new target revision before a new preview/confirmation. It does not rewrite Unknown as success. At most 32 application intents are retained; exhaustion refuses new work. No uncertain state is evicted. Private pending files are removed only after a known finished outcome permits it; evidence and intent remain bounded for review/recovery.

## Qualification gates

Before enablement: real one-file replacement, changed artifact/HEAD/content refusal, wrong-owner and family-work refusal, independent central/local revocation, exact confirmation/replay, zero engine/model launches, durable intent and observed postcondition, crash after a possible effect without repeat, cancellation without false termination, bounded staging/capacity and task-owned cleanup. Tests must distinguish source verification, disposable native qualification, resident root confinement/certificate continuity and the owner's actual login acceptance. No production deployment is implied by a branch Product Change.

<!-- pdac:cite id="BR-OPERATOR-ARTIFACT-APPLICATION" digest="sha256:dbee30d49c24f3e7f62405d5ce3a152f548db4314715e0578171c925c90fd88d" -->
