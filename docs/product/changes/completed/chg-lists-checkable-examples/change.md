---
id: CHG-LISTS-CHECKABLE-EXAMPLES
type: product-change
title: Turn nine plain scenarios of Lists into examples that a test can check
status: applied
base-revision: '5992217c'
operations:
  add:
    - SB-LISTS-CHECKED-ROW
    - SB-LISTS-CLEAR-DUE-DATE-KEEPS-REPEAT
    - SB-LISTS-COMPLETED-COLLAPSED
    - SB-LISTS-INSPECTOR-DESKTOP
    - SB-LISTS-INSPECTOR-MOBILE
    - SB-LISTS-OPEN-FROM-AGENDA
    - SB-LISTS-PLAN-SHOWS-LIST-CUE
    - SB-LISTS-RESTORE-ACTIVE-REJECTED
    - SB-LISTS-ROW-SHOWS-STATE
  modify:
    - BR-LISTS-ARCHIVED-READ-ONLY
    - FR-LISTS-OPEN-IN-LISTS-FROM-AGENDA
    - FR-LISTS-PLAN-LIST-CUE
    - FR-LISTS-RESTORE-LIST
    - FR-LISTS-ROW-STATE-CUES
    - FR-LISTS-SET-ITEM-TIMING
    - FR-LISTS-SURFACE-LAYOUT
  remove: []
unaffected:
  - id: FR-LISTS-ARCHIVE-LIST
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: derived-from
    digest: sha256:52744392c19330310abdbc3cd54c83decc4e430df0985fe8ee93218cd25c3dd7
    cause-digest: sha256:7f2193826b14d14cfb08c526c4c9699c74c896e88a0f88efee4c5441a4cf3761
    reason: "The rule only loses a note about the code. Archiving and the read-only state are the same."
  - id: UC-LISTS-ADD-ITEM
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:225a14936af4adf944fc467e7ade4f6dd560a20d6937dac48be51c3afd26663a
    cause-digest: sha256:7f2193826b14d14cfb08c526c4c9699c74c896e88a0f88efee4c5441a4cf3761
    reason: "The rule only loses a note about the code. The use case still refuses this change while the list is archived."
  - id: UC-LISTS-CLEAR-ITEM-SCHEDULE
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:05f0d58c57bd00c204408ac467a377cf46cb4cd0c45a8ac8c55b715000691046
    cause-digest: sha256:7f2193826b14d14cfb08c526c4c9699c74c896e88a0f88efee4c5441a4cf3761
    reason: "The rule only loses a note about the code. The use case still refuses this change while the list is archived."
  - id: UC-LISTS-REMOVE-ITEM
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:2a51e7adc13cc1faedcd697f14bad87a91fbc9b9ec7eaf3056c0b7d3769c8a33
    cause-digest: sha256:7f2193826b14d14cfb08c526c4c9699c74c896e88a0f88efee4c5441a4cf3761
    reason: "The rule only loses a note about the code. The use case still refuses this change while the list is archived."
  - id: UC-LISTS-REORDER-ITEMS
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:c2f711de4be452a677c289178af777c6ef0ad86bcf2470b02f6302c3beede29b
    cause-digest: sha256:7f2193826b14d14cfb08c526c4c9699c74c896e88a0f88efee4c5441a4cf3761
    reason: "The rule only loses a note about the code. The use case still refuses this change while the list is archived."
  - id: UC-LISTS-RESTORE-LIST
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:8d6749745dfdea956d173ff87481388095f41038b3308451ff609703da340667
    cause-digest: sha256:7f2193826b14d14cfb08c526c4c9699c74c896e88a0f88efee4c5441a4cf3761
    reason: "The rule only loses a note about the code. A restored list still accepts changes again."
  - id: UC-LISTS-SCHEDULE-ITEM
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:675600256096facb5293fcbf96e179ba667cd76c400e91d3d7ddf8f1ac5dcff7
    cause-digest: sha256:7f2193826b14d14cfb08c526c4c9699c74c896e88a0f88efee4c5441a4cf3761
    reason: "The rule only loses a note about the code. The use case still refuses this change while the list is archived."
  - id: UC-LISTS-SET-ITEM-IMPORTANCE
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:e9ee3917dd20c6c3b2489bb69338cd8b42597b8011f48d62341f7cd4afd1c8e7
    cause-digest: sha256:7f2193826b14d14cfb08c526c4c9699c74c896e88a0f88efee4c5441a4cf3761
    reason: "The rule only loses a note about the code. The use case still refuses this change while the list is archived."
  - id: UC-LISTS-TOGGLE-ITEM
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:591b03f8b2639723dea6a3788c966a07d62a753f8b135195463a686386cb656b
    cause-digest: sha256:7f2193826b14d14cfb08c526c4c9699c74c896e88a0f88efee4c5441a4cf3761
    reason: "The rule only loses a note about the code. The use case still refuses this change while the list is archived."
  - id: UC-LISTS-UPDATE-ITEM
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:da03e156bcb1280aeb5b60d118c85ad437d579fb7b4e5d14331e229d7b51cdc9
    cause-digest: sha256:7f2193826b14d14cfb08c526c4c9699c74c896e88a0f88efee4c5441a4cf3761
    reason: "The rule only loses a note about the code. The use case still refuses this change while the list is archived."
  - id: SB-LISTS-ARCHIVED-ITEM-ADD-REFUSED
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: illustrates
    digest: sha256:0038ac947b189a1160a6491f28e76f78013e76dc502002920186e20607e7f5ee
    cause-digest: sha256:7f2193826b14d14cfb08c526c4c9699c74c896e88a0f88efee4c5441a4cf3761
    reason: "The rule only loses a note about the code. The refusal in the example is the same."
  - id: SB-LISTS-ARCHIVED-ITEM-CHECK-REFUSED
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: illustrates
    digest: sha256:8834a3ca3b477b1f900624b572904757d29a12b19f8f307e3b2d773a045875f8
    cause-digest: sha256:7f2193826b14d14cfb08c526c4c9699c74c896e88a0f88efee4c5441a4cf3761
    reason: "The rule only loses a note about the code. The refusal in the example is the same."
---

## Problem

Six requirements of Lists describe how to verify them with plain text and not with a Structured Behaviour. A test cannot cite one of those sentences alone, so nobody can see whether it is checked.

Two artifacts also describe defects of the code that no longer exist: that an archived list accepts changes, and that one part of the timing of an item cannot be cleared alone.

## Intended Product Outcome

Each of those sentences is a Structured Behaviour with its Given, When and Then. The requirements refer to them. What the product must do does not change.

The two notes about the code are removed. The model says what the product does, and not what the code lacks.

## Rationale

The owner decided on 29 December 2026 that Structured Behaviours, and the end-to-end tests that cite them, are the source of truth for behaviour. The Lists pilot (#610) found that nine sentences were out of reach for a test.

| Before | After |
| --- | --- |
| Two scenarios about the list cue of a Plan, which say the same | SB-LISTS-PLAN-SHOWS-LIST-CUE |
| One scenario about the layout on a desktop and on a phone | SB-LISTS-INSPECTOR-DESKTOP and SB-LISTS-INSPECTOR-MOBILE |
| Six more scenarios | One Structured Behaviour each |

SB-LISTS-CLEAR-DUE-DATE-KEEPS-REPEAT uses a weekly repeat. Monthly and yearly repeats have an open decision in #616.

## Affected Product Areas

Lists, and the items and cues of Lists in the Agenda.

## Open Questions

None.

## Product Acceptance

- Every scenario of the changed requirements is a Structured Behaviour that a test can cite.
- Each one says the same as the sentence that it replaces.

## Out of Scope

- The three scenarios of FR-LISTS-PRIVATE-LIST. They wait until private lists are built.
- Monthly and yearly repeats (#616).
- Tests and code.
