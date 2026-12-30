---
id: CHG-OPERATOR-REPOSITORY-PREPARATION
type: product-change
title: Confirm bounded preparation of a repository artifact
status: applied
base-revision: '01298877980938b48dbfc6edcb5863453cbf919a'
operations:
  add:
    - BR-OPERATOR-REPOSITORY-PREPARATION
    - UC-PREPARE-OPERATOR-REPOSITORY
    - SB-REPOSITORY-PREPARATION-CONFIRMED
    - SB-REPOSITORY-PREPARATION-UNCONFIRMED
    - SB-REPOSITORY-PREPARATION-CHANGED
    - SB-REPOSITORY-PREPARATION-REPLAY
    - SB-REPOSITORY-PREPARATION-UNKNOWN
    - SB-REPOSITORY-PREPARATION-TEST-EVIDENCE
    - SB-REPOSITORY-PREPARATION-NO-APPLY
    - SB-REPOSITORY-PREPARATION-REVOKED
    - SB-REPOSITORY-PREPARATION-CAPACITY
  modify: []
  remove: []
unaffected:
  - id: BC-HOMES-AND-OPERATION
    cause: BR-OPERATOR-REPOSITORY-PREPARATION
    relationship: applies-to
    digest: sha256:6f6e0f7321bdcca2d21aad1e1add3390314a4a5f505705f168c9d011206708bc
    cause-digest: sha256:c4cac6c8a089e9252d167ee7251c6edc29926f50b92eb0b319a6bf9120f1361f
    reason: The context already owns authorized machine work; preparation adds no household authority or new context.
---

## Problem

An isolated diagnosis cannot prepare source changes, and its reading-only authority cannot authorize disposable repository writes or establish test evidence.

## Intended Product Outcome

The operator confirms a concrete bounded preparation and privately reviews an immutable artifact of actual file changes and observed verification, with a separate confirmation still required for application.

## Rationale

This expresses the owner-authorized phase 5 scope under #656 and #661. The owner authorized unattended implementation and product/architecture updates on the shared integration branch. Per-run preparation confirmation is a product boundary that remains required at runtime; development authorization does not consume it.

## Affected Product Areas

Private operator Suricata, machine permissions, preparation confirmation, repository change review, evidence provenance and recovery. Family agents and reading-only profiles retain their existing scope.

## Open Questions

None within this bounded preparation outcome. An installation must enroll the concrete source, paths and test recipe and qualify its runtime before enabling the profile.

## Product Acceptance

The rule, use case and behaviours express concrete confirmation before writes, immutable source binding, private review of actual changes and witnessed outcomes, refusal on changed inputs, retained uncertainty and separate live application authority.

## Out of Scope

Live application, deployment, package downloads, credentials, another agent catalogue, provider exceptions, fleet rollout and operational checkout writes. Implementation and qualification evidence belong to architecture and issue records.
