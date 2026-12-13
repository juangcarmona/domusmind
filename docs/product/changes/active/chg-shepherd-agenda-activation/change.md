---
id: CHG-SHEPHERD-AGENDA-ACTIVATION
type: product-change
title: Activate selected-child Shepherd agenda reads with an official household time zone
status: draft
base-revision: 1b28677068c9a6b9b9dd4889e3c3172734002122
operations:
  add:
    - UC-AUTHORIZE-SHEPHERD-CHILD-AGENDA
    - FR-SHEPHERD-CHILD-AGENDA
  modify:
    - UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS
    - FR-FAMILY-HOUSEHOLD-SETTINGS
    - TERM-HOUSEHOLD-SETTINGS
  remove: []
unaffected:
  - id: FR-WEB-SETTINGS-SURFACE
    cause: UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS
    relationship: derived-from
    digest: sha256:ded16890d8ee378ace6a8f2e67f815920b569ec20eef0904e177614a0eecb44d
    cause-digest: sha256:12d2a590a5ca8bd5c0f523b08dd2894f98cd4177fc9f8aeba269238c11b971e0
    reason: "Proposed for owner review: the existing Profile/Household/Preferences structure, default Profile view and configuration entry points remain unchanged; the official timezone is a Household preference within that existing surface."
  - id: BR-AGENDA-WEEK-STARTS-ON-HOUSEHOLD-FIRST-DAY
    cause: TERM-HOUSEHOLD-SETTINGS
    relationship: uses-terms
    digest: sha256:07bbb5ad779c66a8f0349ef52a91c6631c76d0496a8e55ee752c72f68cbed000
    cause-digest: sha256:9930f1ad6e7339704b7ec9e497abde6b737d8c3a3c95ab0cf0c0786a432cb78d
    reason: "Proposed for owner review: the chosen Monday/Sunday week boundary still follows the first-day-of-week preference; establishing a timezone authority does not change this first-day rule."
  - id: BR-FAMILY-MANAGERS-ADMINISTER
    cause: TERM-HOUSEHOLD-SETTINGS
    relationship: uses-terms
    digest: sha256:30c81e45dccad3cf83e793889e39e979c6e0d753ecf7fed1f41fd9c06f6cd0df
    cause-digest: sha256:9930f1ad6e7339704b7ec9e497abde6b737d8c3a3c95ab0cf0c0786a432cb78d
    reason: "Proposed for owner review: all household settings, including the official timezone, retain the existing manager-only change boundary; no new actor authority is introduced."
  - id: BR-MEALS-WEEK-DEFINITION
    cause: TERM-HOUSEHOLD-SETTINGS
    relationship: uses-terms
    digest: sha256:96e848fe098b66954584cfe940defa059796b6349c8f7ef84f13792838a783e2
    cause-digest: sha256:9930f1ad6e7339704b7ec9e497abde6b737d8c3a3c95ab0cf0c0786a432cb78d
    reason: "Proposed for owner review: the meal week remains seven days aligned with the existing first-day preference; this proposal adds no meal-plan or week-boundary behavior."
  - id: FR-WEB-SETTINGS-SURFACE
    cause: TERM-HOUSEHOLD-SETTINGS
    relationship: uses-terms
    digest: sha256:ded16890d8ee378ace6a8f2e67f815920b569ec20eef0904e177614a0eecb44d
    cause-digest: sha256:9930f1ad6e7339704b7ec9e497abde6b737d8c3a3c95ab0cf0c0786a432cb78d
    reason: "Proposed for owner review: the existing Profile/Household/Preferences structure, default Profile view and configuration entry points remain unchanged; the official timezone is a Household preference within that existing surface."
  - id: UC-WEB-MANAGE-SETTINGS
    cause: TERM-HOUSEHOLD-SETTINGS
    relationship: uses-terms
    digest: sha256:7e168c902564d7bc6f54495ca764cc3cb6e7976fb327cba962a3176fad2ce07a
    cause-digest: sha256:9930f1ad6e7339704b7ec9e497abde6b737d8c3a3c95ab0cf0c0786a432cb78d
    reason: "Proposed for owner review: existing Settings entry points, default section, calendar connection behavior and manager-only household editing remain unchanged; the clarified preference stays in the existing Household section."
---

## Problem

Shepherd has a reviewed connector candidate, but the live deployment has no delegated
access. DomusMind's broader MCP proposal remains draft. Existing canonical settings
artifacts mention a household timezone while retaining an obsolete proposed-field
caveat; the current Family implementation does not persist that field. A server
zone or a connector preference cannot establish household authority.

## Intended Product Outcome

An authenticated household adult explicitly grants the named Shepherd integration
agenda reads for selected children. The household's manager-controlled time-zone
setting is the authoritative source for local dates and times, including assistant
queries. Revocation cuts the next read. Every household write remains excluded.

## Rationale

The owner requested one coordinated, supervised selected-child read and actual
revocation on 2026-12-13. This proposal is prepared for that decision; it records
no approval, canonical apply, live consent or value selected on the owner's behalf.
It reuses the existing household settings authority rather than defining a parallel
connector-owned zone.

## Affected Product Areas

Household settings and its existing manager-only change boundary; adult-delegated,
selected-child agenda access; date interpretation and explicit unavailable results.

## Open Questions

Owner approval of this narrow scope, the limited in-process OAuth pilot decision,
and the actual household zone value remain pending. Europe/Madrid is recommended
for confirmation, not selected automatically. Child selection and adult consent
must occur through the authenticated private DomusMind flow, never through chat.

## Product Acceptance

The owner can identify the adult grant, selected children, read-only scope and expiry.
One real Shepherd question returns only permitted events with the official local
date/zone. A real adult revocation denies a fresh read without cached payload replay.
A manager configures the official zone; an unconfigured zone blocks relative dates.

## Out of Scope

Approval of the broader MCP/write roadmap, family-member impersonation, passwords
in Herd, household writes, automatic consent, unrelated runtime activation and
inference-server changes. Technical implementation, deployment and real acceptance
retain their separate evidence.
