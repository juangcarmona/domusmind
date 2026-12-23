---
id: CHG-PLATFORM-CONSOLIDATION
type: product-change
title: One DomusMind family agent platform with governed subsystems
status: draft
base-revision: 8be6fe2179b632d83319d50cb1af649efc93f972
operations:
  add:
  - ACT-PLATFORM-OPERATOR
  - ACT-AGENT-WORKLOAD
  - UC-USE-FAMILY-PLATFORM
  - UC-OPERATE-INTEGRATED-PLATFORM
  - UC-CONTINUE-PLATFORM-AGENT-WORK
  - FR-PLATFORM-PRODUCT-AND-REPOSITORY
  - FR-PLATFORM-COMPOSITION-AND-ARTIFACTS
  - FR-PLATFORM-FAMILY-JOURNEYS
  - FR-PLATFORM-EVIDENCE-AND-RETRIEVAL
  - FR-PLATFORM-LIVING-MEMORY
  - FR-PLATFORM-GOVERNED-SKILLS
  - FR-PLATFORM-AGENT-COLLABORATION
  - FR-PLATFORM-MANAGED-INTEGRATIONS
  - FR-PLATFORM-FILE-ACCESS
  - FR-PLATFORM-TRIGGER-OWNERSHIP
  - FR-PLATFORM-NODE-AND-NETWORK-ACCESS
  - FR-PLATFORM-OPERATIONS-AND-QUALITY
  - FR-PLATFORM-MIGRATION-AND-ARCHIVAL
  - FR-PLATFORM-INTENT-GOVERNED-DELIVERY
  modify:
  - CON-PRODUCT-CURRENT-SCOPE
  - CON-PRODUCT-NO-MAGIC-AUTOMATION
  - CON-PRODUCT-HOUSEHOLD-FIRST
  remove: []
---

## Problem

The owner has selected one DomusMind product/monorepo in #442. Separate product proposals and tracker conversations currently fragment a single family-platform outcome. Current accepted scope also still describes Inbox as the mandatory action path, despite the qualified Telegram implementation.

## Intended Product Outcome

An intelligent, agentic family platform combining useful household modules, Herd specialist agents and the Rust knowledge engine, with governed evidence/memory/skills, integrations/files, node access and operations. Development uses one authoritative product definition and coherent monorepo; runtime services/artifacts/databases remain justified independently.

## Rationale

Reduce household mental load and cross-repository coordination while reusing proven systems, preserving history, domain ownership and current security/recovery boundaries.

## Affected Product Areas

All capability areas in [#442](https://github.com/juangcarmona/domusmind/issues/442). The [27-proposal source map](source-map.md) preserves origin, disposition and destination; [readiness and sequence](../../../../engineering/platform-442-refinement.md) govern refinement.

## Open Questions

- Exact layout, processes, persistence allocation and production packaging.
- Supported Aspire/.NET/MAF/Rust integration versions and contract evolution.
- Synchronous/asynchronous use cases and whether a broker is justified.
- Memory refresh/denial history, skill activation/evaluation and approved retention.
- Integration/file coverage, measured quality thresholds and migration/rollback sequence.
The product/monorepo direction is selected; these implementation decisions are not.

## Product Acceptance

- Every source proposal has a traceable retained/changed/deferred/superseded disposition and central issue.
- Proposed artifacts cover the full platform vision and current model conflicts.
- #443/#444/#445 produce current inventory, product review and the required ArcShape/ADR package before implementation readiness.
- Each child has observable acceptance, dependencies and an evidence plan; source import, live migration and archival have separate exits.
- ProductShape and applicable documentation checks pass; unresolved measurements and actual deployment limits remain explicit.

## Out of Scope

Product apply/approval, enabling workers or factory admission, code/data import, merge, production deployment, model/provider changes, repository archival and closing unrelated conversations. This is the owner-requested consolidated planning package, not an assertion that its future capabilities are delivered.


## Apply readiness

The [impact register](impact-review.md) is open. The proposal is reviewable but is not ready for product apply or implementation admission until #444 reconciles semantic impacts and the applicable decisions are accepted.

## Accepted intent as execution authority

The owner explicitly requires ProductShape product intent (what) and ArcShape architecture (how) to be defined and reconciled before they govern unattended engineering and incremental local deployments. [#444](https://github.com/juangcarmona/domusmind/issues/444), [#445](https://github.com/juangcarmona/domusmind/issues/445) and [#456](https://github.com/juangcarmona/domusmind/issues/456) record that sequence. Accepted baselines, not proposal text or model output, bind execution.
