---
id: CHG-OPERATOR-NODE-READ
type: product-change
title: Let the operator ask Suricata about one authorized node
status: applied
base-revision: '6a76d97725b0b359c990813404677688f8329a55'
operations:
  add:
    - BR-OPERATOR-NODE-DIAGNOSIS
    - UC-ASK-OPERATOR-SURICATA
    - SB-SURICATA-OPERATOR-READS-NODE
    - SB-SURICATA-OTHER-ACCOUNT-REFUSED
    - SB-SURICATA-READONLY-REFUSES-CHANGE
    - SB-SURICATA-MISSING-EVIDENCE
    - SB-SURICATA-REVOKED-PERMISSION
    - SB-SURICATA-CANCELLED-WORK
  modify: []
  remove: []
unaffected:
  - id: BC-HOMES-AND-OPERATION
    cause: BR-OPERATOR-NODE-DIAGNOSIS
    relationship: applies-to
    digest: sha256:6f6e0f7321bdcca2d21aad1e1add3390314a4a5f505705f168c9d011206708bc
    cause-digest: sha256:ebfd89a504d05518fd2097693ac4ccebc6157b33e1b942742918b1f0dc7f6c28
    reason: The context already owns authorized machine observation; its boundary does not change.
---

## Problem

Technical agents from Herd have not been admitted into DomusMind's operator conversation and node authority. Family and ordinary personal agents must not gain machine access as a side effect.

## Intended Product Outcome

One operator-owned Suricata can inspect one selected node through independently authorized memory, load and uptime readings and return a private attributable diagnosis.

## Rationale

The owner approved the reviewed design and authorized its product and architecture integration, sequential phase issues, unattended work and the first read-only Suricata slice on 29 December 2026. Issue #657 records this slice under #656. Apply materializes only this bounded definition on the integration branch; acceptance into main and deployment remain separate.

## Affected Product Areas

Operator agents and node observation. Existing family agents and machine-change confirmations retain their current rules.

## Open Questions

None for this read-only slice. Engine selection and writable remote execution remain later phases.

## Product Acceptance

The rule, use case and examples identify the operator, selected node, evidence provenance and refusals without granting family or machine-write authority.

## Out of Scope

Machine actions, coding-engine execution, hosted-provider exceptions, fleet rollout and changes to other product artifacts.
