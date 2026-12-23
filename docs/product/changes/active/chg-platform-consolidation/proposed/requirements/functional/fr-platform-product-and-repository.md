---
id: FR-PLATFORM-PRODUCT-AND-REPOSITORY
type: functional-requirement
title: Reconcile the integrated platform product definition and the 27 proposals
status: draft
derived-from:
- UC-OPERATE-INTEGRATED-PLATFORM
- CON-PRODUCT-CURRENT-SCOPE
verification:
- id: CASE-1
  scenario: Map every source Product Change to its retained, changed, deferred or superseded outcome and central
    issue, with immutable provenance.
- id: CASE-2
  scenario: Propose changed vision/scope and complete actor/journey/rule/requirement artifacts; same-chat household
    decisions replace the Inbox detour while household ownership remains explicit.
- id: CASE-3
  scenario: Cover knowledge, memory types, JSON/YAML instructions, governed skills, files, Home Assistant, nodes,
    telemetry and migration; research/development stay compatible rather than primary household goals.
- id: CASE-4
  scenario: Record observable quality scenarios, measured baselines and targets still requiring agreement; validation
    does not establish approval or implementation.
---

## Requirement

DomusMind MUST be the single product and development repository. Herd agents and the Rust knowledge engine retain clear subsystem responsibilities. One coherent change MAY span subsystems in one branch/worktree. Framework and integration concerns MUST remain outside household domain rules.

## Rationale

Define one DomusMind family agent platform, preserving useful Herd/Yaker subsystem boundaries and tracing all 27 proposals without silently approving every historical idea. Tracking: [#444](https://github.com/juangcarmona/domusmind/issues/444)
