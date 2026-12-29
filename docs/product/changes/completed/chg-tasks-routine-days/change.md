---
id: CHG-TASKS-ROUTINE-DAYS
type: product-change
title: Say on which days a routine appears and complete the examples of Tasks
status: applied
base-revision: 'ddd5a556'
operations:
  add:
    - BR-TASKS-ROUTINE-HISTORY
    - SB-TASKS-ROUTINE-NOT-BEFORE-CREATION
    - SB-TASKS-ROUTINE-CHANGE-FROM-ITS-DAY
    - SB-TASKS-ROUTINE-SHORT-MONTH-SKIPPED
    - SB-TASKS-ROUTINE-LAST-DAY-OF-MONTH
    - SB-TASKS-ROUTINE-ASKS-ABOUT-SHORT-MONTHS
    - SB-TASKS-ROUTINE-TIME-SPAN-AND-AREA
    - SB-TASKS-ROUTINE-END-TIME-REJECTED
    - SB-TASKS-RENAME-TASK
    - SB-TASKS-RENAME-CLOSED-REJECTED
    - SB-TASKS-UNASSIGN-TASK
    - SB-TASKS-DESCRIPTION-AND-COLOUR
    - SB-TASKS-DUE-AT-A-TIME
    - SB-TASKS-AGENDA-KEEPS-COMPLETED-TASK
    - SB-TASKS-ARCHIVED-AREA-CLEARED
  modify:
    - BR-TASKS-ROUTINES-PROJECTED
    - BR-TASKS-VALID-ROUTINE-RECURRENCE
    - TERM-ROUTINE-RECURRENCE
    - TERM-ROUTINE-OCCURRENCE
    - FR-TASKS-CREATE-ROUTINE
    - FR-TASKS-UPDATE-ROUTINE
    - FR-TASKS-RENAME-TASK
    - FR-TASKS-UNASSIGN-TASK
    - FR-TASKS-TASK-DETAILS
    - FR-TASKS-ROUTINE-END-TIME-AREA
    - FR-TASKS-AGENDA-PROJECTION
    - FR-TASKS-CREATE-TASK
    - UC-TASKS-CREATE-TASK
    - BR-TASKS-TASKS-CREATED-EXPLICITLY
    - TERM-TASK-ASSIGNEE
    - TERM-TASK-STATUS
  remove:
    - FR-TASKS-WORK-OVERVIEWS
    - UC-TASKS-REVIEW-HOUSEHOLD-WORK
    - TERM-TASK-ORIGIN
unaffected:
  - id: BR-TASKS-ASSIGNEE-IN-HOUSEHOLD
    cause: TERM-TASK-ASSIGNEE
    relationship: uses-terms
    digest: sha256:a9a887ffc284e8db810cf2fd7eee1d859c35371ac3f8c21082cb0eb09b031b29
    cause-digest: sha256:328950839699916bd8bfdef05542dd8ee7176d0a432ae6bbb09c35a5c2929b36
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: BR-TASKS-EXPLICIT-ASSIGNMENT
    cause: TERM-TASK-ASSIGNEE
    relationship: uses-terms
    digest: sha256:2191205476c2b2c2c39cf5e35c3e16445da5612bf38f64a8fc5cbc92b74fa541
    cause-digest: sha256:328950839699916bd8bfdef05542dd8ee7176d0a432ae6bbb09c35a5c2929b36
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: FR-TASKS-ASSIGN-TASK
    cause: TERM-TASK-ASSIGNEE
    relationship: uses-terms
    digest: sha256:1e20add7481e8ce3665dd5c74325c52edfe44581db6131d4e3a2e18cbd1bbd3f
    cause-digest: sha256:328950839699916bd8bfdef05542dd8ee7176d0a432ae6bbb09c35a5c2929b36
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: SB-TASKS-ASSIGN-MEMBER
    cause: TERM-TASK-ASSIGNEE
    relationship: uses-terms
    digest: sha256:425ca4ed9a429b9a175bb91b68c0900c17268553a4f9b2de91b7b79a54e01f21
    cause-digest: sha256:328950839699916bd8bfdef05542dd8ee7176d0a432ae6bbb09c35a5c2929b36
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: SB-TASKS-ASSIGN-NON-MEMBER-REJECTED
    cause: TERM-TASK-ASSIGNEE
    relationship: uses-terms
    digest: sha256:a6613fa721464e1f6d5625403045ddb4c5ecd52eb51df19623bb0bb84eedb4f0
    cause-digest: sha256:328950839699916bd8bfdef05542dd8ee7176d0a432ae6bbb09c35a5c2929b36
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: SB-TASKS-CREATE-NON-MEMBER-REJECTED
    cause: TERM-TASK-ASSIGNEE
    relationship: uses-terms
    digest: sha256:d019f7ec0755b3ad54ce0daa687185573c376e5cee3972cdd880bda27790b635
    cause-digest: sha256:328950839699916bd8bfdef05542dd8ee7176d0a432ae6bbb09c35a5c2929b36
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: SB-TASKS-CREATE-WITH-ASSIGNEE-DUE
    cause: TERM-TASK-ASSIGNEE
    relationship: uses-terms
    digest: sha256:64d57651301e3967dc29a1dde6e10cdc0988ca5cd9432bf5dabbd096c9e8e386
    cause-digest: sha256:328950839699916bd8bfdef05542dd8ee7176d0a432ae6bbb09c35a5c2929b36
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: TERM-TASK
    cause: TERM-TASK-ASSIGNEE
    relationship: uses-terms
    digest: sha256:56e9e73c7427f627b729be313364b0e56d485c7be6eb95ece3f5fdf44a3de676
    cause-digest: sha256:328950839699916bd8bfdef05542dd8ee7176d0a432ae6bbb09c35a5c2929b36
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: UC-TASKS-ASSIGN-TASK
    cause: TERM-TASK-ASSIGNEE
    relationship: uses-terms
    digest: sha256:df5b78218f38095e36b6ce8f465db2f20b5f5564a8788a4dbbe59b4175dad514
    cause-digest: sha256:328950839699916bd8bfdef05542dd8ee7176d0a432ae6bbb09c35a5c2929b36
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: UC-TASKS-UNASSIGN-TASK
    cause: TERM-TASK-ASSIGNEE
    relationship: uses-terms
    digest: sha256:291de3c6da21db6a3b4c2dc07ce32764213a20fd5a8b14211dd61088e815c5ed
    cause-digest: sha256:328950839699916bd8bfdef05542dd8ee7176d0a432ae6bbb09c35a5c2929b36
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: BR-TASKS-CLOSED-TASK-FINAL
    cause: TERM-TASK-STATUS
    relationship: uses-terms
    digest: sha256:e60f101770703f8596b1d95801c33166e909f67f4c762b909f84c0837e98b4e6
    cause-digest: sha256:b475aed3fb5dfbad995fd2267193ca4ca6c14d746d422064d2ca48a7f8cab6d7
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: FR-TASKS-CANCEL-TASK
    cause: TERM-TASK-STATUS
    relationship: uses-terms
    digest: sha256:5e9f0c5cf475c71536ee549c99d2c638354aa58c6f462e44350123df286b41ae
    cause-digest: sha256:b475aed3fb5dfbad995fd2267193ca4ca6c14d746d422064d2ca48a7f8cab6d7
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: FR-TASKS-COMPLETE-TASK
    cause: TERM-TASK-STATUS
    relationship: uses-terms
    digest: sha256:37265014449d4bc6e107f6c0a712fef40f79ca2b9ad05b0f1744d5efea99a9e7
    cause-digest: sha256:b475aed3fb5dfbad995fd2267193ca4ca6c14d746d422064d2ca48a7f8cab6d7
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: FR-TASKS-RESCHEDULE-TASK
    cause: TERM-TASK-STATUS
    relationship: uses-terms
    digest: sha256:fac1dd4789a915678dad0cc3e00cc4ad23c4c586386daaa76eb3db93116bcb18
    cause-digest: sha256:b475aed3fb5dfbad995fd2267193ca4ca6c14d746d422064d2ca48a7f8cab6d7
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: SB-TASKS-CANCEL-COMPLETED-REJECTED
    cause: TERM-TASK-STATUS
    relationship: uses-terms
    digest: sha256:39a82947223d2619dfe0843efad64280ebd9f24a6b60b6d9a30b54a7faca3111
    cause-digest: sha256:b475aed3fb5dfbad995fd2267193ca4ca6c14d746d422064d2ca48a7f8cab6d7
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: SB-TASKS-CANCEL-TASK
    cause: TERM-TASK-STATUS
    relationship: uses-terms
    digest: sha256:b303095cc87548586f3adf3ecf9a84d66899780ecd2a219b639e7ad65ad02a38
    cause-digest: sha256:b475aed3fb5dfbad995fd2267193ca4ca6c14d746d422064d2ca48a7f8cab6d7
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: SB-TASKS-CANCEL-TWICE-REJECTED
    cause: TERM-TASK-STATUS
    relationship: uses-terms
    digest: sha256:c57195479865c3c8011e543afed3ff920397c99af7a2092a9d31baf134d27fa0
    cause-digest: sha256:b475aed3fb5dfbad995fd2267193ca4ca6c14d746d422064d2ca48a7f8cab6d7
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: SB-TASKS-COMPLETE-CANCELLED-REJECTED
    cause: TERM-TASK-STATUS
    relationship: uses-terms
    digest: sha256:c2d472fae4055737dd7c149f164d86b15ca3a13c65fb0ca0c828ffa272660c7e
    cause-digest: sha256:b475aed3fb5dfbad995fd2267193ca4ca6c14d746d422064d2ca48a7f8cab6d7
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: SB-TASKS-COMPLETE-TASK
    cause: TERM-TASK-STATUS
    relationship: uses-terms
    digest: sha256:3ae707f9f316ff0ea29829ec4d8d1ca8eaddb830fe9e6741c1e8db599ac06dfa
    cause-digest: sha256:b475aed3fb5dfbad995fd2267193ca4ca6c14d746d422064d2ca48a7f8cab6d7
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: SB-TASKS-COMPLETE-TWICE-REJECTED
    cause: TERM-TASK-STATUS
    relationship: uses-terms
    digest: sha256:52c4ea998b1fa7c9360ac72fa9c6dae7b7b45f2f8e7c688592e3f15476af31ee
    cause-digest: sha256:b475aed3fb5dfbad995fd2267193ca4ca6c14d746d422064d2ca48a7f8cab6d7
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: SB-TASKS-CREATE-TITLE-ONLY
    cause: TERM-TASK-STATUS
    relationship: uses-terms
    digest: sha256:bcbf32fd1f327efefaa0c56ffaed2c4f54081c811afc71b7d1505d19602d6acd
    cause-digest: sha256:b475aed3fb5dfbad995fd2267193ca4ca6c14d746d422064d2ca48a7f8cab6d7
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: SB-TASKS-RESCHEDULE-CANCELLED-REJECTED
    cause: TERM-TASK-STATUS
    relationship: uses-terms
    digest: sha256:0641f801074f6b8dca8663cad2694ad989e31d834d99f942fc2980253581180a
    cause-digest: sha256:b475aed3fb5dfbad995fd2267193ca4ca6c14d746d422064d2ca48a7f8cab6d7
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: SB-TASKS-RESCHEDULE-COMPLETED-REJECTED
    cause: TERM-TASK-STATUS
    relationship: uses-terms
    digest: sha256:1f151eb49fdccb72641b3debf883f5b7bfb1c48085c197f69ddfbe59dae86e79
    cause-digest: sha256:b475aed3fb5dfbad995fd2267193ca4ca6c14d746d422064d2ca48a7f8cab6d7
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: TERM-TASK
    cause: TERM-TASK-STATUS
    relationship: uses-terms
    digest: sha256:56e9e73c7427f627b729be313364b0e56d485c7be6eb95ece3f5fdf44a3de676
    cause-digest: sha256:b475aed3fb5dfbad995fd2267193ca4ca6c14d746d422064d2ca48a7f8cab6d7
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: UC-TASKS-CANCEL-TASK
    cause: TERM-TASK-STATUS
    relationship: uses-terms
    digest: sha256:d053307faf2e779cab18860261edc220f47e4b5b8f658610c5212b77a3c2d8f1
    cause-digest: sha256:b475aed3fb5dfbad995fd2267193ca4ca6c14d746d422064d2ca48a7f8cab6d7
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: UC-TASKS-COMPLETE-TASK
    cause: TERM-TASK-STATUS
    relationship: uses-terms
    digest: sha256:b7276dd93c2b33856d6050504e7bdb80aa1cc860598b4f8e2e013422b69f9810
    cause-digest: sha256:b475aed3fb5dfbad995fd2267193ca4ca6c14d746d422064d2ca48a7f8cab6d7
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: UC-TASKS-RESCHEDULE-TASK
    cause: TERM-TASK-STATUS
    relationship: uses-terms
    digest: sha256:916912c4f36df9f666f5514b9dc88f1ed121af7603368b01068c442c3752f63e
    cause-digest: sha256:b475aed3fb5dfbad995fd2267193ca4ca6c14d746d422064d2ca48a7f8cab6d7
    reason: "Only a sentence about the removed task boards changes in the term."
  - id: BC-TASKS
    cause: BR-TASKS-ROUTINE-HISTORY
    relationship: applies-to
    digest: sha256:30abcef1a1eaa3f38dfcb0ada4d54bb3a4f83b4b9c50f1ae3d68b0faa4f835d3
    cause-digest: sha256:a1b6ae4b819e64579a6e7b8abac7839c24a16dc89c8554957d895a8d0e40a3f9
    reason: "The boundary of the context does not change."
  - id: BC-TASKS
    cause: BR-TASKS-ROUTINES-PROJECTED
    relationship: applies-to
    digest: sha256:30abcef1a1eaa3f38dfcb0ada4d54bb3a4f83b4b9c50f1ae3d68b0faa4f835d3
    cause-digest: sha256:1c7ef5e8963cba705f013e56716838b3d28e50f35108837eefb273d3b070f857
    reason: "Routines are still projected and never stored as tasks. The new rule says which days count."
  - id: BC-TASKS
    cause: BR-TASKS-TASKS-CREATED-EXPLICITLY
    relationship: applies-to
    digest: sha256:30abcef1a1eaa3f38dfcb0ada4d54bb3a4f83b4b9c50f1ae3d68b0faa4f835d3
    cause-digest: sha256:c2a305156d0d43401168dae42980d9284c308e1da6eda64cc4682a732fff9095
    reason: "Only the reference to a removed term changes. The rule is the same."
  - id: QR-PRODUCT-CAPTURE-EASIER-THAN-REMEMBERING
    cause: UC-TASKS-CREATE-TASK
    relationship: applies-to
    digest: sha256:8481194f2c3fb06e4c6d24ab85b116e0f6f08200e1ece492593e2eb554a4e8ac
    cause-digest: sha256:9988aa6d3fb9f17028e43d7277f51e77665177800da5f88077591a3572817a28
    reason: "It does not mention the origin of a task, which is all that leaves the use case."
  - id: UC-TASKS-CREATE-ROUTINE
    cause: BR-TASKS-ROUTINES-PROJECTED
    relationship: governed-by
    digest: sha256:bce1c21eeb9d127bc3eaf103c62553f15e7d61254c9c303cda4229fd82a89640
    cause-digest: sha256:1c7ef5e8963cba705f013e56716838b3d28e50f35108837eefb273d3b070f857
    reason: "Routines are still projected and never stored as tasks. The new rule says which days count."
  - id: UC-TASKS-SEE-WORK-IN-AGENDA
    cause: BR-TASKS-ROUTINES-PROJECTED
    relationship: governed-by
    digest: sha256:f5569fbce071d60c16a1a0215d73ca800128b163b02db4723e93e7a3de549a89
    cause-digest: sha256:1c7ef5e8963cba705f013e56716838b3d28e50f35108837eefb273d3b070f857
    reason: "Routines are still projected and never stored as tasks. The new rule says which days count."
  - id: UC-TASKS-UPDATE-ROUTINE
    cause: BR-TASKS-ROUTINES-PROJECTED
    relationship: governed-by
    digest: sha256:98a3a56262d80553acf4ace63bae2760a64958a4e6198b0e8d4e3f702208e591
    cause-digest: sha256:1c7ef5e8963cba705f013e56716838b3d28e50f35108837eefb273d3b070f857
    reason: "Routines are still projected and never stored as tasks. The new rule says which days count."
  - id: UC-TASKS-CREATE-ROUTINE
    cause: BR-TASKS-VALID-ROUTINE-RECURRENCE
    relationship: governed-by
    digest: sha256:bce1c21eeb9d127bc3eaf103c62553f15e7d61254c9c303cda4229fd82a89640
    cause-digest: sha256:33652d01d75ae80eb136e2d63a2d61770270f0f2115c0a21082c2a0baec9f51b
    reason: "It already refers to a valid recurrence, and what was invalid still is. The change adds the last day of the month."
  - id: UC-TASKS-UPDATE-ROUTINE
    cause: BR-TASKS-VALID-ROUTINE-RECURRENCE
    relationship: governed-by
    digest: sha256:98a3a56262d80553acf4ace63bae2760a64958a4e6198b0e8d4e3f702208e591
    cause-digest: sha256:33652d01d75ae80eb136e2d63a2d61770270f0f2115c0a21082c2a0baec9f51b
    reason: "It already refers to a valid recurrence, and what was invalid still is. The change adds the last day of the month."
  - id: SB-TASKS-AGENDA-SHOWS-ROUTINE-OCCURRENCE
    cause: BR-TASKS-ROUTINES-PROJECTED
    relationship: illustrates
    digest: sha256:8f906c3cd815100e77ad9e58b7644e040d6a56fb5a90e044e9d10374723ffe57
    cause-digest: sha256:1c7ef5e8963cba705f013e56716838b3d28e50f35108837eefb273d3b070f857
    reason: "Routines are still projected and never stored as tasks. The new rule says which days count."
  - id: SB-TASKS-CREATE-WEEKLY-ROUTINE
    cause: BR-TASKS-ROUTINES-PROJECTED
    relationship: illustrates
    digest: sha256:65a8de7739f2b91097d53b213361c6abbff255bd889a5635014f0428d5ff9125
    cause-digest: sha256:1c7ef5e8963cba705f013e56716838b3d28e50f35108837eefb273d3b070f857
    reason: "Routines are still projected and never stored as tasks. The new rule says which days count."
  - id: SB-TASKS-ROUTINE-INVALID-RECURRENCE-REJECTED
    cause: BR-TASKS-VALID-ROUTINE-RECURRENCE
    relationship: illustrates
    digest: sha256:1aed84198c977170f9713d462020534a7bf93731f9221a08201e0261990b5bce
    cause-digest: sha256:33652d01d75ae80eb136e2d63a2d61770270f0f2115c0a21082c2a0baec9f51b
    reason: "It already refers to a valid recurrence, and what was invalid still is. The change adds the last day of the month."
  - id: SB-TASKS-CREATE-NON-MEMBER-REJECTED
    cause: UC-TASKS-CREATE-TASK
    relationship: illustrates
    digest: sha256:d019f7ec0755b3ad54ce0daa687185573c376e5cee3972cdd880bda27790b635
    cause-digest: sha256:9988aa6d3fb9f17028e43d7277f51e77665177800da5f88077591a3572817a28
    reason: "It does not mention the origin of a task, which is all that leaves the use case."
  - id: SB-TASKS-CREATE-TITLE-ONLY
    cause: UC-TASKS-CREATE-TASK
    relationship: illustrates
    digest: sha256:bcbf32fd1f327efefaa0c56ffaed2c4f54081c811afc71b7d1505d19602d6acd
    cause-digest: sha256:9988aa6d3fb9f17028e43d7277f51e77665177800da5f88077591a3572817a28
    reason: "It does not mention the origin of a task, which is all that leaves the use case."
  - id: SB-TASKS-CREATE-WITH-ASSIGNEE-DUE
    cause: UC-TASKS-CREATE-TASK
    relationship: illustrates
    digest: sha256:64d57651301e3967dc29a1dde6e10cdc0988ca5cd9432bf5dabbd096c9e8e386
    cause-digest: sha256:9988aa6d3fb9f17028e43d7277f51e77665177800da5f88077591a3572817a28
    reason: "It does not mention the origin of a task, which is all that leaves the use case."
  - id: BR-AGENDA-PROJECTION-READ-ONLY
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:e403182084fc59ca02c67a684a1619adf896f816aea4d7ab9c40bf589c0fc874
    cause-digest: sha256:b6c809047af6a877d45b4b1bc47a28243af8b6bf1779b72c7165efcd08ee2609
    reason: "It speaks of occurrences on matching dates, which stays true. The term now says that a date shows the definition of that date."
  - id: BR-TASKS-PAUSE-RESUME
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:cb9742c0594f5caa828c8d828424d4bd6c132e2ab43fa923717aa5d390a9727f
    cause-digest: sha256:b6c809047af6a877d45b4b1bc47a28243af8b6bf1779b72c7165efcd08ee2609
    reason: "It speaks of occurrences on matching dates, which stays true. The term now says that a date shows the definition of that date."
  - id: BR-TASKS-PAUSE-UNTIL-RESUMES
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:3c90b3061e875911df751e0468e4447f1b141584662bd13d67d802165b3a17f4
    cause-digest: sha256:b6c809047af6a877d45b4b1bc47a28243af8b6bf1779b72c7165efcd08ee2609
    reason: "It speaks of occurrences on matching dates, which stays true. The term now says that a date shows the definition of that date."
  - id: FR-TASKS-RESUME-ROUTINE
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:ca14a5d469152463f35cf906cc9e4e84cd6f987682c54d4710f5c30744e29052
    cause-digest: sha256:b6c809047af6a877d45b4b1bc47a28243af8b6bf1779b72c7165efcd08ee2609
    reason: "It speaks of occurrences on matching dates, which stays true. The term now says that a date shows the definition of that date."
  - id: SB-TASKS-AGENDA-SHOWS-ROUTINE-OCCURRENCE
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:8f906c3cd815100e77ad9e58b7644e040d6a56fb5a90e044e9d10374723ffe57
    cause-digest: sha256:b6c809047af6a877d45b4b1bc47a28243af8b6bf1779b72c7165efcd08ee2609
    reason: "It speaks of occurrences on matching dates, which stays true. The term now says that a date shows the definition of that date."
  - id: SB-TASKS-RESUME-ROUTINE
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:d599e1ba868b9f3e6ff952ddfab86373427a3f256dfcf2f832a85de2d543903e
    cause-digest: sha256:b6c809047af6a877d45b4b1bc47a28243af8b6bf1779b72c7165efcd08ee2609
    reason: "It speaks of occurrences on matching dates, which stays true. The term now says that a date shows the definition of that date."
  - id: SB-TASKS-UPDATE-ROUTINE
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:21edeb0c219f76d65f74dfa7228a1c6b75e5c4e70b091947c573a0f3fa0172ca
    cause-digest: sha256:b6c809047af6a877d45b4b1bc47a28243af8b6bf1779b72c7165efcd08ee2609
    reason: "It speaks of occurrences on matching dates, which stays true. The term now says that a date shows the definition of that date."
  - id: TERM-ROUTINE
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:b3f7531e4bd47453d7459e7c09af054bdfaeda3eb93b5df12a35d5b03fbf3a0a
    cause-digest: sha256:b6c809047af6a877d45b4b1bc47a28243af8b6bf1779b72c7165efcd08ee2609
    reason: "It speaks of occurrences on matching dates, which stays true. The term now says that a date shows the definition of that date."
  - id: UC-TASKS-CREATE-ROUTINE
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:bce1c21eeb9d127bc3eaf103c62553f15e7d61254c9c303cda4229fd82a89640
    cause-digest: sha256:b6c809047af6a877d45b4b1bc47a28243af8b6bf1779b72c7165efcd08ee2609
    reason: "It speaks of occurrences on matching dates, which stays true. The term now says that a date shows the definition of that date."
  - id: UC-TASKS-PAUSE-ROUTINE
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:474615dce1430aae101a7b2145525600ab09646917d7b7e8d22aadb1dd990ad0
    cause-digest: sha256:b6c809047af6a877d45b4b1bc47a28243af8b6bf1779b72c7165efcd08ee2609
    reason: "It speaks of occurrences on matching dates, which stays true. The term now says that a date shows the definition of that date."
  - id: UC-TASKS-RESUME-ROUTINE
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:a1aa36e575fe8521b1c35ed525e537d2e9f34476dbffc6752270b4c442da0ea6
    cause-digest: sha256:b6c809047af6a877d45b4b1bc47a28243af8b6bf1779b72c7165efcd08ee2609
    reason: "It speaks of occurrences on matching dates, which stays true. The term now says that a date shows the definition of that date."
  - id: UC-TASKS-SEE-WORK-IN-AGENDA
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:f5569fbce071d60c16a1a0215d73ca800128b163b02db4723e93e7a3de549a89
    cause-digest: sha256:b6c809047af6a877d45b4b1bc47a28243af8b6bf1779b72c7165efcd08ee2609
    reason: "It speaks of occurrences on matching dates, which stays true. The term now says that a date shows the definition of that date."
  - id: UC-TASKS-UPDATE-ROUTINE
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:98a3a56262d80553acf4ace63bae2760a64958a4e6198b0e8d4e3f702208e591
    cause-digest: sha256:b6c809047af6a877d45b4b1bc47a28243af8b6bf1779b72c7165efcd08ee2609
    reason: "It speaks of occurrences on matching dates, which stays true. The term now says that a date shows the definition of that date."
  - id: SB-TASKS-CREATE-WEEKLY-ROUTINE
    cause: TERM-ROUTINE-RECURRENCE
    relationship: uses-terms
    digest: sha256:65a8de7739f2b91097d53b213361c6abbff255bd889a5635014f0428d5ff9125
    cause-digest: sha256:70dce983974b4d5b5a0bedce499d3f0133cbf5f68faf452a3cee9dac8c517e0c
    reason: "It does not list the days that a month can have. The term now includes the last one."
  - id: SB-TASKS-ROUTINE-INVALID-RECURRENCE-REJECTED
    cause: TERM-ROUTINE-RECURRENCE
    relationship: uses-terms
    digest: sha256:1aed84198c977170f9713d462020534a7bf93731f9221a08201e0261990b5bce
    cause-digest: sha256:70dce983974b4d5b5a0bedce499d3f0133cbf5f68faf452a3cee9dac8c517e0c
    reason: "It does not list the days that a month can have. The term now includes the last one."
  - id: TERM-ROUTINE
    cause: TERM-ROUTINE-RECURRENCE
    relationship: uses-terms
    digest: sha256:b3f7531e4bd47453d7459e7c09af054bdfaeda3eb93b5df12a35d5b03fbf3a0a
    cause-digest: sha256:70dce983974b4d5b5a0bedce499d3f0133cbf5f68faf452a3cee9dac8c517e0c
    reason: "It does not list the days that a month can have. The term now includes the last one."
  - id: UC-TASKS-CREATE-ROUTINE
    cause: TERM-ROUTINE-RECURRENCE
    relationship: uses-terms
    digest: sha256:bce1c21eeb9d127bc3eaf103c62553f15e7d61254c9c303cda4229fd82a89640
    cause-digest: sha256:70dce983974b4d5b5a0bedce499d3f0133cbf5f68faf452a3cee9dac8c517e0c
    reason: "It does not list the days that a month can have. The term now includes the last one."
  - id: UC-TASKS-UPDATE-ROUTINE
    cause: TERM-ROUTINE-RECURRENCE
    relationship: uses-terms
    digest: sha256:98a3a56262d80553acf4ace63bae2760a64958a4e6198b0e8d4e3f702208e591
    cause-digest: sha256:70dce983974b4d5b5a0bedce499d3f0133cbf5f68faf452a3cee9dac8c517e0c
    reason: "It does not list the days that a month can have. The term now includes the last one."
---

## Problem

The model says that the history of a routine does not change, and also that its occurrences always follow its current definition. The product followed the second: a new routine appeared in past years, and the days of a pause came back when the routine was resumed.

The model does not say what happens to a routine on day 31 in a shorter month. It asks for task boards, although there is no surface for them (Q-0052), and for the origin of a task, which nobody sees and the product does not record. Some accepted requirements have only a plain scenario, which a test cannot cite.

## Intended Product Outcome

The past days of a routine do not change. A person decides what a routine does when its day does not come. The model asks only for what the product offers, and each accepted behaviour of Tasks has an example.

## Rationale

The owner decided on 29 December 2026:

- A routine does not appear before its creation or during a pause, and a change counts from its day.
- The product asks before it uses the last day of the month. Moving a routine without asking is a risk.
- The task boards and the origin of a task leave the model. The household reviews its work in the Agenda and in Areas.
- The missing examples are added.

A yearly routine on a day that its month never has, such as 31 April, is rejected, because it would never appear.

## Affected Product Areas

Tasks and Agenda.

## Open Questions

None.

## Product Acceptance

- A test can cite an example for each rule on the days of a routine.
- Each accepted requirement of Tasks has at least one example.

## Out of Scope

- The repeat of a list item, which keeps its own rule (BR-LISTS-REPEAT-DAYS).
- Tests and code.
