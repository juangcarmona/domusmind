---
id: CHG-OPERATOR-ARTIFACT-APPLICATION
type: product-change
title: Confirm applying one exact repository artifact
status: applied
base-revision: 'de24d47ed0610f325c89bee6cee739d547588ccc'
operations:
  add:
    - BR-OPERATOR-ARTIFACT-APPLICATION
    - UC-APPLY-OPERATOR-ARTIFACT
    - SB-REPOSITORY-APPLICATION-CONFIRMED
    - SB-REPOSITORY-APPLICATION-UNCONFIRMED
    - SB-REPOSITORY-APPLICATION-CHANGED
    - SB-REPOSITORY-APPLICATION-REPLAY
    - SB-REPOSITORY-APPLICATION-UNKNOWN
    - SB-REPOSITORY-APPLICATION-REVOKED
    - SB-REPOSITORY-APPLICATION-WRONG-OWNER
    - SB-REPOSITORY-APPLICATION-NO-ENGINE
    - SB-REPOSITORY-APPLICATION-INELIGIBLE
    - SB-REPOSITORY-APPLICATION-CAPACITY
  modify: []
  remove: []
unaffected:
  - id: BC-HOMES-AND-OPERATION
    cause: BR-OPERATOR-ARTIFACT-APPLICATION
    relationship: applies-to
    digest: sha256:6f6e0f7321bdcca2d21aad1e1add3390314a4a5f505705f168c9d011206708bc
    cause-digest: sha256:dbee30d49c24f3e7f62405d5ce3a152f548db4314715e0578171c925c90fd88d
    reason: The context already owns authorized machine work; this adds only a closed exact-artifact application boundary.
---

## Problem

A preparation review is not authority to change an enrolled operational repository file, and the product has no exact-artifact application boundary.

## Intended Product Outcome

The operator separately confirms an eligible one-file artifact against a concrete enrolled target and receives a witnessed result or explicit uncertainty, without automatic repeat.

## Rationale

This delivers the owner-authorized phase 6 under #656 and #662. The 29 December authorization covers unattended phased implementation and product/architecture updates on the integration branch. Approval records that prior human authorization for all phases on a separate integration branch; it does not assert a new human review, baseline merge or deployment approval. It does not consume any runtime application confirmation. The first fixed operation is deliberately limited to one existing repository file; it does not activate the broader draft machine-change rule.

## Affected Product Areas

Private operator Suricata, retained preparation review, exact application confirmation, independent machine permissions, observed file outcomes and recovery.

## Open Questions

None for this bounded one-file operation. Enabling an installation still requires an explicitly enrolled target and qualified runtime; resident root deployment and owner-login acceptance remain separate gates.

## Product Acceptance

The definition requires an eligible immutable artifact, a second concrete confirmation, current target/base/content checks, single-effect intent, observed results or Unknown without retry, and unchanged family authority.

## Out of Scope

Multiple-file application, additions or deletions, repository commits or pushes, package installation, arbitrary commands, service changes, deployments, fleet rollout and wider operator or family permissions. Technical mechanisms and qualification evidence belong to architecture and issue records.
