---
id: CHG-CHILD-LIMITS
type: product-change
title: What children can add, finish, delete or cancel
status: approved
base-revision: '1fff156676706b00546346b32446ed6e48c9ca05'
operations:
  add:
    - BR-CHILD-LIMITS
  modify:
    - UC-LISTS-DELETE-LIST
    - UC-LISTS-REMOVE-ITEM
    - UC-TASKS-CANCEL-TASK
    - UC-TASKS-DELETE-ROUTINE
    - FR-TELEGRAM-HOUSEHOLD-ACTIONS
    - FR-LISTS-DELETE-LIST
    - FR-LISTS-REMOVE-ITEM
    - FR-TASKS-CANCEL-TASK
    - FR-TASKS-DELETE-ROUTINE
    - UC-AREAS-ARCHIVE-AREA
    - UC-LISTS-ARCHIVE-LIST
    - FR-AREAS-ARCHIVE-AREA
    - FR-LISTS-ARCHIVE-LIST
    - BR-AREAS-ANY-MEMBER-MANAGES
    - BC-RESPONSIBILITIES
  remove: []
unaffected:
  - id: BC-LISTS
    cause: BR-CHILD-LIMITS
    relationship: applies-to
    digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    cause-digest: sha256:47b377eb23252b07c451a4124350de96569bb7549c6fd90e60cc8c623e5fccf1
    reason: Lists already checks permissions for direct requests and conversational changes. The rule specifies who may remove an entry within that boundary.
  - id: BC-TASKS
    cause: BR-CHILD-LIMITS
    relationship: applies-to
    digest: sha256:30abcef1a1eaa3f38dfcb0ada4d54bb3a4f83b4b9c50f1ae3d68b0faa4f835d3
    cause-digest: sha256:47b377eb23252b07c451a4124350de96569bb7549c6fd90e60cc8c623e5fccf1
    reason: Tasks still owns cancellation and routine deletion. The distinction between an assignee and a creator leaves that responsibility intact.
  - id: SB-LISTS-DELETE
    cause: UC-LISTS-DELETE-LIST
    relationship: illustrates
    digest: sha256:15324945d2c611f22a2e399e76175a9cb63f89315d8e3e54eb5b680cee358e2b
    cause-digest: sha256:79be9bf853f3226f59512e4c8296af3fd9608c747feef1a0dcf7263d0f5734c6
    reason: The example covers a permitted deletion. The list and all its items disappear together.
  - id: SB-LISTS-REMOVE-DATED-ITEM
    cause: UC-LISTS-REMOVE-ITEM
    relationship: illustrates
    digest: sha256:4442edd8e796c9f1856ce5e901174968915b83c88ff80249c50fdcb1b2126c3e
    cause-digest: sha256:0828ea61786cbe0c196c34263d3b5961cdcd35653dde5dd6aa9f4cfcc634a0ae
    reason: Once a member removes an item they may remove, it still disappears from the Agenda.
  - id: SB-LISTS-REMOVE-ITEM
    cause: UC-LISTS-REMOVE-ITEM
    relationship: illustrates
    digest: sha256:c3f9ff2377c28efb75b99aca195cc104e1df62f2e6c8d8c8a18a158023bb7ba0
    cause-digest: sha256:0828ea61786cbe0c196c34263d3b5961cdcd35653dde5dd6aa9f4cfcc634a0ae
    reason: A permitted removal still leaves the other items intact.
  - id: SB-TASKS-CANCEL-COMPLETED-REJECTED
    cause: UC-TASKS-CANCEL-TASK
    relationship: illustrates
    digest: sha256:39a82947223d2619dfe0843efad64280ebd9f24a6b60b6d9a30b54a7faca3111
    cause-digest: sha256:799f02c7f1b9e606b30b69f296e8f6fae81d9e9e9a8c8903ba60fa4ab4bc142d
    reason: A completed task stays closed even for its creator.
  - id: SB-TASKS-CANCEL-TASK
    cause: UC-TASKS-CANCEL-TASK
    relationship: illustrates
    digest: sha256:b303095cc87548586f3adf3ecf9a84d66899780ecd2a219b639e7ad65ad02a38
    cause-digest: sha256:799f02c7f1b9e606b30b69f296e8f6fae81d9e9e9a8c8903ba60fa4ab4bc142d
    reason: A permitted cancellation still takes a pending task out of active work.
  - id: SB-TASKS-CANCEL-TWICE-REJECTED
    cause: UC-TASKS-CANCEL-TASK
    relationship: illustrates
    digest: sha256:c57195479865c3c8011e543afed3ff920397c99af7a2092a9d31baf134d27fa0
    cause-digest: sha256:799f02c7f1b9e606b30b69f296e8f6fae81d9e9e9a8c8903ba60fa4ab4bc142d
    reason: Nobody can cancel the same task twice, including its creator.
  - id: SB-TASKS-DELETE-ROUTINE
    cause: UC-TASKS-DELETE-ROUTINE
    relationship: illustrates
    digest: sha256:0da657cb75e794044cc649ad44c6e664ec1a5469f4308afc6057d3e579db8126
    cause-digest: sha256:2ae68d4122eabf9e386faa944135542b0f4fb8fb83b3b5c875dea502b1a0864e
    reason: Deleting an active routine with permission still removes it from the Agenda.
  - id: LC-LIST
    cause: UC-LISTS-DELETE-LIST
    relationship: transitions[].realized-by
    digest: sha256:9bdff3763e9281f8aabe169bd3b49334d73def754f2a19677409ac7144513a8d
    cause-digest: sha256:79be9bf853f3226f59512e4c8296af3fd9608c747feef1a0dcf7263d0f5734c6
    reason: An authorized deletion still takes an active or archived list to Deleted. A refusal makes no transition.
  - id: LC-TASK
    cause: UC-TASKS-CANCEL-TASK
    relationship: transitions[].realized-by
    digest: sha256:06808e1becbd5246d9fb4c42fcdc4c2e837f292c73834d05b883a9b270ee0de7
    cause-digest: sha256:799f02c7f1b9e606b30b69f296e8f6fae81d9e9e9a8c8903ba60fa4ab4bc142d
    reason: Only a pending task can move to Cancelled. The use case checks permission before that transition.
  - id: LC-ROUTINE
    cause: UC-TASKS-DELETE-ROUTINE
    relationship: transitions[].realized-by
    digest: sha256:541ee42267ff58eb2c4a27d0189c4108c12607c65eb5e8fce4ddd0fba0efc9ac
    cause-digest: sha256:2ae68d4122eabf9e386faa944135542b0f4fb8fb83b3b5c875dea502b1a0864e
    reason: A permitted deletion still takes an active or paused routine to Removed. A refusal leaves the routine in its current state.
  - id: BR-AREAS-ARCHIVED-LEAVES-WORK
    cause: BC-RESPONSIBILITIES
    relationship: applies-to
    digest: sha256:a27c89d38a0bcdf511c4c7148eb56a4d9bbbc71b4798caa29748cf8a5e49ea66
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The context now points to the rule for archiving permission. This artifact continues to govern its existing household boundary, language or state effects.
  - id: BR-AREAS-ARCHIVED-READ-ONLY
    cause: BC-RESPONSIBILITIES
    relationship: applies-to
    digest: sha256:e84e7c7a885f19e76f68af09b67bd4e08a660b33c5578281d2f57c8fe9233fca
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The context now points to the rule for archiving permission. This artifact continues to govern its existing household boundary, language or state effects.
  - id: BR-AREAS-ONE-HOUSEHOLD
    cause: BC-RESPONSIBILITIES
    relationship: applies-to
    digest: sha256:91515f7d6b7fd63353017cdcb60be50936b5a7ab7ca31ad50a12ebfac3259808
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The context now points to the rule for archiving permission. This artifact continues to govern its existing household boundary, language or state effects.
  - id: BR-AREAS-OWNERSHIP-EXCLUSIVE
    cause: BC-RESPONSIBILITIES
    relationship: applies-to
    digest: sha256:0139a48e2daf32671e19923ef4917d8ab38585d4a224bfdafed1735dcb5c7eb0
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The context now points to the rule for archiving permission. This artifact continues to govern its existing household boundary, language or state effects.
  - id: BR-PRODUCT-HOUSEHOLD-LANGUAGE
    cause: BC-RESPONSIBILITIES
    relationship: applies-to
    digest: sha256:4cd49287d1f3497a9d6c1d3bbeed577f7bc501645133e490326fe48cacf6f7ef
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The context now points to the rule for archiving permission. This artifact continues to govern its existing household boundary, language or state effects.
  - id: CON-PRODUCT-HOUSEHOLD-ASSETS-BOUNDARIES
    cause: BC-RESPONSIBILITIES
    relationship: applies-to
    digest: sha256:cdc3766e60717f042d2a1c5b99f93b4e62ec710bfaa9fa7c4b7fe798d661a659
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The context now points to the rule for archiving permission. This artifact continues to govern its existing household boundary, language or state effects.
  - id: CON-PRODUCT-HOUSEHOLD-FIRST
    cause: BC-RESPONSIBILITIES
    relationship: applies-to
    digest: sha256:40c8628e2f44fba175c52ed382f24022d58756b9784aeb6d53fc21b0348a2792
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The context now points to the rule for archiving permission. This artifact continues to govern its existing household boundary, language or state effects.
  - id: CON-PRODUCT-NO-MAGIC-AUTOMATION
    cause: BC-RESPONSIBILITIES
    relationship: applies-to
    digest: sha256:b2f70ae133049977a0b4fbca579a482a53648c8733522c106f17b031fd7d9471
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The context now points to the rule for archiving permission. This artifact continues to govern its existing household boundary, language or state effects.
  - id: CON-PRODUCT-SEPARATE-AXES
    cause: BC-RESPONSIBILITIES
    relationship: applies-to
    digest: sha256:52907608cc98a5b9cdc0a9ecbf43c840741d24e8661c610c28bc77560295741f
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The context now points to the rule for archiving permission. This artifact continues to govern its existing household boundary, language or state effects.
  - id: UC-AREAS-ADD-SUPPORT
    cause: BC-RESPONSIBILITIES
    relationship: bounded-context
    digest: sha256:33c7ceb949c5fb0ec239143d3f78f406245045e32953d10100025279c23f6d8a
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The context delegates archiving permission to the rules. This use case describes a different action within Areas.
  - id: UC-AREAS-ASSIGN-OWNER
    cause: BC-RESPONSIBILITIES
    relationship: bounded-context
    digest: sha256:bcf0319631469de361b3c6f5092def082b6325947f0699a52b49d47460e0c529
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The context delegates archiving permission to the rules. This use case describes a different action within Areas.
  - id: UC-AREAS-CHANGE-AREA-COLOR
    cause: BC-RESPONSIBILITIES
    relationship: bounded-context
    digest: sha256:b95fbe07a9dbe2fcf679b7e01dd0c2465f8ef9e5dd1868c3a65983930ab8f613
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The context delegates archiving permission to the rules. This use case describes a different action within Areas.
  - id: UC-AREAS-CREATE-AREA
    cause: BC-RESPONSIBILITIES
    relationship: bounded-context
    digest: sha256:fb92ab357fb4b145cdc7655ac757f8100e1490424d08d1b77710c10f7815a3c6
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The context delegates archiving permission to the rules. This use case describes a different action within Areas.
  - id: UC-AREAS-CREATE-WORK-FROM-AREA
    cause: BC-RESPONSIBILITIES
    relationship: bounded-context
    digest: sha256:93188716d7c460d79f684d3840b0b65e64602afc0838f7979171f351da423fc2
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The context delegates archiving permission to the rules. This use case describes a different action within Areas.
  - id: UC-AREAS-REMOVE-SUPPORT
    cause: BC-RESPONSIBILITIES
    relationship: bounded-context
    digest: sha256:72739ad9f6fa2c61e4781da30ce179fec4aaad77ca67d2c0b91c1cf2d96f96d4
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The context delegates archiving permission to the rules. This use case describes a different action within Areas.
  - id: UC-AREAS-RENAME-AREA
    cause: BC-RESPONSIBILITIES
    relationship: bounded-context
    digest: sha256:1df8637116f2bd1b1e931bd3522e67be9daf866d0878b55bde7c695bc401b8a5
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The context delegates archiving permission to the rules. This use case describes a different action within Areas.
  - id: UC-AREAS-RESTORE-AREA
    cause: BC-RESPONSIBILITIES
    relationship: bounded-context
    digest: sha256:fa30eeb098c125ff48141e95d99a736c33d792569c2f062eb4768491f9bf619e
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The context delegates archiving permission to the rules. This use case describes a different action within Areas.
  - id: UC-AREAS-REVIEW-OWNERSHIP
    cause: BC-RESPONSIBILITIES
    relationship: bounded-context
    digest: sha256:bf641773cb1723b92c2eb3e20bfebb013ee1be7d3722c06df94cc97e56cc69a0
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The context delegates archiving permission to the rules. This use case describes a different action within Areas.
  - id: TERM-AREA
    cause: BC-RESPONSIBILITIES
    relationship: defined-in
    digest: sha256:976ac0460848d3395277a844f2beb4d62e6a06214d77e3f34d399b9a3feaf74b
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The term still describes the same Area responsibility or person. The creator check for archiving does not redefine it.
  - id: TERM-AREA-OWNER
    cause: BC-RESPONSIBILITIES
    relationship: defined-in
    digest: sha256:a99a47f784d89b722cff7d894eb729fec19510330334e760805365920d8eff3a
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The term still describes the same Area responsibility or person. The creator check for archiving does not redefine it.
  - id: TERM-AREA-SUPPORT
    cause: BC-RESPONSIBILITIES
    relationship: defined-in
    digest: sha256:dc9c68154fabba1f6b47fef6524b68377e39dadb93316f7dbe46d8bb281a6983
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The term still describes the same Area responsibility or person. The creator check for archiving does not redefine it.
  - id: TERM-OWNERSHIP-GAP
    cause: BC-RESPONSIBILITIES
    relationship: defined-in
    digest: sha256:6315a8195c46d7e4cae41ff65fcaf5a4a777c8d964661988b850cdc6102c4434
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The term still describes the same Area responsibility or person. The creator check for archiving does not redefine it.
  - id: TERM-RESPONSIBILITY-TRANSFER
    cause: BC-RESPONSIBILITIES
    relationship: defined-in
    digest: sha256:a467abc3510f94575ce11c84aa964e4e9d2ffdae453c3d4f27562e9fbcbdaced
    cause-digest: sha256:6c777c1b1d1f0df08125957b0cda77f896c0b201814afc2ce49dfc51df6bb3bc
    reason: The term still describes the same Area responsibility or person. The creator check for archiving does not redefine it.
  - id: UC-AREAS-ADD-SUPPORT
    cause: BR-AREAS-ANY-MEMBER-MANAGES
    relationship: governed-by
    digest: sha256:33c7ceb949c5fb0ec239143d3f78f406245045e32953d10100025279c23f6d8a
    cause-digest: sha256:12f71797a59c778cb39b10314e4a703f7a7b01487551e47a714edca9033e66c0
    reason: The rule retains permission for this action. Its added reference governs archiving only.
  - id: UC-AREAS-ASSIGN-OWNER
    cause: BR-AREAS-ANY-MEMBER-MANAGES
    relationship: governed-by
    digest: sha256:bcf0319631469de361b3c6f5092def082b6325947f0699a52b49d47460e0c529
    cause-digest: sha256:12f71797a59c778cb39b10314e4a703f7a7b01487551e47a714edca9033e66c0
    reason: The rule retains permission for this action. Its added reference governs archiving only.
  - id: UC-AREAS-CREATE-AREA
    cause: BR-AREAS-ANY-MEMBER-MANAGES
    relationship: governed-by
    digest: sha256:fb92ab357fb4b145cdc7655ac757f8100e1490424d08d1b77710c10f7815a3c6
    cause-digest: sha256:12f71797a59c778cb39b10314e4a703f7a7b01487551e47a714edca9033e66c0
    reason: The rule retains permission for this action. Its added reference governs archiving only.
  - id: UC-AREAS-REMOVE-SUPPORT
    cause: BR-AREAS-ANY-MEMBER-MANAGES
    relationship: governed-by
    digest: sha256:72739ad9f6fa2c61e4781da30ce179fec4aaad77ca67d2c0b91c1cf2d96f96d4
    cause-digest: sha256:12f71797a59c778cb39b10314e4a703f7a7b01487551e47a714edca9033e66c0
    reason: The rule retains permission for this action. Its added reference governs archiving only.
  - id: UC-AREAS-RENAME-AREA
    cause: BR-AREAS-ANY-MEMBER-MANAGES
    relationship: governed-by
    digest: sha256:1df8637116f2bd1b1e931bd3522e67be9daf866d0878b55bde7c695bc401b8a5
    cause-digest: sha256:12f71797a59c778cb39b10314e4a703f7a7b01487551e47a714edca9033e66c0
    reason: The rule retains permission for this action. Its added reference governs archiving only.
  - id: UC-AREAS-RESTORE-AREA
    cause: BR-AREAS-ANY-MEMBER-MANAGES
    relationship: governed-by
    digest: sha256:fa30eeb098c125ff48141e95d99a736c33d792569c2f062eb4768491f9bf619e
    cause-digest: sha256:12f71797a59c778cb39b10314e4a703f7a7b01487551e47a714edca9033e66c0
    reason: The rule retains permission for this action. Its added reference governs archiving only.
  - id: SB-AREAS-ARCHIVE-AREA
    cause: UC-AREAS-ARCHIVE-AREA
    relationship: illustrates
    digest: sha256:b9239fe4023a7465e4f12bbdc71bc3a603959ad7827f9f305895bc25b0b485da
    cause-digest: sha256:6f0ba9b5aba53fecec69a57c474fdff167631a447012e9b8280ad4ecdb92e886
    reason: The example still describes the outcome of an authorized action or the refusal of an invalid state. The creator check precedes archiving.
  - id: SB-AREAS-ARCHIVED-CHANGE-REFUSED
    cause: UC-AREAS-ARCHIVE-AREA
    relationship: illustrates
    digest: sha256:61533340696b18f4163aa09e4f9731bbf77646e38c831d3f15a4a0231be9a04e
    cause-digest: sha256:6f0ba9b5aba53fecec69a57c474fdff167631a447012e9b8280ad4ecdb92e886
    reason: The example still describes the outcome of an authorized action or the refusal of an invalid state. The creator check precedes archiving.
  - id: SB-AREAS-ARCHIVED-LEAVES-WORK
    cause: UC-AREAS-ARCHIVE-AREA
    relationship: illustrates
    digest: sha256:a9ef3e3bf9b83ad64a03e2978cb622fd3b270b66e3b642dab1735effe4392fa9
    cause-digest: sha256:6f0ba9b5aba53fecec69a57c474fdff167631a447012e9b8280ad4ecdb92e886
    reason: The example still describes the outcome of an authorized action or the refusal of an invalid state. The creator check precedes archiving.
  - id: SB-AREAS-FOREIGN-AREA-REJECTED
    cause: UC-AREAS-ARCHIVE-AREA
    relationship: illustrates
    digest: sha256:a5f7b8fe2aaab127e1ecccf6dd48055d259b3b763cea3f96d8f6a6ebb5813dc3
    cause-digest: sha256:6f0ba9b5aba53fecec69a57c474fdff167631a447012e9b8280ad4ecdb92e886
    reason: The example still describes the outcome of an authorized action or the refusal of an invalid state. The creator check precedes archiving.
  - id: SB-TASKS-ARCHIVED-AREA-CLEARED
    cause: UC-AREAS-ARCHIVE-AREA
    relationship: illustrates
    digest: sha256:af69b30dcbb73d0b5d4b707bc775af1fa2c82df3cb8d1950dae6f499bde53b39
    cause-digest: sha256:6f0ba9b5aba53fecec69a57c474fdff167631a447012e9b8280ad4ecdb92e886
    reason: The example still describes the outcome of an authorized action or the refusal of an invalid state. The creator check precedes archiving.
  - id: SB-LISTS-ARCHIVE
    cause: UC-LISTS-ARCHIVE-LIST
    relationship: illustrates
    digest: sha256:6c0a6878c819ada87235cd49ddfa67d8490441f05dc2a563a3f484f02bc04bf0
    cause-digest: sha256:f634f28c366dcd7ab1e46a202f00f3c4ff34e4e471e3a9376d0428000abd8e03
    reason: The example still describes the outcome of an authorized action or the refusal of an invalid state. The creator check precedes archiving.
  - id: SB-LISTS-ARCHIVE-TWICE-REJECTED
    cause: UC-LISTS-ARCHIVE-LIST
    relationship: illustrates
    digest: sha256:a968324eb8311ee8ac685c0f8514ea6d8e1337253f27ca8c3fb3180d453f9364
    cause-digest: sha256:f634f28c366dcd7ab1e46a202f00f3c4ff34e4e471e3a9376d0428000abd8e03
    reason: The example still describes the outcome of an authorized action or the refusal of an invalid state. The creator check precedes archiving.
  - id: SB-LISTS-ARCHIVED-CHANGE-REFUSED
    cause: UC-LISTS-ARCHIVE-LIST
    relationship: illustrates
    digest: sha256:35b0bf77229442eed8df0d15775ff4024dac9ff2ef7c5cf81acab4fc5e766536
    cause-digest: sha256:f634f28c366dcd7ab1e46a202f00f3c4ff34e4e471e3a9376d0428000abd8e03
    reason: The example still describes the outcome of an authorized action or the refusal of an invalid state. The creator check precedes archiving.
  - id: SB-LISTS-ARCHIVED-LEAVES-AGENDA
    cause: UC-LISTS-ARCHIVE-LIST
    relationship: illustrates
    digest: sha256:ac4c5d2ca0ad3d643f8333743e6db4ef68d314183167527bb1de9c22ec9f4d2f
    cause-digest: sha256:f634f28c366dcd7ab1e46a202f00f3c4ff34e4e471e3a9376d0428000abd8e03
    reason: The example still describes the outcome of an authorized action or the refusal of an invalid state. The creator check precedes archiving.
  - id: SB-LISTS-ARCHIVED-PLAN-CUE
    cause: UC-LISTS-ARCHIVE-LIST
    relationship: illustrates
    digest: sha256:203338dd0a69880065d39f552d91f8371008d57f01e490974e6c62c86eb409a9
    cause-digest: sha256:f634f28c366dcd7ab1e46a202f00f3c4ff34e4e471e3a9376d0428000abd8e03
    reason: The example still describes the outcome of an authorized action or the refusal of an invalid state. The creator check precedes archiving.
  - id: JRN-LISTS-REUSE-A-LIST
    cause: UC-LISTS-ARCHIVE-LIST
    relationship: steps[].use-case
    digest: sha256:b6207a0738ce655272ca0575c950bc6a5b5fc830ca0e9dc116365b2e9eff73dc
    cause-digest: sha256:f634f28c366dcd7ab1e46a202f00f3c4ff34e4e471e3a9376d0428000abd8e03
    reason: The journey starts with the person creating the list and still ends by archiving it. That creator can archive it under the new rule.
  - id: LC-LIST
    cause: UC-LISTS-ARCHIVE-LIST
    relationship: transitions[].realized-by
    digest: sha256:9bdff3763e9281f8aabe169bd3b49334d73def754f2a19677409ac7144513a8d
    cause-digest: sha256:f634f28c366dcd7ab1e46a202f00f3c4ff34e4e471e3a9376d0428000abd8e03
    reason: An authorized archive still takes the active list to Archived and preserves its data. A refusal makes no transition.
---

## Problem

The list and task rules let a household member remove work without distinguishing who started it. The Telegram requirement also speaks of acting only for oneself, which makes it unclear whether children can help with shared shopping.

The current records lack a creator field. A list (SharedList) has a creation time. A list item (ListItem) can record who last updated it. A task (HouseholdTask) can name an assignee, a routine (Routine) can name the people it is for and an Area (ResponsibilityDomain) can name an Owner and Support. None of those facts tells the family who made the entry.

## Intended Product Outcome

Decision D4 of 1 January 2027 ([#739](https://github.com/juangcarmona/domusmind/issues/739)) gives children a way to help with shared work. BR-CHILD-LIMITS sets the same limit on removal in the app and in conversations. The owner resolved the remaining questions on 1 January 2027.

## Rationale

Response 10 narrows BR-AREAS-ANY-MEMBER-MANAGES, which currently allows every member to archive Areas. Its proposed wording delegates the limit to BR-CHILD-LIMITS.

A child who buys the bread can tick it off even if a parent put it on the list. The parent can still see what was bought.

## Affected Product Areas

Lists and their items, tasks, routines, Areas and work started from an Area. Shopping requests in Telegram and Chats follow the same permissions. Areas support archiving and restoring, with no permanent deletion. A routine projects dates onto the Agenda without a completion action.

## Open Questions

None.

## Product Acceptance

- A child starts a list, adds an item to a sibling's active list and checks and unchecks an item a parent added. The child can remove their own item, but the parent's item stays when the child tries to remove it, including by asking in Telegram or Chats.
- A child can delete a list they created, including every item that other members added, even after archiving it. A sibling cannot delete it. Neither can add items to it while archived.
- A child creates an Area and starts a task and routine there. The Area's Owner is preselected for the task. Reassigning it leaves the child's right to cancel it while pending intact. On a separate task, the child can mark a parent's work done but cannot cancel it. A finished task stays finished.
- A child can delete their own active or paused routine. A routine created by another member stays even when the child is the only person it is for.
- The server refuses a forbidden request even when sent directly. A request to remove two products together leaves both in place if the child may remove only one.

- A child can archive their own active list or Area. The server refuses archiving one created by someone else, even when the child is its Owner.
- An entry with an unknown creator can only be deleted or cancelled by an adult. Children can still check its items and complete its pending tasks. A child cannot archive a list or Area with an unknown creator.

## Out of Scope

Plan permissions, list privacy, new routine actions, implementation and rollout.
