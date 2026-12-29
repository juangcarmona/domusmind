---
id: CHG-LISTS-BROWSE-ARCHIVE
type: product-change
title: Say how a household finds its archived lists and what they show
status: applied
base-revision: 'c8016efc'
operations:
  add:
    - SB-LISTS-BROWSE-ARCHIVED
    - SB-LISTS-ARCHIVED-OPEN
    - SB-LISTS-ARCHIVED-LEAVES-AGENDA
    - SB-LISTS-ARCHIVED-PLAN-CUE
    - SB-LISTS-ARCHIVED-CHANGE-REFUSED
  modify:
    - BR-LISTS-ARCHIVED-READ-ONLY
    - BR-LISTS-ARCHIVE-STATE
    - BR-LISTS-AGENDA-PROJECTION
    - SB-LISTS-BROWSE-EXCLUDES-ARCHIVED
    - UC-LISTS-BROWSE-LISTS
    - FR-LISTS-BROWSE-LISTS
    - FR-LISTS-AGENDA-PROJECTION
    - FR-LISTS-ARCHIVE-LIST
    - FR-LISTS-PLAN-LIST-CUE
    - UC-LISTS-SEE-ITEMS-IN-AGENDA
    - UC-LISTS-ADD-ITEM
  remove: []
unaffected:
  - id: BC-LISTS
    cause: BR-LISTS-AGENDA-PROJECTION
    relationship: applies-to
    digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    cause-digest: sha256:c60ba31adcbc7f86578a7252565b861dfa4ee7947ba018a1f9b9a40f82306967
    reason: "The boundary of the context does not change."
  - id: QR-LISTS-FRICTIONLESS-CAPTURE
    cause: UC-LISTS-ADD-ITEM
    relationship: applies-to
    digest: sha256:c49275adaa16e46f1d1613af96372c572b5562e38912ce8db7693be665d6e4ec
    cause-digest: sha256:f165e711919566ba03f2a4ad0ea63dc16beffd9e2b93e2db5351d3caf5148768
    reason: "Only a note on the state of the code was removed. The behaviour is the same."
  - id: QR-PRODUCT-CAPTURE-EASIER-THAN-REMEMBERING
    cause: UC-LISTS-ADD-ITEM
    relationship: applies-to
    digest: sha256:8481194f2c3fb06e4c6d24ab85b116e0f6f08200e1ece492593e2eb554a4e8ac
    cause-digest: sha256:f165e711919566ba03f2a4ad0ea63dc16beffd9e2b93e2db5351d3caf5148768
    reason: "Only a note on the state of the code was removed. The behaviour is the same."
  - id: FR-LISTS-RESTORE-LIST
    cause: BR-LISTS-ARCHIVE-STATE
    relationship: derived-from
    digest: sha256:e53b63e82d1f22e985cc4cbd1a77daf707e3059f0e20c6b78d3ed55084d23fb4
    cause-digest: sha256:4b19c0e8c48bcc8db3ca538bf54214a506caa49edf82e2732903f257bbad97c8
    reason: "Archiving and restoring work as before. The change adds what the Agenda shows meanwhile."
  - id: FR-LISTS-ADD-ITEM
    cause: UC-LISTS-ADD-ITEM
    relationship: derived-from
    digest: sha256:31ca6047288c0e531133f611eda3ba2b8c142fc5d991cc0015103929474a2ff3
    cause-digest: sha256:f165e711919566ba03f2a4ad0ea63dc16beffd9e2b93e2db5351d3caf5148768
    reason: "Only a note on the state of the code was removed. The behaviour is the same."
  - id: FR-LISTS-SURFACE-LAYOUT
    cause: UC-LISTS-ADD-ITEM
    relationship: derived-from
    digest: sha256:5ea44f937a0afd55c0bbbc9991718505e4f9bc8210b4ed845dc8c266dae22850
    cause-digest: sha256:f165e711919566ba03f2a4ad0ea63dc16beffd9e2b93e2db5351d3caf5148768
    reason: "Only a note on the state of the code was removed. The behaviour is the same."
  - id: FR-WEB-LOCAL-CAPTURE
    cause: UC-LISTS-ADD-ITEM
    relationship: derived-from
    digest: sha256:e5ac1c8084079d226d134ec0f16ac26e57e15e716b4925c8070db85b000ddc12
    cause-digest: sha256:f165e711919566ba03f2a4ad0ea63dc16beffd9e2b93e2db5351d3caf5148768
    reason: "Only a note on the state of the code was removed. The behaviour is the same."
  - id: FR-LISTS-SURFACE-LAYOUT
    cause: UC-LISTS-BROWSE-LISTS
    relationship: derived-from
    digest: sha256:5ea44f937a0afd55c0bbbc9991718505e4f9bc8210b4ed845dc8c266dae22850
    cause-digest: sha256:a7fa4ea6d5c3f9883d8ac107767c30b803c6125916e499c3a53ec11556436e41
    reason: "It is about active lists or their items. The change adds the archived lists, apart from them."
  - id: FR-WEB-COUNTS-AND-COMPRESSED-COMPLETION
    cause: UC-LISTS-BROWSE-LISTS
    relationship: derived-from
    digest: sha256:a222ff4110e33f64b652398e78b61a103ec013957a8844561515563763bb1df8
    cause-digest: sha256:a7fa4ea6d5c3f9883d8ac107767c30b803c6125916e499c3a53ec11556436e41
    reason: "It is about active lists or their items. The change adds the archived lists, apart from them."
  - id: FR-LISTS-OPEN-IN-LISTS-FROM-AGENDA
    cause: UC-LISTS-SEE-ITEMS-IN-AGENDA
    relationship: derived-from
    digest: sha256:00be8afe37f9e04582406454abf5e6bb4f394de32de4fa37962be492af0e6d72
    cause-digest: sha256:4a2b8670dfefa2357828395c285d15f925eb46b6d539b601c2ed2788fc8bac85
    reason: "The list is active in it. The change only adds what happens while a list is archived."
  - id: UC-LISTS-CLEAR-ITEM-SCHEDULE
    cause: BR-LISTS-AGENDA-PROJECTION
    relationship: governed-by
    digest: sha256:05f0d58c57bd00c204408ac467a377cf46cb4cd0c45a8ac8c55b715000691046
    cause-digest: sha256:c60ba31adcbc7f86578a7252565b861dfa4ee7947ba018a1f9b9a40f82306967
    reason: "The list is active in it. The change only adds what happens while a list is archived."
  - id: UC-LISTS-SCHEDULE-ITEM
    cause: BR-LISTS-AGENDA-PROJECTION
    relationship: governed-by
    digest: sha256:5b2e3601d86578a482750ded8406f3b40f0df108251b785d75972f89a27028a9
    cause-digest: sha256:c60ba31adcbc7f86578a7252565b861dfa4ee7947ba018a1f9b9a40f82306967
    reason: "The list is active in it. The change only adds what happens while a list is archived."
  - id: UC-LISTS-ARCHIVE-LIST
    cause: BR-LISTS-ARCHIVE-STATE
    relationship: governed-by
    digest: sha256:1b1904e7a6583bce2e708950e1b87060cdf5c7ac0ae7432036226211825a0cde
    cause-digest: sha256:4b19c0e8c48bcc8db3ca538bf54214a506caa49edf82e2732903f257bbad97c8
    reason: "Archiving and restoring work as before. The change adds what the Agenda shows meanwhile."
  - id: UC-LISTS-RESTORE-LIST
    cause: BR-LISTS-ARCHIVE-STATE
    relationship: governed-by
    digest: sha256:8d6749745dfdea956d173ff87481388095f41038b3308451ff609703da340667
    cause-digest: sha256:4b19c0e8c48bcc8db3ca538bf54214a506caa49edf82e2732903f257bbad97c8
    reason: "Archiving and restoring work as before. The change adds what the Agenda shows meanwhile."
  - id: UC-LISTS-CLEAR-ITEM-SCHEDULE
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:05f0d58c57bd00c204408ac467a377cf46cb4cd0c45a8ac8c55b715000691046
    cause-digest: sha256:4bba21525b2eeddd0b6804ef2b75bd8bc50b5129f112f49ed0f6e7bf72040df9
    reason: "The items of an archived list were already read-only. The change adds the list itself."
  - id: UC-LISTS-REMOVE-ITEM
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:2a51e7adc13cc1faedcd697f14bad87a91fbc9b9ec7eaf3056c0b7d3769c8a33
    cause-digest: sha256:4bba21525b2eeddd0b6804ef2b75bd8bc50b5129f112f49ed0f6e7bf72040df9
    reason: "The items of an archived list were already read-only. The change adds the list itself."
  - id: UC-LISTS-REORDER-ITEMS
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:c2f711de4be452a677c289178af777c6ef0ad86bcf2470b02f6302c3beede29b
    cause-digest: sha256:4bba21525b2eeddd0b6804ef2b75bd8bc50b5129f112f49ed0f6e7bf72040df9
    reason: "The items of an archived list were already read-only. The change adds the list itself."
  - id: UC-LISTS-RESTORE-LIST
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:8d6749745dfdea956d173ff87481388095f41038b3308451ff609703da340667
    cause-digest: sha256:4bba21525b2eeddd0b6804ef2b75bd8bc50b5129f112f49ed0f6e7bf72040df9
    reason: "Restoring is still the way to change an archived list again."
  - id: UC-LISTS-SCHEDULE-ITEM
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:5b2e3601d86578a482750ded8406f3b40f0df108251b785d75972f89a27028a9
    cause-digest: sha256:4bba21525b2eeddd0b6804ef2b75bd8bc50b5129f112f49ed0f6e7bf72040df9
    reason: "The items of an archived list were already read-only. The change adds the list itself."
  - id: UC-LISTS-SET-ITEM-IMPORTANCE
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:e9ee3917dd20c6c3b2489bb69338cd8b42597b8011f48d62341f7cd4afd1c8e7
    cause-digest: sha256:4bba21525b2eeddd0b6804ef2b75bd8bc50b5129f112f49ed0f6e7bf72040df9
    reason: "The items of an archived list were already read-only. The change adds the list itself."
  - id: UC-LISTS-TOGGLE-ITEM
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:591b03f8b2639723dea6a3788c966a07d62a753f8b135195463a686386cb656b
    cause-digest: sha256:4bba21525b2eeddd0b6804ef2b75bd8bc50b5129f112f49ed0f6e7bf72040df9
    reason: "The items of an archived list were already read-only. The change adds the list itself."
  - id: UC-LISTS-UPDATE-ITEM
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:da03e156bcb1280aeb5b60d118c85ad437d579fb7b4e5d14331e229d7b51cdc9
    cause-digest: sha256:4bba21525b2eeddd0b6804ef2b75bd8bc50b5129f112f49ed0f6e7bf72040df9
    reason: "The items of an archived list were already read-only. The change adds the list itself."
  - id: SB-LISTS-CHECKED-ITEM-STAYS-IN-AGENDA
    cause: BR-LISTS-AGENDA-PROJECTION
    relationship: illustrates
    digest: sha256:b39da8440e6bb567d87d951698c935b3d9dff0f5bc564bd8f9c27a362cf0fd26
    cause-digest: sha256:c60ba31adcbc7f86578a7252565b861dfa4ee7947ba018a1f9b9a40f82306967
    reason: "The list is active in it. The change only adds what happens while a list is archived."
  - id: SB-LISTS-CLEAR-TIMING
    cause: BR-LISTS-AGENDA-PROJECTION
    relationship: illustrates
    digest: sha256:fb816b34f5338e59dc16ac188f414b2e7020d1790f2a5d39ef1baf23a08c4a5f
    cause-digest: sha256:c60ba31adcbc7f86578a7252565b861dfa4ee7947ba018a1f9b9a40f82306967
    reason: "The list is active in it. The change only adds what happens while a list is archived."
  - id: SB-LISTS-CLEARED-ITEM-LEAVES-AGENDA
    cause: BR-LISTS-AGENDA-PROJECTION
    relationship: illustrates
    digest: sha256:435869f319b3f053ea27df3bc2eb5b8d6f9dd5a0bf910fbe2201071d409a806b
    cause-digest: sha256:c60ba31adcbc7f86578a7252565b861dfa4ee7947ba018a1f9b9a40f82306967
    reason: "The list is active in it. The change only adds what happens while a list is archived."
  - id: SB-LISTS-DUE-TODAY-IN-AGENDA
    cause: BR-LISTS-AGENDA-PROJECTION
    relationship: illustrates
    digest: sha256:e6df1ad8bf5fd5a70a423032de6fbd1f91c568ab0251ff5ccf5ce4a23c60726e
    cause-digest: sha256:c60ba31adcbc7f86578a7252565b861dfa4ee7947ba018a1f9b9a40f82306967
    reason: "The list is active in it. The change only adds what happens while a list is archived."
  - id: SB-LISTS-REMOVE-DATED-ITEM
    cause: BR-LISTS-AGENDA-PROJECTION
    relationship: illustrates
    digest: sha256:4442edd8e796c9f1856ce5e901174968915b83c88ff80249c50fdcb1b2126c3e
    cause-digest: sha256:c60ba31adcbc7f86578a7252565b861dfa4ee7947ba018a1f9b9a40f82306967
    reason: "The list is active in it. The change only adds what happens while a list is archived."
  - id: SB-LISTS-ARCHIVE
    cause: BR-LISTS-ARCHIVE-STATE
    relationship: illustrates
    digest: sha256:6c0a6878c819ada87235cd49ddfa67d8490441f05dc2a563a3f484f02bc04bf0
    cause-digest: sha256:4b19c0e8c48bcc8db3ca538bf54214a506caa49edf82e2732903f257bbad97c8
    reason: "Archiving and restoring work as before. The change adds what the Agenda shows meanwhile."
  - id: SB-LISTS-ARCHIVE-TWICE-REJECTED
    cause: BR-LISTS-ARCHIVE-STATE
    relationship: illustrates
    digest: sha256:a968324eb8311ee8ac685c0f8514ea6d8e1337253f27ca8c3fb3180d453f9364
    cause-digest: sha256:4b19c0e8c48bcc8db3ca538bf54214a506caa49edf82e2732903f257bbad97c8
    reason: "Archiving and restoring work as before. The change adds what the Agenda shows meanwhile."
  - id: SB-LISTS-RESTORE
    cause: BR-LISTS-ARCHIVE-STATE
    relationship: illustrates
    digest: sha256:aeecdcaa3868472dad35760476ef751faf801c90db5841359f38e26ef4b57e0b
    cause-digest: sha256:4b19c0e8c48bcc8db3ca538bf54214a506caa49edf82e2732903f257bbad97c8
    reason: "Archiving and restoring work as before. The change adds what the Agenda shows meanwhile."
  - id: SB-LISTS-RESTORE-ACTIVE-REJECTED
    cause: BR-LISTS-ARCHIVE-STATE
    relationship: illustrates
    digest: sha256:2b7b3dfd4cfa4adab5ea4d1366cb7b694e05f807976f6e4413ed764450aed47f
    cause-digest: sha256:4b19c0e8c48bcc8db3ca538bf54214a506caa49edf82e2732903f257bbad97c8
    reason: "Archiving and restoring work as before. The change adds what the Agenda shows meanwhile."
  - id: SB-LISTS-ARCHIVED-ITEM-ADD-REFUSED
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: illustrates
    digest: sha256:0038ac947b189a1160a6491f28e76f78013e76dc502002920186e20607e7f5ee
    cause-digest: sha256:4bba21525b2eeddd0b6804ef2b75bd8bc50b5129f112f49ed0f6e7bf72040df9
    reason: "The items of an archived list were already read-only. The change adds the list itself."
  - id: SB-LISTS-ARCHIVED-ITEM-CHECK-REFUSED
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: illustrates
    digest: sha256:8834a3ca3b477b1f900624b572904757d29a12b19f8f307e3b2d773a045875f8
    cause-digest: sha256:4bba21525b2eeddd0b6804ef2b75bd8bc50b5129f112f49ed0f6e7bf72040df9
    reason: "The items of an archived list were already read-only. The change adds the list itself."
  - id: SB-LISTS-ADD-ITEM
    cause: UC-LISTS-ADD-ITEM
    relationship: illustrates
    digest: sha256:ab8758ad6cc21c132a9d60afca8b0a664b3b2c3739d1f3b86978db3079d65e7d
    cause-digest: sha256:f165e711919566ba03f2a4ad0ea63dc16beffd9e2b93e2db5351d3caf5148768
    reason: "Only a note on the state of the code was removed. The behaviour is the same."
  - id: SB-LISTS-ARCHIVED-ITEM-ADD-REFUSED
    cause: UC-LISTS-ADD-ITEM
    relationship: illustrates
    digest: sha256:0038ac947b189a1160a6491f28e76f78013e76dc502002920186e20607e7f5ee
    cause-digest: sha256:f165e711919566ba03f2a4ad0ea63dc16beffd9e2b93e2db5351d3caf5148768
    reason: "Only a note on the state of the code was removed. The behaviour is the same."
  - id: SB-LISTS-SEQUENTIAL-CAPTURE
    cause: UC-LISTS-ADD-ITEM
    relationship: illustrates
    digest: sha256:f71db1393adbc83b54644275fa8d6f276a304a59ac74ea138432bd12ca5bfa44
    cause-digest: sha256:f165e711919566ba03f2a4ad0ea63dc16beffd9e2b93e2db5351d3caf5148768
    reason: "Only a note on the state of the code was removed. The behaviour is the same."
  - id: SB-LISTS-BROWSE-ACTIVE
    cause: UC-LISTS-BROWSE-LISTS
    relationship: illustrates
    digest: sha256:9be2ef19668384adc1d060e49bbeab9ec2542d1e91e01098f0107414f20389f6
    cause-digest: sha256:a7fa4ea6d5c3f9883d8ac107767c30b803c6125916e499c3a53ec11556436e41
    reason: "It is about active lists or their items. The change adds the archived lists, apart from them."
  - id: SB-LISTS-INSPECTOR-DESKTOP
    cause: UC-LISTS-BROWSE-LISTS
    relationship: illustrates
    digest: sha256:abdf464848fd2011bb173410ed0c2e1b7386895ffa99d7d295a4b1a2b98d50de
    cause-digest: sha256:a7fa4ea6d5c3f9883d8ac107767c30b803c6125916e499c3a53ec11556436e41
    reason: "It is about active lists or their items. The change adds the archived lists, apart from them."
  - id: SB-LISTS-INSPECTOR-MOBILE
    cause: UC-LISTS-BROWSE-LISTS
    relationship: illustrates
    digest: sha256:f4a91cc037af62eade7a3f8813fd7f62c7ed6ae3b00c0f0ac49d1d5ddc2c4e28
    cause-digest: sha256:a7fa4ea6d5c3f9883d8ac107767c30b803c6125916e499c3a53ec11556436e41
    reason: "It is about active lists or their items. The change adds the archived lists, apart from them."
  - id: SB-LISTS-CHECKED-ITEM-STAYS-IN-AGENDA
    cause: UC-LISTS-SEE-ITEMS-IN-AGENDA
    relationship: illustrates
    digest: sha256:b39da8440e6bb567d87d951698c935b3d9dff0f5bc564bd8f9c27a362cf0fd26
    cause-digest: sha256:4a2b8670dfefa2357828395c285d15f925eb46b6d539b601c2ed2788fc8bac85
    reason: "The list is active in it. The change only adds what happens while a list is archived."
  - id: SB-LISTS-CLEARED-ITEM-LEAVES-AGENDA
    cause: UC-LISTS-SEE-ITEMS-IN-AGENDA
    relationship: illustrates
    digest: sha256:435869f319b3f053ea27df3bc2eb5b8d6f9dd5a0bf910fbe2201071d409a806b
    cause-digest: sha256:4a2b8670dfefa2357828395c285d15f925eb46b6d539b601c2ed2788fc8bac85
    reason: "The list is active in it. The change only adds what happens while a list is archived."
  - id: SB-LISTS-DUE-TODAY-IN-AGENDA
    cause: UC-LISTS-SEE-ITEMS-IN-AGENDA
    relationship: illustrates
    digest: sha256:e6df1ad8bf5fd5a70a423032de6fbd1f91c568ab0251ff5ccf5ce4a23c60726e
    cause-digest: sha256:4a2b8670dfefa2357828395c285d15f925eb46b6d539b601c2ed2788fc8bac85
    reason: "The list is active in it. The change only adds what happens while a list is archived."
  - id: SB-LISTS-OPEN-FROM-AGENDA
    cause: UC-LISTS-SEE-ITEMS-IN-AGENDA
    relationship: illustrates
    digest: sha256:2f8cb66e8c8f01b6ed3a8c9b8060e5fb60ef8533561b32e76e8a98eeaa2a89ca
    cause-digest: sha256:4a2b8670dfefa2357828395c285d15f925eb46b6d539b601c2ed2788fc8bac85
    reason: "The list is active in it. The change only adds what happens while a list is archived."
  - id: SB-LISTS-PLAN-SHOWS-LIST-CUE
    cause: UC-LISTS-SEE-ITEMS-IN-AGENDA
    relationship: illustrates
    digest: sha256:3169ca4492683504ddb7d24d63cfb2413048b80ebfe6b27bc5b66ca7731661dd
    cause-digest: sha256:4a2b8670dfefa2357828395c285d15f925eb46b6d539b601c2ed2788fc8bac85
    reason: "The list is active in it. The change only adds what happens while a list is archived."
  - id: JRN-LISTS-REUSE-A-LIST
    cause: UC-LISTS-ADD-ITEM
    relationship: steps[].use-case
    digest: sha256:b6207a0738ce655272ca0575c950bc6a5b5fc830ca0e9dc116365b2e9eff73dc
    cause-digest: sha256:f165e711919566ba03f2a4ad0ea63dc16beffd9e2b93e2db5351d3caf5148768
    reason: "Only a note on the state of the code was removed. The behaviour is the same."
  - id: LC-LIST
    cause: BR-LISTS-ARCHIVE-STATE
    relationship: transitions[].governed-by
    digest: sha256:9bdff3763e9281f8aabe169bd3b49334d73def754f2a19677409ac7144513a8d
    cause-digest: sha256:4b19c0e8c48bcc8db3ca538bf54214a506caa49edf82e2732903f257bbad97c8
    reason: "Archiving and restoring work as before. The change adds what the Agenda shows meanwhile."
---

## Problem

The model says that a household can restore an archived list, and that archived lists are not shown by default. It does not say how a person finds an archived list. It also leaves open three questions about a list while it is archived: whether its dated items stay in the Agenda, whether its Plan shows it, and whether the list itself can change.

## Intended Product Outcome

A person can ask for the archived lists of the household, open one and read it. An open archived list says that it is archived and offers no change.

While a list is archived, its dated items are not in the Agenda, its Plan does not show its cue, and its name, kind, colour, Area and linked Plan do not change. All of it returns when the list is restored.

## Rationale

The owner approved these answers on 29 December 2026. Restoring is of no use when the list cannot be found. An item that nobody can complete should not ask for attention in the Agenda.

The Area is included with the name, kind, colour and Plan because it is the same kind of change to the list.

## Affected Product Areas

Lists and Agenda.

## Open Questions

None.

## Product Acceptance

- A test can cite one example for finding an archived list and one for opening it.
- A test can cite one example for each of the three answers about a list while it is archived.

## Out of Scope

- The rules on restoring and deleting.
- Tests and code.
