---
id: FR-PLATFORM-INTENT-GOVERNED-DELIVERY
type: functional-requirement
title: Qualify intent-governed unattended delivery and incremental local deployments
status: draft
derived-from:
- UC-OPERATE-INTEGRATED-PLATFORM
- CON-PRODUCT-CURRENT-SCOPE
verification:
- id: CASE-1
  scenario: Given the integrated definition and architecture, every admitted execution binds the exact product IDs/digests,
    applicable accepted decisions, issue scope, source/base revision, grants and operating limits.
- id: CASE-2
  scenario: Given unresolved product/architecture decisions, stale baselines or changed evidence, execution stops
    for refinement/revalidation; an agent cannot invent a new requirement, relax an acceptance test or widen policy
    to continue.
- id: CASE-3
  scenario: Given an eligible small change, independent checks/review and current policy allow the supported automatic
    steps, with meaningful contract/end-to-end evidence and traceable local artifact identity.
- id: CASE-4
  scenario: Given an incremental local deployment, deterministic startup, health and named journey checks establish
    the result; failure triggers the admitted rollback/recovery path instead of an unreviewed deployment or blind
    replay.
- id: CASE-5
  scenario: Given a legitimate intent or architecture evolution, a Product Change/ADR is proposed, reviewed and
    materialized through its owning tools; downstream specs/citations/agent context are refreshed before execution
    resumes.
- id: CASE-6
  scenario: Demonstrate the full path with one low-risk change, plus stale scope, denial, failed check, cancellation/interruption,
    bounded usage and rollback cases. Report actual unattended/local effects separately from configuration, synthetic
    tests and production promotion.
---

## Requirement

Agentic engineering and local promotion MUST bind the exact current accepted product artifacts, applicable architecture decisions, source/base revision, issue scope and authorized standing policy. Derived specs, tests and agent context MUST consume those sources rather than become a competing definition. Stale decisions, unresolved semantic scope or failed evidence MUST stop execution for governed refinement, revalidation or the admitted recovery path. Agents MAY propose Product Changes and ADRs but MUST NOT silently alter intent, acceptance, architecture, grants or operating bounds to complete a task. Eligible automatic implementation, review/integration and local deployment MUST first be qualified with current evidence and rollback under the approved policy.

## Rationale

The owner wants unattended incremental delivery that remains faithful to the decisions defining the platform, rather than a sequence of unrelated model interpretations. Tracking: [#456](https://github.com/juangcarmona/domusmind/issues/456).
