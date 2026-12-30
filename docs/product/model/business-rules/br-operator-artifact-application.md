---
id: BR-OPERATOR-ARTIFACT-APPLICATION
type: business-rule
title: The operator confirms applying one exact repository artifact
status: active
applies-to:
  - BC-HOMES-AND-OPERATION
---

## Rule

- Only the configured platform operator may ask their own Suricata to apply their private reviewed repository artifact on the selected enrolled node. A separate central grant and independent node-local application policy must permit the fixed operation. Family agents, reading-only authority and preparation confirmation grant no application authority.
- The first operation replaces one existing enrolled regular UTF-8 repository file. The artifact must contain exactly one modification, no additions, deletions or untracked files, and witnessed successful fixed tests from a completed, stopped preparation. Other artifacts remain reviewable but cannot use this operation. The application executes no coding engine, model, Git hook, commit, deployment or service action.
- Before application, the operator confirms a new concrete preview binding the exact immutable artifact and preparation, repository identity and base revision, selected node and enrolled target, expected before and after file digests, fixed operation, policy/profile/runtime revisions, limits and expiry. The preview identifies the actual diff being applied. Neither the model nor client selects a host path or command.
- Immediately before the effect, the node checks current central authority, its independent local policy, the retained artifact, target enrollment, repository base and exact prior file contents. A changed artifact, target, base, content, policy or profile invalidates permission to act. Application cannot silently apply a subset of a different artifact or overwrite a changed target.
- One confirmation permits at most one application identity. Durable intent precedes the effect, and a duplicate request, node restart or reconnect never repeats it. If an effect may have happened but its receipt is absent, the outcome remains Unknown even when the requested bytes are later observed. A new attempt requires explicit resolution and a new concrete confirmation against current state.
- A successful result states the observed file outcome and observation time, artifact and target identities and execution provenance. Engine claims do not establish application. The original preparation remains immutable and privately reviewable. Revocation or lost work authority blocks further effects and late successful publication; any effect already in flight is reported from attributable evidence or as Unknown, without blind rollback or retry.
- Cancellation before the effect prevents it. Cancellation or lost connectivity during an unconfirmed effect is not proof of no change or of termination. Completion is reported only after the fixed operation has finished; uncertain state is retained for explicit resolution. No automatic retry or compensating write follows uncertainty.
- Capacity exhaustion refuses new application rather than discarding uncertain state. Disposable staging is removed only after durable attributable evidence and termination are established; intent and review evidence remain access-controlled for recovery.

## Rationale

The owner authorized phased unattended implementation, product and architecture updates on one integration branch on 29 December 2026. Phase 6 under #656 and #662 supplies the separate exact-artifact confirmation anticipated by preparation, initially with one closed file replacement. This does not activate the broader draft machine-change rule or authorize a fleet rollout.

## Examples

- The operator reviews one modified source file, confirms its exact artifact and enrolled target, and sees the witnessed new digest.
- Another writer changes the target after preview: application is refused without overwriting it.
- A node crashes after a possible file replacement but before a durable receipt: recovery reports Unknown and never repeats the write.

## Exceptions

None.
