---
id: UC-PREPARE-OPERATOR-REPOSITORY
type: use-case
title: Confirm and review an isolated repository preparation
status: active
primary-actor: ACT-PLATFORM-OPERATOR
supporting-actors:
  - ACT-AGENT-WORKLOAD
bounded-context: BC-HOMES-AND-OPERATION
governed-by:
  - BR-OPERATOR-REPOSITORY-PREPARATION
  - BR-MACHINE-CHANGES
---

## Goal

Review a bounded repository change and its observed verification before deciding separately whether to apply it.

## Trigger

The operator asks Suricata privately to prepare a change in the enrolled repository workspace.

## Preconditions

The operator, selected node, enrolled source snapshot, engine/profile, central grants and independent node policy all currently permit preparation. The runtime can enforce capacity and retain recovery state.

## Main Flow

1. Suricata presents the exact repository and immutable base, source digest, allowed paths, fixed test recipe, selected node, engine/profile, limits, question and confirmation expiry.
2. The operator confirms that concrete preparation. The product binds the confirmation to those inputs and one execution identity.
3. The node rechecks the confirmed source, policy, permissions and capacity, reserves once and creates only its bounded isolated workspace.
4. The qualified engine prepares changes; the trusted runtime observes the fixed isolated test command and captures actual files.
5. The product publishes a private immutable review artifact with source identity, actual diff, untracked inventory, witnessed command outcome and separately labelled unverified claims.
6. The operator reviews the artifact. No target checkout, configuration or service has been changed.

## Alternative Flows

- The operator cancels: the runtime stops the processes and retains available changes before disposable cleanup.
- Connectivity is lost: execution stops on lease expiry; recovery retains the same identity and available workspace or captured artifact without another engine start.

## Failure Conditions

- Missing confirmation, another owner, changed input/base/profile, stale permission or replay: no new engine starts.
- Isolation, bounded storage, test recipe or retained recovery capacity is unavailable: preparation is refused.
- A receipt, termination or file capture is unproven: the outcome is Unknown and unavailable changes are identified explicitly.

## Postconditions

The operator can review attributable captured changes and witnessed outcomes. Live application has not occurred; any later application needs its own exact confirmation and target checks.
