---
id: CHG-OPERATOR-ISOLATED-DIAGNOSIS
type: product-change
title: Let the operator request isolated evidence diagnosis
status: applied
base-revision: '2497f9e573d2933801dfedd55c168acdf0f4dc9b'
operations:
  add:
    - BR-OPERATOR-ISOLATED-DIAGNOSIS
    - UC-REQUEST-ISOLATED-NODE-DIAGNOSIS
    - SB-OPERATOR-ISOLATED-DIAGNOSIS
    - SB-ISOLATED-DIAGNOSIS-OTHER-OWNER
    - SB-READONLY-SURICATA-NO-EXECUTION
    - SB-ISOLATED-DIAGNOSIS-CANCELLATION
    - SB-ISOLATED-DIAGNOSIS-UNKNOWN
    - SB-ISOLATED-DIAGNOSIS-REPLAY
    - SB-ISOLATED-DIAGNOSIS-UNAVAILABLE
    - SB-ISOLATED-DIAGNOSIS-REVOKED
  modify: []
  remove: []
unaffected:
  - id: BC-HOMES-AND-OPERATION
    cause: BR-OPERATOR-ISOLATED-DIAGNOSIS
    relationship: applies-to
    digest: sha256:6f6e0f7321bdcca2d21aad1e1add3390314a4a5f505705f168c9d011206708bc
    cause-digest: sha256:98afd25cb9c4ffb31be77293e6ab130ff94c2ffb484efd23c25e9f46c95c713f
    reason: The context already owns authorized machine diagnosis; the isolated profile adds no household authority or new context boundary.
---

## Problem

The operator can ask for fixed readings, but cannot explicitly request a bounded isolated engine diagnosis with durable execution identity, independent machine policy and attributable recovery.

## Intended Product Outcome

One operator explicitly requests an isolated diagnosis on the selected node, using only attributed evidence and a qualified locally processed engine. The reading-only profile and all family/personal agents retain their existing restrictions.

## Rationale

This materializes the owner-approved phase 4 scope of #660 under #656. The owner authorized the phased design, documentation changes and unattended implementation on the shared branch on 29 December 2026. Phase 3's actual CLI/core experiments selected the first bounded adapter candidate. The owner preapproved implementing the phased design, including this evidence-only profile, and authorized all work on the separate integration branch. This records that existing authorization; it introduces no repository-write or machine-action permission. Product apply, acceptance into main and deployment remain separate outcomes.

## Affected Product Areas

Private operator diagnosis, machine permissions, observable execution progress and recovery. No family capability or machine-change confirmation is widened.

## Open Questions

None for this evidence-only profile. Repository preparation, artifact application and their confirmations remain later owning changes.

## Product Acceptance

The rule, use case and examples express explicit operator admission, one selected node, isolated evidence scope, provenance, refusal, cancellation and recovery without an automatic second run.

## Out of Scope

Repository writes, infrastructure application, hosted-provider exceptions, owner-login imports, fleet rollout and changes to other product definitions.
