---
id: CHG-TASKS-CHANGE-DETAILS
type: product-change
title: Let people change the details of a task, and complete the dated pause
status: applied
base-revision: '0cfeed5a'
operations:
  add:
    - UC-TASKS-CHANGE-DETAILS
    - SB-TASKS-CHANGE-DETAILS
    - SB-TASKS-FOREIGN-AREA-REJECTED
  modify:
    - BR-TASKS-AREA-CATEGORISES-ONLY
    - FR-TASKS-TASK-DETAILS
    - BR-TASKS-PAUSE-UNTIL-RESUMES
    - FR-TASKS-PAUSE-ROUTINE-UNTIL
    - UC-TASKS-PAUSE-ROUTINE
    - LC-ROUTINE
  remove: []
unaffected:
  - id: BC-TASKS
    cause: BR-TASKS-AREA-CATEGORISES-ONLY
    relationship: applies-to
    digest: sha256:30abcef1a1eaa3f38dfcb0ada4d54bb3a4f83b4b9c50f1ae3d68b0faa4f835d3
    cause-digest: sha256:ce8e5cddc66ea41f7f9dbfa41834a89820ad284041b1e206fea01069c26ae8e1
    reason: "It already refers to an Area of the household. The change only says that it is active."
  - id: SB-TASKS-DELETE-ROUTINE
    cause: LC-ROUTINE
    relationship: covers-transition.lifecycle
    digest: sha256:0da657cb75e794044cc649ad44c6e664ec1a5469f4308afc6057d3e579db8126
    cause-digest: sha256:541ee42267ff58eb2c4a27d0189c4108c12607c65eb5e8fce4ddd0fba0efc9ac
    reason: "Only a note on the state of the code is removed."
  - id: SB-TASKS-PAUSE-ROUTINE
    cause: LC-ROUTINE
    relationship: covers-transition.lifecycle
    digest: sha256:0f644c50dcaba4ad549c1d51fceaaf33c6dd9bc46e7077158f62630188838641
    cause-digest: sha256:541ee42267ff58eb2c4a27d0189c4108c12607c65eb5e8fce4ddd0fba0efc9ac
    reason: "Only a note on the state of the code is removed."
  - id: SB-TASKS-PAUSE-UNTIL-AUTO-RESUME
    cause: LC-ROUTINE
    relationship: covers-transition.lifecycle
    digest: sha256:57868fef1d22d7a2c8126356c88020882a9ba9e06d76bb9462045c2b82405d32
    cause-digest: sha256:541ee42267ff58eb2c4a27d0189c4108c12607c65eb5e8fce4ddd0fba0efc9ac
    reason: "Only a note on the state of the code is removed."
  - id: SB-TASKS-RESUME-ROUTINE
    cause: LC-ROUTINE
    relationship: covers-transition.lifecycle
    digest: sha256:d599e1ba868b9f3e6ff952ddfab86373427a3f256dfcf2f832a85de2d543903e
    cause-digest: sha256:541ee42267ff58eb2c4a27d0189c4108c12607c65eb5e8fce4ddd0fba0efc9ac
    reason: "Only a note on the state of the code is removed."
  - id: FR-TASKS-PAUSE-ROUTINE
    cause: UC-TASKS-PAUSE-ROUTINE
    relationship: derived-from
    digest: sha256:8059ca8e3c8a08d6d4627760012c7ee4083b609c6c45182d54c4ab5cb6fdef35
    cause-digest: sha256:e67ca425db05143665cd641e80d70c783a4df3bdfd4b90b056058f0a6c40af25
    reason: "The pause works as before. The change removes a note on the code and adds a refusal."
  - id: UC-TASKS-CREATE-ROUTINE
    cause: BR-TASKS-AREA-CATEGORISES-ONLY
    relationship: governed-by
    digest: sha256:bce1c21eeb9d127bc3eaf103c62553f15e7d61254c9c303cda4229fd82a89640
    cause-digest: sha256:ce8e5cddc66ea41f7f9dbfa41834a89820ad284041b1e206fea01069c26ae8e1
    reason: "It already refers to an Area of the household. The change only says that it is active."
  - id: UC-TASKS-CREATE-TASK
    cause: BR-TASKS-AREA-CATEGORISES-ONLY
    relationship: governed-by
    digest: sha256:9988aa6d3fb9f17028e43d7277f51e77665177800da5f88077591a3572817a28
    cause-digest: sha256:ce8e5cddc66ea41f7f9dbfa41834a89820ad284041b1e206fea01069c26ae8e1
    reason: "It already refers to an Area of the household. The change only says that it is active."
  - id: UC-TASKS-RESUME-ROUTINE
    cause: BR-TASKS-PAUSE-UNTIL-RESUMES
    relationship: governed-by
    digest: sha256:a1aa36e575fe8521b1c35ed525e537d2e9f34476dbffc6752270b4c442da0ea6
    cause-digest: sha256:f7e306965c8b2e727b4db954a76ad2b159daa19eb0f6b1d18df9143783a8e332
    reason: "The routine still resumes on its date. The change says which dates are valid."
  - id: SB-TASKS-PAUSE-UNTIL-AUTO-RESUME
    cause: BR-TASKS-PAUSE-UNTIL-RESUMES
    relationship: illustrates
    digest: sha256:57868fef1d22d7a2c8126356c88020882a9ba9e06d76bb9462045c2b82405d32
    cause-digest: sha256:f7e306965c8b2e727b4db954a76ad2b159daa19eb0f6b1d18df9143783a8e332
    reason: "The routine still resumes on its date. The change says which dates are valid."
  - id: SB-TASKS-PAUSE-PAUSED-REJECTED
    cause: UC-TASKS-PAUSE-ROUTINE
    relationship: illustrates
    digest: sha256:d8abc9a465e274ab1fe94ca193410bb5d5e5e4620b62689aa7206570388139d3
    cause-digest: sha256:e67ca425db05143665cd641e80d70c783a4df3bdfd4b90b056058f0a6c40af25
    reason: "The pause works as before. The change removes a note on the code and adds a refusal."
  - id: SB-TASKS-PAUSE-ROUTINE
    cause: UC-TASKS-PAUSE-ROUTINE
    relationship: illustrates
    digest: sha256:0f644c50dcaba4ad549c1d51fceaaf33c6dd9bc46e7077158f62630188838641
    cause-digest: sha256:e67ca425db05143665cd641e80d70c783a4df3bdfd4b90b056058f0a6c40af25
    reason: "The pause works as before. The change removes a note on the code and adds a refusal."
  - id: SB-TASKS-PAUSE-UNTIL-AUTO-RESUME
    cause: UC-TASKS-PAUSE-ROUTINE
    relationship: illustrates
    digest: sha256:57868fef1d22d7a2c8126356c88020882a9ba9e06d76bb9462045c2b82405d32
    cause-digest: sha256:e67ca425db05143665cd641e80d70c783a4df3bdfd4b90b056058f0a6c40af25
    reason: "The pause works as before. The change removes a note on the code and adds a refusal."
---

## Problem

A person can give a task a description and an Area when they create it. The model does not say whether they can change them later. The rule on Areas does not say that the Area must be an active one of the same household. The texts on a pause until a date say that it is not built.

## Intended Product Outcome

A person can change the description and the Area of a pending task. Work only takes an active Area of its household. A pause names a later day, and the product shows it.

## Rationale

The owner approved the change of description and Area on 29 December 2026. Q-0007 already decided the dated pause: this change only adds that the date is a later day, because a pause that ends today or before is not a pause.

## Affected Product Areas

Tasks and Agenda.

## Open Questions

None.

## Product Acceptance

- A test can cite an example for the change of a task and for an Area that is refused.
- A test can cite SB-TASKS-PAUSE-UNTIL-AUTO-RESUME.

## Out of Scope

- The details of a routine, which a person can already change.
- Tests and code.
