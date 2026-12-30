---
id: UC-APPLY-OPERATOR-ARTIFACT
type: use-case
title: Confirm and observe applying a reviewed repository artifact
status: active
primary-actor: ACT-PLATFORM-OPERATOR
supporting-actors:
  - ACT-AGENT-WORKLOAD
bounded-context: BC-HOMES-AND-OPERATION
governed-by:
  - BR-OPERATOR-ARTIFACT-APPLICATION
  - BR-OPERATOR-REPOSITORY-PREPARATION
---

## Goal

Apply one exact reviewed artifact to its enrolled repository file and know what the target actually reported.

## Trigger

The operator selects application from their private preparation review.

## Preconditions

The artifact is eligible, its completed preparation and evidence are retained, and the operator can still review it. The selected node and target have current independent application grants and sufficient recovery capacity.

## Main Flow

1. Suricata presents the exact artifact and diff, repository/base, target, prior and expected resulting file digests, fixed operation, limits and confirmation expiry.
2. The operator confirms that concrete application, independently of preparation.
3. The node rechecks authority, retained evidence and actual target preconditions, then durably reserves the single effect.
4. The fixed operation replaces the one enrolled file and records its observed postcondition without an engine or model call.
5. The operator sees attributable application evidence while the preparation artifact remains unchanged.

## Alternative Flows

- The operator leaves the preview unconfirmed or cancels before the effect: no application occurs.
- A replay or reconnect reconciles the same identity and retained receipt, without another write.

## Failure Conditions

- Wrong owner, ineligible artifact, missing grant, changed target/base/contents/profile or exhausted capacity: application is refused.
- A crash, lost receipt or effect whose completion is unproven: retain Unknown with available observations and no automatic retry.

## Postconditions

The exact file outcome is observed or explicitly Unknown. Other files, repository history and services have not been changed by this operation.
