---
id: BR-OPERATOR-REPOSITORY-PREPARATION
type: business-rule
title: The operator confirms a bounded repository preparation
status: active
applies-to:
  - BC-HOMES-AND-OPERATION
---

## Rule

- Only the configured platform operator may ask their own Suricata to prepare repository changes on the selected enrolled node. This is a separate capability from diagnosis, family assistance and live machine changes. Current central grants and independent node policy must both admit it.
- Before any engine starts or disposable source is changed, the operator confirms one concrete preparation. Its preview identifies the repository, immutable base revision and source digest, selected node, qualified engine and profile revision, allowed source paths, fixed test recipe, bounded resources, question and expiry. A general request to fix something is not this confirmation.
- That confirmation permits writes only inside the preparation's isolated disposable workspace. It permits no edits to an operational checkout, deployment configuration, credentials or services. The engine cannot select another repository, revision, path, executable, provider or test command. Test execution has its own fixed isolated envelope and no model or machine credentials.
- Changes to any confirmed input, source revision, policy/profile or test recipe invalidate the confirmation before start. Confirmation is bound to the operator and one preparation identity; replay never starts a second engine. Revocation, cancellation or lost execution authority stops further work and blocks late successful publication.
- The operator receives an immutable, access-controlled review artifact: repository/base/source identity, allowed paths, actual file changes and untracked inventory, observed test command and exit outcome, separately labelled unverified engine claims, execution identity and provenance. The trusted runtime computes the changes from actual files; engine assertions do not establish a diff or passing tests. A test process exiting successfully establishes only the witnessed command outcome.
- A preparation never applies its artifact. Live application requires a separate exact-artifact confirmation and locally checked target preconditions under the owning machine-change boundary. Changing the artifact or target invalidates that later confirmation.
- Cancellation is confirmed only after the engine and test processes have stopped. Lost connectivity, ambiguous receipts, incomplete collection or unavailable workspace is Unknown. Recovery retains attributable captured files and unconfirmed state, and never reruns or applies automatically. A disconnected stopped engine's workspace is kept until its changes are captured. If host failure destroys volatile files before capture, the product explicitly reports them unavailable rather than inventing an artifact.
- Capacity or retention exhaustion refuses new preparation; it never evicts unreviewed or uncertain work to admit another run. Disposable state is removed only after a bounded immutable capture is retained, no process or mount depends on it and the operator can still review the result. Uncertain recovery state remains private and retained for explicit resolution.

## Rationale

The owner authorized phased implementation, product and architecture updates, and unattended work on one integration branch on 29 December 2026. Phase 5 under #656 introduces preparation with a concrete per-run confirmation; it does not grant live application or widen other agents' authority.

## Examples

- The operator confirms changes to the displayed base and allowed files, then reviews the resulting diff and witnessed test outcome.
- The source revision changes after preview: the old confirmation cannot start work.
- An engine claims tests passed without an observed test run: the claim is labelled unverified.

## Exceptions

None.
