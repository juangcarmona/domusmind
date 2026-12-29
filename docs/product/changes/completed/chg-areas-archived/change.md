---
id: CHG-AREAS-ARCHIVED
type: product-change
title: Restore archived Areas, keep them unchanged and clear them from all the work
status: applied
base-revision: 'e46d335b'
operations:
  add:
    - BR-AREAS-ARCHIVED-READ-ONLY
    - BR-AREAS-ARCHIVED-LEAVES-WORK
    - UC-AREAS-RESTORE-AREA
    - FR-AREAS-RESTORE-AREA
    - SB-AREAS-RESTORE-AREA
    - SB-AREAS-ARCHIVED-CHANGE-REFUSED
    - SB-AREAS-ARCHIVED-LEAVES-WORK
    - SB-AREAS-FOREIGN-AREA-REJECTED
    - SB-AREAS-CHANGE-COLOUR
    - SB-AREAS-LINKED-WORK
    - SB-AREAS-SEARCH
    - SB-AREAS-FILTER-UNOWNED
    - SB-AREAS-NEW-TASK-FROM-AREA
  modify:
    - UC-AREAS-ARCHIVE-AREA
    - FR-AREAS-ARCHIVE-AREA
    - FR-AREAS-AREA-COLOR
    - FR-AREAS-LINKED-WORK
    - FR-AREAS-SEARCH-FILTER
    - FR-AREAS-CREATE-WORK-FROM-AREA
    - BC-RESPONSIBILITIES
    - BR-AREAS-ANY-MEMBER-MANAGES
    - BR-LISTS-ARCHIVED-READ-ONLY
  remove: []
unaffected:
  - id: BR-AREAS-ONE-HOUSEHOLD
    cause: BC-RESPONSIBILITIES
    relationship: applies-to
    digest: sha256:91515f7d6b7fd63353017cdcb60be50936b5a7ab7ca31ad50a12ebfac3259808
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: BR-AREAS-OWNERSHIP-EXCLUSIVE
    cause: BC-RESPONSIBILITIES
    relationship: applies-to
    digest: sha256:0139a48e2daf32671e19923ef4917d8ab38585d4a224bfdafed1735dcb5c7eb0
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: BR-PRODUCT-HOUSEHOLD-LANGUAGE
    cause: BC-RESPONSIBILITIES
    relationship: applies-to
    digest: sha256:4cd49287d1f3497a9d6c1d3bbeed577f7bc501645133e490326fe48cacf6f7ef
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: CON-PRODUCT-HOUSEHOLD-ASSETS-BOUNDARIES
    cause: BC-RESPONSIBILITIES
    relationship: applies-to
    digest: sha256:cdc3766e60717f042d2a1c5b99f93b4e62ec710bfaa9fa7c4b7fe798d661a659
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: CON-PRODUCT-HOUSEHOLD-FIRST
    cause: BC-RESPONSIBILITIES
    relationship: applies-to
    digest: sha256:40c8628e2f44fba175c52ed382f24022d58756b9784aeb6d53fc21b0348a2792
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: CON-PRODUCT-NO-MAGIC-AUTOMATION
    cause: BC-RESPONSIBILITIES
    relationship: applies-to
    digest: sha256:0921973adcf71492802dde1b34abab7b538624f599682fc2512d4ddabbb1f22a
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: CON-PRODUCT-SEPARATE-AXES
    cause: BC-RESPONSIBILITIES
    relationship: applies-to
    digest: sha256:f0adb53673dfbfd7051791182578f9ee2f44e0a37b7699c16258854579342a13
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: BC-CALENDAR
    cause: BR-AREAS-ARCHIVED-LEAVES-WORK
    relationship: applies-to
    digest: sha256:a365941e30ed9ca7e5a897db9bfbf057484fb0f87caa0c7a2dc4fdb1275c771f
    cause-digest: sha256:a27c89d38a0bcdf511c4c7148eb56a4d9bbbc71b4798caa29748cf8a5e49ea66
    reason: "The boundary of the context does not change."
  - id: BC-LISTS
    cause: BR-AREAS-ARCHIVED-LEAVES-WORK
    relationship: applies-to
    digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    cause-digest: sha256:a27c89d38a0bcdf511c4c7148eb56a4d9bbbc71b4798caa29748cf8a5e49ea66
    reason: "The boundary of the context does not change."
  - id: UC-AREAS-ADD-SUPPORT
    cause: BC-RESPONSIBILITIES
    relationship: bounded-context
    digest: sha256:33c7ceb949c5fb0ec239143d3f78f406245045e32953d10100025279c23f6d8a
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: UC-AREAS-ASSIGN-OWNER
    cause: BC-RESPONSIBILITIES
    relationship: bounded-context
    digest: sha256:bcf0319631469de361b3c6f5092def082b6325947f0699a52b49d47460e0c529
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: UC-AREAS-CHANGE-AREA-COLOR
    cause: BC-RESPONSIBILITIES
    relationship: bounded-context
    digest: sha256:b95fbe07a9dbe2fcf679b7e01dd0c2465f8ef9e5dd1868c3a65983930ab8f613
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: UC-AREAS-CREATE-AREA
    cause: BC-RESPONSIBILITIES
    relationship: bounded-context
    digest: sha256:fb92ab357fb4b145cdc7655ac757f8100e1490424d08d1b77710c10f7815a3c6
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: UC-AREAS-CREATE-WORK-FROM-AREA
    cause: BC-RESPONSIBILITIES
    relationship: bounded-context
    digest: sha256:93188716d7c460d79f684d3840b0b65e64602afc0838f7979171f351da423fc2
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: UC-AREAS-REMOVE-SUPPORT
    cause: BC-RESPONSIBILITIES
    relationship: bounded-context
    digest: sha256:72739ad9f6fa2c61e4781da30ce179fec4aaad77ca67d2c0b91c1cf2d96f96d4
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: UC-AREAS-RENAME-AREA
    cause: BC-RESPONSIBILITIES
    relationship: bounded-context
    digest: sha256:1df8637116f2bd1b1e931bd3522e67be9daf866d0878b55bde7c695bc401b8a5
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: UC-AREAS-REVIEW-OWNERSHIP
    cause: BC-RESPONSIBILITIES
    relationship: bounded-context
    digest: sha256:bf641773cb1723b92c2eb3e20bfebb013ee1be7d3722c06df94cc97e56cc69a0
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: TERM-AREA
    cause: BC-RESPONSIBILITIES
    relationship: defined-in
    digest: sha256:976ac0460848d3395277a844f2beb4d62e6a06214d77e3f34d399b9a3feaf74b
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: TERM-AREA-OWNER
    cause: BC-RESPONSIBILITIES
    relationship: defined-in
    digest: sha256:a99a47f784d89b722cff7d894eb729fec19510330334e760805365920d8eff3a
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: TERM-AREA-SUPPORT
    cause: BC-RESPONSIBILITIES
    relationship: defined-in
    digest: sha256:dc9c68154fabba1f6b47fef6524b68377e39dadb93316f7dbe46d8bb281a6983
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: TERM-OWNERSHIP-GAP
    cause: BC-RESPONSIBILITIES
    relationship: defined-in
    digest: sha256:6315a8195c46d7e4cae41ff65fcaf5a4a777c8d964661988b850cdc6102c4434
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: TERM-RESPONSIBILITY-TRANSFER
    cause: BC-RESPONSIBILITIES
    relationship: defined-in
    digest: sha256:a467abc3510f94575ce11c84aa964e4e9d2ffdae453c3d4f27562e9fbcbdaced
    cause-digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: FR-LISTS-ARCHIVE-LIST
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: derived-from
    digest: sha256:3d7f7ca8f37a8ec045f8bc057ec2f45b6dd252b922bffadad7ee09d70612f2c6
    cause-digest: sha256:3970062a976f720d47bfc0ec7eaad80272cec3e24f00255806cb4c81dce5ae3e
    reason: "It does not depend on the Area of the list."
  - id: UC-AREAS-ADD-SUPPORT
    cause: BR-AREAS-ANY-MEMBER-MANAGES
    relationship: governed-by
    digest: sha256:33c7ceb949c5fb0ec239143d3f78f406245045e32953d10100025279c23f6d8a
    cause-digest: sha256:7e870cc6a5e1790125c236463a6f2178adc0b4a1b6a729a883261f3780a7043d
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: UC-AREAS-ASSIGN-OWNER
    cause: BR-AREAS-ANY-MEMBER-MANAGES
    relationship: governed-by
    digest: sha256:bcf0319631469de361b3c6f5092def082b6325947f0699a52b49d47460e0c529
    cause-digest: sha256:7e870cc6a5e1790125c236463a6f2178adc0b4a1b6a729a883261f3780a7043d
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: UC-AREAS-CREATE-AREA
    cause: BR-AREAS-ANY-MEMBER-MANAGES
    relationship: governed-by
    digest: sha256:fb92ab357fb4b145cdc7655ac757f8100e1490424d08d1b77710c10f7815a3c6
    cause-digest: sha256:7e870cc6a5e1790125c236463a6f2178adc0b4a1b6a729a883261f3780a7043d
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: UC-AREAS-REMOVE-SUPPORT
    cause: BR-AREAS-ANY-MEMBER-MANAGES
    relationship: governed-by
    digest: sha256:72739ad9f6fa2c61e4781da30ce179fec4aaad77ca67d2c0b91c1cf2d96f96d4
    cause-digest: sha256:7e870cc6a5e1790125c236463a6f2178adc0b4a1b6a729a883261f3780a7043d
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: UC-AREAS-RENAME-AREA
    cause: BR-AREAS-ANY-MEMBER-MANAGES
    relationship: governed-by
    digest: sha256:1df8637116f2bd1b1e931bd3522e67be9daf866d0878b55bde7c695bc401b8a5
    cause-digest: sha256:7e870cc6a5e1790125c236463a6f2178adc0b4a1b6a729a883261f3780a7043d
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: UC-LISTS-ADD-ITEM
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:f165e711919566ba03f2a4ad0ea63dc16beffd9e2b93e2db5351d3caf5148768
    cause-digest: sha256:3970062a976f720d47bfc0ec7eaad80272cec3e24f00255806cb4c81dce5ae3e
    reason: "It does not depend on the Area of the list."
  - id: UC-LISTS-CLEAR-ITEM-SCHEDULE
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:05f0d58c57bd00c204408ac467a377cf46cb4cd0c45a8ac8c55b715000691046
    cause-digest: sha256:3970062a976f720d47bfc0ec7eaad80272cec3e24f00255806cb4c81dce5ae3e
    reason: "It does not depend on the Area of the list."
  - id: UC-LISTS-REMOVE-ITEM
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:2a51e7adc13cc1faedcd697f14bad87a91fbc9b9ec7eaf3056c0b7d3769c8a33
    cause-digest: sha256:3970062a976f720d47bfc0ec7eaad80272cec3e24f00255806cb4c81dce5ae3e
    reason: "It does not depend on the Area of the list."
  - id: UC-LISTS-REORDER-ITEMS
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:c2f711de4be452a677c289178af777c6ef0ad86bcf2470b02f6302c3beede29b
    cause-digest: sha256:3970062a976f720d47bfc0ec7eaad80272cec3e24f00255806cb4c81dce5ae3e
    reason: "It does not depend on the Area of the list."
  - id: UC-LISTS-RESTORE-LIST
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:8d6749745dfdea956d173ff87481388095f41038b3308451ff609703da340667
    cause-digest: sha256:3970062a976f720d47bfc0ec7eaad80272cec3e24f00255806cb4c81dce5ae3e
    reason: "It does not depend on the Area of the list."
  - id: UC-LISTS-SCHEDULE-ITEM
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:5b2e3601d86578a482750ded8406f3b40f0df108251b785d75972f89a27028a9
    cause-digest: sha256:3970062a976f720d47bfc0ec7eaad80272cec3e24f00255806cb4c81dce5ae3e
    reason: "It does not depend on the Area of the list."
  - id: UC-LISTS-SET-ITEM-IMPORTANCE
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:e9ee3917dd20c6c3b2489bb69338cd8b42597b8011f48d62341f7cd4afd1c8e7
    cause-digest: sha256:3970062a976f720d47bfc0ec7eaad80272cec3e24f00255806cb4c81dce5ae3e
    reason: "It does not depend on the Area of the list."
  - id: UC-LISTS-TOGGLE-ITEM
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:591b03f8b2639723dea6a3788c966a07d62a753f8b135195463a686386cb656b
    cause-digest: sha256:3970062a976f720d47bfc0ec7eaad80272cec3e24f00255806cb4c81dce5ae3e
    reason: "It does not depend on the Area of the list."
  - id: UC-LISTS-UPDATE-ITEM
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: governed-by
    digest: sha256:da03e156bcb1280aeb5b60d118c85ad437d579fb7b4e5d14331e229d7b51cdc9
    cause-digest: sha256:3970062a976f720d47bfc0ec7eaad80272cec3e24f00255806cb4c81dce5ae3e
    reason: "It does not depend on the Area of the list."
  - id: SB-LISTS-ARCHIVED-CHANGE-REFUSED
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: illustrates
    digest: sha256:35b0bf77229442eed8df0d15775ff4024dac9ff2ef7c5cf81acab4fc5e766536
    cause-digest: sha256:3970062a976f720d47bfc0ec7eaad80272cec3e24f00255806cb4c81dce5ae3e
    reason: "It does not depend on the Area of the list."
  - id: SB-LISTS-ARCHIVED-ITEM-ADD-REFUSED
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: illustrates
    digest: sha256:0038ac947b189a1160a6491f28e76f78013e76dc502002920186e20607e7f5ee
    cause-digest: sha256:3970062a976f720d47bfc0ec7eaad80272cec3e24f00255806cb4c81dce5ae3e
    reason: "It does not depend on the Area of the list."
  - id: SB-LISTS-ARCHIVED-ITEM-CHECK-REFUSED
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: illustrates
    digest: sha256:8834a3ca3b477b1f900624b572904757d29a12b19f8f307e3b2d773a045875f8
    cause-digest: sha256:3970062a976f720d47bfc0ec7eaad80272cec3e24f00255806cb4c81dce5ae3e
    reason: "It does not depend on the Area of the list."
  - id: SB-LISTS-ARCHIVED-OPEN
    cause: BR-LISTS-ARCHIVED-READ-ONLY
    relationship: illustrates
    digest: sha256:b90f5291b7307d4798b3c775db5042bd64776c89f591f9d30c120135ac1fd029
    cause-digest: sha256:3970062a976f720d47bfc0ec7eaad80272cec3e24f00255806cb4c81dce5ae3e
    reason: "It does not depend on the Area of the list."
  - id: SB-AREAS-ARCHIVE-AREA
    cause: UC-AREAS-ARCHIVE-AREA
    relationship: illustrates
    digest: sha256:b9239fe4023a7465e4f12bbdc71bc3a603959ad7827f9f305895bc25b0b485da
    cause-digest: sha256:681951f191cf1ac34c65623ea3f324259d724272f4706814c55e8b3e266b06d2
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
  - id: SB-TASKS-ARCHIVED-AREA-CLEARED
    cause: UC-AREAS-ARCHIVE-AREA
    relationship: illustrates
    digest: sha256:af69b30dcbb73d0b5d4b707bc775af1fa2c82df3cb8d1950dae6f499bde53b39
    cause-digest: sha256:681951f191cf1ac34c65623ea3f324259d724272f4706814c55e8b3e266b06d2
    reason: "It does not depend on what happens to an archived Area, or it already said the same."
---

## Problem

Nobody can use an archived Area again. The model does not say whether it can change, or what happens to its plans and lists: tasks and routines lose the Area, and plans and lists keep it. Four accepted requirements have only a plain scenario, which a test cannot cite.

## Intended Product Outcome

A person can restore an archived Area as it was. While it is archived it does not change, and no work belongs to it. Each accepted requirement of Areas has an example.

## Rationale

The owner approved the four points on 29 December 2026. Work does not come back to a restored Area, because in the meantime a person may have put it in another one.

That a plan or a list only takes an active Area of its household follows from the same decision, as for tasks (CHG-TASKS-CHANGE-DETAILS).

## Affected Product Areas

Areas, Calendar and Lists.

## Open Questions

None.

## Product Acceptance

- A test can cite an example for each rule on archived Areas.
- Each accepted requirement of Areas has at least one example.

## Out of Scope

- Deleting an Area.
- What a person sees of the history of transfers.
- Tests and code.
