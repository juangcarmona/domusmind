---
id: CHG-PRIVATE-LISTS
type: product-change
title: Keep personal lists private across every surface
status: applied
base-revision: '1fff156676706b00546346b32446ed6e48c9ca05'
operations:
  add:
    - SB-LISTS-EXISTING-STAY-SHARED
    - SB-LISTS-PRIVATE-AT-CREATION
    - SB-LISTS-SHARED-BY-DEFAULT
    - SB-LISTS-CREATOR-PRIVACY-ROUNDTRIP
    - SB-LISTS-PRIVATE-DIRECT-AND-LINKED-READS
    - SB-LISTS-PRIVATE-WRITES
    - SB-LISTS-PRIVATE-AGENDA
    - SB-LISTS-PRIVATE-CHILD-MANAGER
    - SB-LISTS-PRIVATE-CONVERSATIONS
    - SB-LISTS-PRIVACY-CHANGED-PENDING-WORK
  modify:
    - BR-LISTS-PRIVATE-LIST
    - UC-LISTS-CREATE-LIST
    - UC-LISTS-MAKE-LIST-PRIVATE
    - BR-LISTS-HOUSEHOLD-SCOPED
    - BR-AGENDA-LIST-ITEMS-HOUSEHOLD-ROW
    - BR-LISTS-AGENDA-PROJECTION
    - FR-LISTS-AGENDA-PROJECTION
    - UC-LISTS-SEE-ITEMS-IN-AGENDA
    - FR-LISTS-BROWSE-LISTS
    - FR-LISTS-OPEN-LIST
    - FR-LISTS-PLAN-LIST-CUE
    - FR-LISTS-PRIVATE-LIST
  remove: []
unaffected:
  - id: "BC-LISTS"
    cause: "BR-LISTS-AGENDA-PROJECTION"
    relationship: "applies-to"
    digest: "sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec"
    cause-digest: "sha256:62e18de925caf37886c7a55d81599b0d81647265565b307e6421770eb137bb4e"
    reason: "The existing capture, reuse, read-only projection or household-placement obligation remains valid for eligible shared lists; the modified privacy rule governs audience without changing this obligation."
  - id: "BC-LISTS"
    cause: "BR-LISTS-HOUSEHOLD-SCOPED"
    relationship: "applies-to"
    digest: "sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec"
    cause-digest: "sha256:f79067046e7aaeec19a5edf1192844f04361a1ae1f0bd8716a256da6de922037"
    reason: "The existing capture, reuse, read-only projection or household-placement obligation remains valid for eligible shared lists; the modified privacy rule governs audience without changing this obligation."
  - id: "BC-LISTS"
    cause: "BR-LISTS-PRIVATE-LIST"
    relationship: "applies-to"
    digest: "sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec"
    cause-digest: "sha256:b51dc4c5862d972ec8f2f55a0622d1e1e500053f8659411e5af22ff339418226"
    reason: "The existing capture, reuse, read-only projection or household-placement obligation remains valid for eligible shared lists; the modified privacy rule governs audience without changing this obligation."
  - id: "QR-LISTS-FRICTIONLESS-CAPTURE"
    cause: "UC-LISTS-CREATE-LIST"
    relationship: "applies-to"
    digest: "sha256:c49275adaa16e46f1d1613af96372c572b5562e38912ce8db7693be665d6e4ec"
    cause-digest: "sha256:d09cdf1d074de6d3351c05f5902c73bef1c2d79497ad44a626906942f8a2ada1"
    reason: "The existing capture, reuse, read-only projection or household-placement obligation remains valid for eligible shared lists; the modified privacy rule governs audience without changing this obligation."
  - id: "QR-PRODUCT-CAPTURE-EASIER-THAN-REMEMBERING"
    cause: "UC-LISTS-CREATE-LIST"
    relationship: "applies-to"
    digest: "sha256:8481194f2c3fb06e4c6d24ab85b116e0f6f08200e1ece492593e2eb554a4e8ac"
    cause-digest: "sha256:d09cdf1d074de6d3351c05f5902c73bef1c2d79497ad44a626906942f8a2ada1"
    reason: "The existing capture, reuse, read-only projection or household-placement obligation remains valid for eligible shared lists; the modified privacy rule governs audience without changing this obligation."
  - id: "FR-AGENDA-HOUSEHOLD-DAY-BOARD"
    cause: "BR-AGENDA-LIST-ITEMS-HOUSEHOLD-ROW"
    relationship: "derived-from"
    digest: "sha256:e5a33e0401bf86e8f43396c1632323e47d98bbe616d0dff5560990cac94bb46f"
    cause-digest: "sha256:16dd07d8f83df958b72c63fd40fd54adf65b4d2512489ffce2b6ba28ff3342d1"
    reason: "The existing capture, reuse, read-only projection or household-placement obligation remains valid for eligible shared lists; the modified privacy rule governs audience without changing this obligation."
  - id: "FR-LISTS-CREATE-LIST"
    cause: "UC-LISTS-CREATE-LIST"
    relationship: "derived-from"
    digest: "sha256:25c9cc803d305300a243539bd99da341cbda24a290f61af4894dbd02f91b0e6d"
    cause-digest: "sha256:d09cdf1d074de6d3351c05f5902c73bef1c2d79497ad44a626906942f8a2ada1"
    reason: "The existing capture, reuse, read-only projection or household-placement obligation remains valid for eligible shared lists; the modified privacy rule governs audience without changing this obligation."
  - id: "FR-LISTS-OPEN-IN-LISTS-FROM-AGENDA"
    cause: "UC-LISTS-SEE-ITEMS-IN-AGENDA"
    relationship: "derived-from"
    digest: "sha256:00be8afe37f9e04582406454abf5e6bb4f394de32de4fa37962be492af0e6d72"
    cause-digest: "sha256:7b3ce2b92bec52320d634eb653de6b977572c0dbdf4325652f687766d29bad65"
    reason: "The existing capture, reuse, read-only projection or household-placement obligation remains valid for eligible shared lists; the modified privacy rule governs audience without changing this obligation."
  - id: "UC-AGENDA-VIEW-HOUSEHOLD-AGENDA"
    cause: "BR-AGENDA-LIST-ITEMS-HOUSEHOLD-ROW"
    relationship: "governed-by"
    digest: "sha256:48ba472a1b3007a05e546fc9409b20a6f48bc4c9da1ef0b62c69ccb243751f82"
    cause-digest: "sha256:16dd07d8f83df958b72c63fd40fd54adf65b4d2512489ffce2b6ba28ff3342d1"
    reason: "The existing capture, reuse, read-only projection or household-placement obligation remains valid for eligible shared lists; the modified privacy rule governs audience without changing this obligation."
  - id: "UC-LISTS-CLEAR-ITEM-SCHEDULE"
    cause: "BR-LISTS-AGENDA-PROJECTION"
    relationship: "governed-by"
    digest: "sha256:05f0d58c57bd00c204408ac467a377cf46cb4cd0c45a8ac8c55b715000691046"
    cause-digest: "sha256:62e18de925caf37886c7a55d81599b0d81647265565b307e6421770eb137bb4e"
    reason: "The existing capture, reuse, read-only projection or household-placement obligation remains valid for eligible shared lists; the modified privacy rule governs audience without changing this obligation."
  - id: "UC-LISTS-SCHEDULE-ITEM"
    cause: "BR-LISTS-AGENDA-PROJECTION"
    relationship: "governed-by"
    digest: "sha256:5b2e3601d86578a482750ded8406f3b40f0df108251b785d75972f89a27028a9"
    cause-digest: "sha256:62e18de925caf37886c7a55d81599b0d81647265565b307e6421770eb137bb4e"
    reason: "The existing capture, reuse, read-only projection or household-placement obligation remains valid for eligible shared lists; the modified privacy rule governs audience without changing this obligation."
  - id: "SB-LISTS-ARCHIVED-LEAVES-AGENDA"
    cause: "BR-LISTS-AGENDA-PROJECTION"
    relationship: "illustrates"
    digest: "sha256:ac4c5d2ca0ad3d643f8333743e6db4ef68d314183167527bb1de9c22ec9f4d2f"
    cause-digest: "sha256:62e18de925caf37886c7a55d81599b0d81647265565b307e6421770eb137bb4e"
    reason: "The existing shared-list example and its outcome remain valid; private-list audience coverage is supplied by the new dedicated behaviours."
  - id: "SB-LISTS-CHECKED-ITEM-STAYS-IN-AGENDA"
    cause: "BR-LISTS-AGENDA-PROJECTION"
    relationship: "illustrates"
    digest: "sha256:b39da8440e6bb567d87d951698c935b3d9dff0f5bc564bd8f9c27a362cf0fd26"
    cause-digest: "sha256:62e18de925caf37886c7a55d81599b0d81647265565b307e6421770eb137bb4e"
    reason: "The existing shared-list example and its outcome remain valid; private-list audience coverage is supplied by the new dedicated behaviours."
  - id: "SB-LISTS-CLEAR-TIMING"
    cause: "BR-LISTS-AGENDA-PROJECTION"
    relationship: "illustrates"
    digest: "sha256:fb816b34f5338e59dc16ac188f414b2e7020d1790f2a5d39ef1baf23a08c4a5f"
    cause-digest: "sha256:62e18de925caf37886c7a55d81599b0d81647265565b307e6421770eb137bb4e"
    reason: "The existing shared-list example and its outcome remain valid; private-list audience coverage is supplied by the new dedicated behaviours."
  - id: "SB-LISTS-CLEARED-ITEM-LEAVES-AGENDA"
    cause: "BR-LISTS-AGENDA-PROJECTION"
    relationship: "illustrates"
    digest: "sha256:435869f319b3f053ea27df3bc2eb5b8d6f9dd5a0bf910fbe2201071d409a806b"
    cause-digest: "sha256:62e18de925caf37886c7a55d81599b0d81647265565b307e6421770eb137bb4e"
    reason: "The existing shared-list example and its outcome remain valid; private-list audience coverage is supplied by the new dedicated behaviours."
  - id: "SB-LISTS-DUE-TODAY-IN-AGENDA"
    cause: "BR-LISTS-AGENDA-PROJECTION"
    relationship: "illustrates"
    digest: "sha256:e6df1ad8bf5fd5a70a423032de6fbd1f91c568ab0251ff5ccf5ce4a23c60726e"
    cause-digest: "sha256:62e18de925caf37886c7a55d81599b0d81647265565b307e6421770eb137bb4e"
    reason: "The existing shared-list example and its outcome remain valid; private-list audience coverage is supplied by the new dedicated behaviours."
  - id: "SB-LISTS-REMOVE-DATED-ITEM"
    cause: "BR-LISTS-AGENDA-PROJECTION"
    relationship: "illustrates"
    digest: "sha256:4442edd8e796c9f1856ce5e901174968915b83c88ff80249c50fdcb1b2126c3e"
    cause-digest: "sha256:62e18de925caf37886c7a55d81599b0d81647265565b307e6421770eb137bb4e"
    reason: "The existing shared-list example and its outcome remain valid; private-list audience coverage is supplied by the new dedicated behaviours."
  - id: "SB-LISTS-CREATE-LINKED-TO-PLAN"
    cause: "UC-LISTS-CREATE-LIST"
    relationship: "illustrates"
    digest: "sha256:4e14bcad3e1cb911e53dc7975241e0ceab0a6953a1ea11fbfe67b921a2e51450"
    cause-digest: "sha256:d09cdf1d074de6d3351c05f5902c73bef1c2d79497ad44a626906942f8a2ada1"
    reason: "The existing shared-list example and its outcome remain valid; private-list audience coverage is supplied by the new dedicated behaviours."
  - id: "SB-LISTS-CREATE-NAME-ONLY"
    cause: "UC-LISTS-CREATE-LIST"
    relationship: "illustrates"
    digest: "sha256:67ca544ab5591dbd2d620615cf09d68da36f4a8da202529356e9f571083ec2ed"
    cause-digest: "sha256:d09cdf1d074de6d3351c05f5902c73bef1c2d79497ad44a626906942f8a2ada1"
    reason: "The existing shared-list example and its outcome remain valid; private-list audience coverage is supplied by the new dedicated behaviours."
  - id: "SB-LISTS-CHECKED-ITEM-STAYS-IN-AGENDA"
    cause: "UC-LISTS-SEE-ITEMS-IN-AGENDA"
    relationship: "illustrates"
    digest: "sha256:b39da8440e6bb567d87d951698c935b3d9dff0f5bc564bd8f9c27a362cf0fd26"
    cause-digest: "sha256:7b3ce2b92bec52320d634eb653de6b977572c0dbdf4325652f687766d29bad65"
    reason: "The existing shared-list example and its outcome remain valid; private-list audience coverage is supplied by the new dedicated behaviours."
  - id: "SB-LISTS-CLEARED-ITEM-LEAVES-AGENDA"
    cause: "UC-LISTS-SEE-ITEMS-IN-AGENDA"
    relationship: "illustrates"
    digest: "sha256:435869f319b3f053ea27df3bc2eb5b8d6f9dd5a0bf910fbe2201071d409a806b"
    cause-digest: "sha256:7b3ce2b92bec52320d634eb653de6b977572c0dbdf4325652f687766d29bad65"
    reason: "The existing shared-list example and its outcome remain valid; private-list audience coverage is supplied by the new dedicated behaviours."
  - id: "SB-LISTS-DUE-TODAY-IN-AGENDA"
    cause: "UC-LISTS-SEE-ITEMS-IN-AGENDA"
    relationship: "illustrates"
    digest: "sha256:e6df1ad8bf5fd5a70a423032de6fbd1f91c568ab0251ff5ccf5ce4a23c60726e"
    cause-digest: "sha256:7b3ce2b92bec52320d634eb653de6b977572c0dbdf4325652f687766d29bad65"
    reason: "The existing shared-list example and its outcome remain valid; private-list audience coverage is supplied by the new dedicated behaviours."
  - id: "SB-LISTS-OPEN-FROM-AGENDA"
    cause: "UC-LISTS-SEE-ITEMS-IN-AGENDA"
    relationship: "illustrates"
    digest: "sha256:2f8cb66e8c8f01b6ed3a8c9b8060e5fb60ef8533561b32e76e8a98eeaa2a89ca"
    cause-digest: "sha256:7b3ce2b92bec52320d634eb653de6b977572c0dbdf4325652f687766d29bad65"
    reason: "The existing shared-list example and its outcome remain valid; private-list audience coverage is supplied by the new dedicated behaviours."
  - id: "SB-LISTS-PLAN-SHOWS-LIST-CUE"
    cause: "UC-LISTS-SEE-ITEMS-IN-AGENDA"
    relationship: "illustrates"
    digest: "sha256:3169ca4492683504ddb7d24d63cfb2413048b80ebfe6b27bc5b66ca7731661dd"
    cause-digest: "sha256:7b3ce2b92bec52320d634eb653de6b977572c0dbdf4325652f687766d29bad65"
    reason: "The existing shared-list example and its outcome remain valid; private-list audience coverage is supplied by the new dedicated behaviours."
  - id: "JRN-LISTS-REUSE-A-LIST"
    cause: "UC-LISTS-CREATE-LIST"
    relationship: "steps[].use-case"
    digest: "sha256:b6207a0738ce655272ca0575c950bc6a5b5fc830ca0e9dc116365b2e9eff73dc"
    cause-digest: "sha256:d09cdf1d074de6d3351c05f5902c73bef1c2d79497ad44a626906942f8a2ada1"
    reason: "The existing capture, reuse, read-only projection or household-placement obligation remains valid for eligible shared lists; the modified privacy rule governs audience without changing this obligation."
  - id: "JRN-PRODUCT-ONBOARD-HOUSEHOLD"
    cause: "UC-LISTS-CREATE-LIST"
    relationship: "steps[].use-case"
    digest: "sha256:f21d920d853e8f4ef84be73c179bc7bb861424fc0df11e49181e4c70461a1da0"
    cause-digest: "sha256:d09cdf1d074de6d3351c05f5902c73bef1c2d79497ad44a626906942f8a2ada1"
    reason: "The existing capture, reuse, read-only projection or household-placement obligation remains valid for eligible shared lists; the modified privacy rule governs audience without changing this obligation."
---

## Problem

Private lists are promised but their creator controls and Agenda placement remain unresolved in the model. The household-row rule puts every projected item into shared space. Unqualified browsing, detail and linked-list requirements can disclose private names and counts. Issue #621 requires the same boundary for writes and conversations.

## Intended Product Outcome

BR-LISTS-PRIVATE-LIST owns decision D7: each person can make their own lists private and share them again; dated items appear only in their Agenda. Existing manager read access to child information remains in its owning rule. Web, Agenda, Telegram and agents use that single audience boundary, including direct access, linked lookups and writes.

## Rationale

The owner decided D7 on 1 January 2027 in issue #621 and resolved questions 11 and 12 that morning: existing lists stay shared, and privacy may be chosen at creation or later. A privacy switch is misleading if a shared Plan, an identifier, an assistant or an unchecked write still reaches the list. Governing sources read for this proposal: AGENTS.md, docs/README.md, the assigned handover decision, issue #621, and the analyze-product-change skill and its references.

## Affected Product Areas

- Lists: creator-controlled visibility at creation or later, browsing, direct detail and linked-list cues. UC-LISTS-CREATE-LIST previously required every new list to be visible to everyone; its proposed flow now delegates the audience to BR-LISTS-PRIVATE-LIST.
- Agenda: private scope eligibility before placement and counting, retaining existing temporal projection semantics.
- Telegram and agents: current authorization before reads, writes and disclosure; no new channel or agent capability.
- Unaffected after reading: BR-CHILD-INFORMATION-OPEN-TO-MANAGERS, BR-TELEGRAM-CLOSED-AUDIENCE, BR-AGENT-WORK-IS-GRANTED and BR-MEMORY-IS-NOT-AUTHORITY already govern these exceptions and boundaries. BR-LISTS-ARCHIVED-READ-ONLY continues to govern archived changes.

## Open Questions

None.

## Product Acceptance

- The structured behaviours referenced by FR-LISTS-PRIVATE-LIST cover default sharing, the visibility round trip, direct and linked reads, writes, Agenda, child-manager access, conversations and pending work.
- Only the creator controls privacy; manager child-read access neither changes visibility nor authorizes writing as the child.
- All modified artifacts refer to the owning privacy rule rather than define separate audience policies.

## Out of Scope

Code, database design, API design, implementation tests, approval, application of the overlay, merge and deployment. Child action limits from D4 and reminder delivery changes from D6 remain separate. No per-item audience, selective sharing, ownership transfer or new notification channel is introduced.
