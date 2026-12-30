---
id: CHG-WEB-APP-DECISIONS
type: product-change
title: Record how the web app works and add the examples that it was missing
status: applied
base-revision: '5624221247de0b24e8d34bd89128fccb889745a7'
operations:
  add:
    - SB-AGENDA-OPENS-ON-TODAY
    - SB-AGENDA-SCOPE-KEEPS-MODE-AND-DATE
    - SB-AGENDA-BOARD-OPENS-ONE-PERSON
    - SB-AGENDA-ENTRIES-IN-ORDER
    - SB-AGENDA-PERSON-DAY-IS-A-TIMELINE
    - SB-AGENDA-ADD-IN-CONTEXT
    - SB-AGENDA-ADD-FROM-WEEK
    - SB-AGENDA-ENTRY-OPENS-IN-PLACE
    - SB-AGENDA-MONTH-SHOWS-A-DAY
    - SB-AGENDA-PHONE-SAME-PRODUCT
    - SB-AGENDA-IMPORTED-ENTRY-SAYS-ITS-SOURCE
    - SB-AGENDA-OUTLOOK-EXPIRED
    - SB-WEB-PHONE-NAVIGATION
    - SB-WEB-CAPTURE-STAYS-LOCAL
    - SB-WEB-CONNECTION-IS-READABLE
    - SB-WEB-SYNC-ALL-SHOWS-FAILURE
    - SB-WEB-CHANGE-CONNECTION
  modify:
    - FR-AGENDA-DEFAULT-ENTRY
    - FR-WEB-APP-SHELL
    - FR-AGENDA-SCOPE-AND-MODE-SWITCHING
    - FR-AGENDA-CREATE-IN-CONTEXT
    - FR-AGENDA-ENTRY-TYPES-DISTINGUISHABLE
    - FR-AGENDA-EXTERNAL-ENTRY-PRESENTATION
    - FR-AGENDA-HOUSEHOLD-DAY-BOARD
    - FR-AGENDA-INSPECT-ENTRY
    - FR-AGENDA-LINKABLE-STATE
    - FR-AGENDA-MEMBER-DAY-TIMELINE
    - FR-AGENDA-MONTH-VIEW
    - FR-AGENDA-WEEK-VIEW
    - FR-WEB-LOCAL-CAPTURE
    - FR-WEB-CONTEXTUAL-DETAIL-PATTERNS
    - FR-WEB-CALENDAR-CONNECTIONS-SECTION
    - FR-WEB-SETTINGS-SURFACE
    - SB-WEB-SETTINGS-OPENS-ON-PROFILE
    - UC-WEB-MOVE-BETWEEN-SURFACES
    - UC-WEB-MANAGE-SETTINGS
    - UC-AGENDA-NAVIGATE
    - UC-AGENDA-INSPECT-ENTRY
    - UC-AGENDA-CREATE-FROM-AGENDA
  remove: []
unaffected:
  - id: QR-AGENDA-MOBILE-PARITY
    cause: UC-AGENDA-CREATE-FROM-AGENDA
    relationship: applies-to
    digest: sha256:7096274135e4808dfaec9a30523645cebc0e11bfad842b073078f08052633187
    cause-digest: sha256:d8e18c21d14a7b50b62db989c3360720412e377f6b5d0379a700392cbd62aa6d
    reason: "It does not depend on the sections of Settings, the layout of the week and the month, the step to edit an entry or the list of surfaces."
  - id: QR-PRODUCT-CAPTURE-EASIER-THAN-REMEMBERING
    cause: UC-AGENDA-CREATE-FROM-AGENDA
    relationship: applies-to
    digest: sha256:8481194f2c3fb06e4c6d24ab85b116e0f6f08200e1ece492593e2eb554a4e8ac
    cause-digest: sha256:d8e18c21d14a7b50b62db989c3360720412e377f6b5d0379a700392cbd62aa6d
    reason: "It does not depend on the sections of Settings, the layout of the week and the month, the step to edit an entry or the list of surfaces."
  - id: QR-AGENDA-MOBILE-PARITY
    cause: UC-AGENDA-INSPECT-ENTRY
    relationship: applies-to
    digest: sha256:7096274135e4808dfaec9a30523645cebc0e11bfad842b073078f08052633187
    cause-digest: sha256:1382edcab705450a9a4104df8558ec9c3cfcc2203ec956e10c122f6b9953d547
    reason: "It does not depend on the sections of Settings, the layout of the week and the month, the step to edit an entry or the list of surfaces."
  - id: QR-AGENDA-MOBILE-PARITY
    cause: UC-AGENDA-NAVIGATE
    relationship: applies-to
    digest: sha256:7096274135e4808dfaec9a30523645cebc0e11bfad842b073078f08052633187
    cause-digest: sha256:0e93eb4e2202c85e7efedbe0b55af802aa0970053e80179ff1683cf4b64a951d
    reason: "It does not depend on the sections of Settings, the layout of the week and the month, the step to edit an entry or the list of surfaces."
  - id: QR-WEB-CONTENT-OVER-CHROME
    cause: UC-WEB-MANAGE-SETTINGS
    relationship: applies-to
    digest: sha256:2c69639ca2b2671411675f4b9c68fef916c646f7ab3c3d45b6d5514629aca541
    cause-digest: sha256:de447e9b0726988c214e140ed4b51aa09caf266929baea6dd00766c9d69f354b
    reason: "It does not depend on the sections of Settings, the layout of the week and the month, the step to edit an entry or the list of surfaces."
  - id: QR-WEB-MOBILE-SAME-PRODUCT
    cause: UC-WEB-MANAGE-SETTINGS
    relationship: applies-to
    digest: sha256:0b38079d5c55a3bcc863ca9b9903dc959910db3df187576c9c9522546b605047
    cause-digest: sha256:de447e9b0726988c214e140ed4b51aa09caf266929baea6dd00766c9d69f354b
    reason: "It does not depend on the sections of Settings, the layout of the week and the month, the step to edit an entry or the list of surfaces."
  - id: QR-WEB-MOBILE-SAME-PRODUCT
    cause: UC-WEB-MOVE-BETWEEN-SURFACES
    relationship: applies-to
    digest: sha256:0b38079d5c55a3bcc863ca9b9903dc959910db3df187576c9c9522546b605047
    cause-digest: sha256:23eeb7cb7cb09d8cec7e7f5df2ee3c9eb8548f0beb7bc95d8b8e307d7030c7e1
    reason: "It does not depend on the sections of Settings, the layout of the week and the month, the step to edit an entry or the list of surfaces."
  - id: FR-WEB-CONFIRM-DISCONNECT
    cause: UC-WEB-MANAGE-SETTINGS
    relationship: derived-from
    digest: sha256:1cbeb290a7623298a0504c813901a94e5f7e4d678de0dd33b13e9b659f85d640
    cause-digest: sha256:de447e9b0726988c214e140ed4b51aa09caf266929baea6dd00766c9d69f354b
    reason: "It does not depend on the sections of Settings, the layout of the week and the month, the step to edit an entry or the list of surfaces."
  - id: SB-AGENDA-MEMBER-LIST-ITEMS-READ-ONLY
    cause: UC-AGENDA-INSPECT-ENTRY
    relationship: illustrates
    digest: sha256:8231ad3d04776f037c212779854491d81a971d0eca1fd320e617a373d65c93df
    cause-digest: sha256:1382edcab705450a9a4104df8558ec9c3cfcc2203ec956e10c122f6b9953d547
    reason: "It does not depend on the sections of Settings, the layout of the week and the month, the step to edit an entry or the list of surfaces."
  - id: SB-WEB-NAVIGATE-AGENDA-TO-LISTS
    cause: UC-WEB-MOVE-BETWEEN-SURFACES
    relationship: illustrates
    digest: sha256:303e18c78fda63501c895e2f4a6363ee25af876e7578457fe19099932cd9a6fc
    cause-digest: sha256:23eeb7cb7cb09d8cec7e7f5df2ee3c9eb8548f0beb7bc95d8b8e307d7030c7e1
    reason: "It does not depend on the sections of Settings, the layout of the week and the month, the step to edit an entry or the list of surfaces."
  - id: JRN-PRODUCT-WHAT-MATTERS-TODAY
    cause: UC-AGENDA-CREATE-FROM-AGENDA
    relationship: steps[].use-case
    digest: sha256:0141c11a6de8436467e7c0007acec5cd3b70927d7eae149b31b82f7cb685ad7f
    cause-digest: sha256:d8e18c21d14a7b50b62db989c3360720412e377f6b5d0379a700392cbd62aa6d
    reason: "It does not depend on the sections of Settings, the layout of the week and the month, the step to edit an entry or the list of surfaces."
  - id: JRN-PRODUCT-WHAT-MATTERS-TODAY
    cause: UC-AGENDA-INSPECT-ENTRY
    relationship: steps[].use-case
    digest: sha256:0141c11a6de8436467e7c0007acec5cd3b70927d7eae149b31b82f7cb685ad7f
    cause-digest: sha256:1382edcab705450a9a4104df8558ec9c3cfcc2203ec956e10c122f6b9953d547
    reason: "It does not depend on the sections of Settings, the layout of the week and the month, the step to edit an entry or the list of surfaces."
  - id: JRN-PRODUCT-WHAT-MATTERS-TODAY
    cause: UC-AGENDA-NAVIGATE
    relationship: steps[].use-case
    digest: sha256:0141c11a6de8436467e7c0007acec5cd3b70927d7eae149b31b82f7cb685ad7f
    cause-digest: sha256:0e93eb4e2202c85e7efedbe0b55af802aa0970053e80179ff1683cf4b64a951d
    reason: "It does not depend on the sections of Settings, the layout of the week and the month, the step to edit an entry or the list of surfaces."
---

## Problem

The model describes a Settings surface with three sections, a week of positioned blocks, a month that opens the day, an entry with a separate Edit step and a navigation with five surfaces. The app works in another way in each of them. Most requirements of the Agenda and of the web app have only plain scenarios.

## Intended Product Outcome

Settings opens on the profile of the person and repeats no other surface. The board shows the household first. A day of the week starts something new for a person. The Agenda says when Outlook has to be connected again. The month, the week, the detail of an entry and the navigation are described as they work, and each one has examples.

## Rationale

The owner approved each point on 30 December 2026, while the specification of the web app was being retired (#612). Where the app needs fewer steps than the model asked for, the model follows the app. The addresses of the old Today and Planning screens no longer exist, and an unknown address opens the Agenda of today.

## Affected Product Areas

The Agenda, the shell of the web app and Settings.

## Open Questions

None.

## Product Acceptance

- The examples that this change adds are cited by browser tests that pass.
- The specification of the web app can be removed without losing a rule.

## Out of Scope

Reminders in the web app (#462), the visual cleanup of the product (#583) and the translation of older texts (#647).
