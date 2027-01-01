---
id: CHG-ROUTINES-CALENDAR
type: product-change
title: Schedule repeating activities as routines
status: draft
base-revision: 'acf49dc3cf9d83ac1fedffefc088fd6c0ff95b6a'
operations:
  add: []
  modify:
    - BC-LISTS
    - BC-TASKS
    - BR-CALENDAR-WHO-PLANS-FOR-WHOM
    - BR-PRODUCT-HOUSEHOLD-LANGUAGE
    - BR-QUIET-HOURS
    - BR-REMINDER-DELIVERY
    - BR-STANDING-PERMISSION
    - BR-TASKS-DISTINCT-EXECUTION-MODELS
    - BR-TASKS-ROUTINES-PROJECTED
    - BR-TELEGRAM-DELIVERY
    - FR-TASKS-AGENDA-PROJECTION
    - FR-TASKS-CREATE-ROUTINE
    - FR-TASKS-UPDATE-ROUTINE
    - FR-TELEGRAM-REMINDERS
    - TERM-ITEM-REPEAT-RULE
    - TERM-PLAN
    - TERM-REMINDER
    - TERM-ROUTINE
    - TERM-ROUTINE-OCCURRENCE
    - TERM-ROUTINE-RECURRENCE
    - TERM-TASK
    - UC-AGENDA-INSPECT-ENTRY
    - UC-TASKS-CREATE-ROUTINE
    - UC-TASKS-RESUME-ROUTINE
    - UC-TASKS-SEE-WORK-IN-AGENDA
    - UC-TASKS-UPDATE-ROUTINE
    - UC-TELEGRAM-CONFIGURE-JOB
    - UC-TELEGRAM-REMIND
  remove: []
unaffected:
  - id: BR-AREAS-ARCHIVED-LEAVES-WORK
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:a27c89d38a0bcdf511c4c7148eb56a4d9bbbc71b4798caa29748cf8a5e49ea66
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: BR-DIRECT-READS-WITHOUT-AGENTS
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:916f9dbf2e903d77dec5ef2886272f04166bde59cd82ceb8c716b65e622fb3d7
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: BR-LISTS-AGENDA-PROJECTION
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:c60ba31adcbc7f86578a7252565b861dfa4ee7947ba018a1f9b9a40f82306967
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: BR-LISTS-HOUSEHOLD-SCOPED
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:4b6ceded7b878e265d641f2ebf7a89d99c1d32e15cf0c25231c8591d1d76f199
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: BR-LISTS-ITEM-IS-NOT-A-TASK
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:3d1bef6b9be254d8683460f8e32fdc7e3dfe406720927975e5ec5dbc646f1faa
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: BR-LISTS-PRIVATE-LIST
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:3abb807bc880d14d6be3facf80712c5e4502a54cab913298a4b7d4a18020505b
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: CON-LISTS-ITEM-CAPABILITY-BOUNDARY
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:f0b4e3bfe38b1249e7261996f8b21420e271b1c5ee0d349e7a42264f23bdfe9e
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: CON-PRODUCT-HOUSEHOLD-ASSETS-BOUNDARIES
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:cdc3766e60717f042d2a1c5b99f93b4e62ec710bfaa9fa7c4b7fe798d661a659
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: CON-PRODUCT-HOUSEHOLD-FIRST
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:40c8628e2f44fba175c52ed382f24022d58756b9784aeb6d53fc21b0348a2792
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: CON-PRODUCT-NO-MAGIC-AUTOMATION
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:b2f70ae133049977a0b4fbca579a482a53648c8733522c106f17b031fd7d9471
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: CON-PRODUCT-SEPARATE-AXES
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:52907608cc98a5b9cdc0a9ecbf43c840741d24e8661c610c28bc77560295741f
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: QR-LISTS-REAL-TIME-SHARING
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:f6395989e6f67550ef00dca8128c89a18c06d7f918afd3c90d3300b5e2c64b9e
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: BR-TASKS-ARCHIVED-AREA-CLEARED
    cause: BC-TASKS
    relationship: applies-to
    digest: sha256:3334e78310889e51497c45b324544bef1b473b448e751656b8f5ddcc1ff2a43d
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "Tasks retains its ownership and operations. The broader meaning of Routine adds no task action."
  - id: BR-TASKS-AREA-CATEGORISES-ONLY
    cause: BC-TASKS
    relationship: applies-to
    digest: sha256:ce8e5cddc66ea41f7f9dbfa41834a89820ad284041b1e206fea01069c26ae8e1
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "Tasks retains its ownership and operations. The broader meaning of Routine adds no task action."
  - id: BR-TASKS-EXPLICIT-ASSIGNMENT
    cause: BC-TASKS
    relationship: applies-to
    digest: sha256:2191205476c2b2c2c39cf5e35c3e16445da5612bf38f64a8fc5cbc92b74fa541
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "Tasks retains its ownership and operations. The broader meaning of Routine adds no task action."
  - id: BR-TASKS-ROUTINE-HISTORY
    cause: BC-TASKS
    relationship: applies-to
    digest: sha256:a1b6ae4b819e64579a6e7b8abac7839c24a16dc89c8554957d895a8d0e40a3f9
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "Tasks retains its ownership and operations. The broader meaning of Routine adds no task action."
  - id: BR-TASKS-TASKS-CREATED-EXPLICITLY
    cause: BC-TASKS
    relationship: applies-to
    digest: sha256:c2a305156d0d43401168dae42980d9284c308e1da6eda64cc4682a732fff9095
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "Tasks retains its ownership and operations. The broader meaning of Routine adds no task action."
  - id: CON-PRODUCT-HOUSEHOLD-ASSETS-BOUNDARIES
    cause: BC-TASKS
    relationship: applies-to
    digest: sha256:cdc3766e60717f042d2a1c5b99f93b4e62ec710bfaa9fa7c4b7fe798d661a659
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "Tasks retains its ownership and operations. The broader meaning of Routine adds no task action."
  - id: CON-PRODUCT-HOUSEHOLD-FIRST
    cause: BC-TASKS
    relationship: applies-to
    digest: sha256:40c8628e2f44fba175c52ed382f24022d58756b9784aeb6d53fc21b0348a2792
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "Tasks retains its ownership and operations. The broader meaning of Routine adds no task action."
  - id: CON-PRODUCT-NO-MAGIC-AUTOMATION
    cause: BC-TASKS
    relationship: applies-to
    digest: sha256:b2f70ae133049977a0b4fbca579a482a53648c8733522c106f17b031fd7d9471
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "Tasks retains its ownership and operations. The broader meaning of Routine adds no task action."
  - id: CON-PRODUCT-SEPARATE-AXES
    cause: BC-TASKS
    relationship: applies-to
    digest: sha256:52907608cc98a5b9cdc0a9ecbf43c840741d24e8661c610c28bc77560295741f
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "Tasks retains its ownership and operations. The broader meaning of Routine adds no task action."
  - id: BC-CALENDAR
    cause: BR-CALENDAR-WHO-PLANS-FOR-WHOM
    relationship: applies-to
    digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    cause-digest: sha256:b83e6c71a889b29c0d2db4f78a5fc3ba0aee5307220cc7fc756c2f985ca830b9
    reason: "The same people may act on a single Plan. The removed exception only covered repeated Plans."
  - id: BC-CALENDAR
    cause: BR-PRODUCT-HOUSEHOLD-LANGUAGE
    relationship: applies-to
    digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    cause-digest: sha256:00e82651c38c1072e642fb8c67e2f8ac505bf7629c910396503663ce9f03c8ae
    reason: "The household vocabulary stays the same. Only the range of activities called a routine expands."
  - id: BC-FAMILY
    cause: BR-PRODUCT-HOUSEHOLD-LANGUAGE
    relationship: applies-to
    digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    cause-digest: sha256:00e82651c38c1072e642fb8c67e2f8ac505bf7629c910396503663ce9f03c8ae
    reason: "The household vocabulary stays the same. Only the range of activities called a routine expands."
  - id: BC-MEAL-PLANNING
    cause: BR-PRODUCT-HOUSEHOLD-LANGUAGE
    relationship: applies-to
    digest: sha256:bb3de4faf9d7ae3434d0db4180f005236ef81bc3ab84875aaa364e97ac3e66bd
    cause-digest: sha256:00e82651c38c1072e642fb8c67e2f8ac505bf7629c910396503663ce9f03c8ae
    reason: "The household vocabulary stays the same. Only the range of activities called a routine expands."
  - id: BC-RESPONSIBILITIES
    cause: BR-PRODUCT-HOUSEHOLD-LANGUAGE
    relationship: applies-to
    digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    cause-digest: sha256:00e82651c38c1072e642fb8c67e2f8ac505bf7629c910396503663ce9f03c8ae
    reason: "The household vocabulary stays the same. Only the range of activities called a routine expands."
  - id: BC-CHATS
    cause: BR-QUIET-HOURS
    relationship: applies-to
    digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    cause-digest: sha256:c84ba8953ecd077aad62cced491f92c3a585bef785bd0c138489b4f2cf7bc3a6
    reason: "The household setting, waiting rules and one-off exceptions still apply."
  - id: BC-FAMILY
    cause: BR-QUIET-HOURS
    relationship: applies-to
    digest: sha256:f47f348c87f368e4a3d46c89283bd61b72a986caf2e7fa91b11552280c6a7adb
    cause-digest: sha256:c84ba8953ecd077aad62cced491f92c3a585bef785bd0c138489b4f2cf7bc3a6
    reason: "The household setting, waiting rules and one-off exceptions still apply."
  - id: BC-CALENDAR
    cause: BR-REMINDER-DELIVERY
    relationship: applies-to
    digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    cause-digest: sha256:5ea044584445f662d57bdb1f868e6be34854dd7bcef7a3a71ea95f54a1f5a9ee
    reason: "The verified family group and delivery of a Plan reminder stay the same."
  - id: BC-CHATS
    cause: BR-REMINDER-DELIVERY
    relationship: applies-to
    digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    cause-digest: sha256:5ea044584445f662d57bdb1f868e6be34854dd7bcef7a3a71ea95f54a1f5a9ee
    reason: "The verified family group and delivery of a Plan reminder stay the same."
  - id: BC-AGENTS
    cause: BR-STANDING-PERMISSION
    relationship: applies-to
    digest: sha256:b5e11ce0d85204011e5be0bdb31efb0ab6718be411e1f2fdef1e126581e74cde
    cause-digest: sha256:036a383ecfa238311e499d679ba97123b248c12a6243663e2fde040541d8333c
    reason: "The permission process and Undo stay the same. Only the repeated Plan example goes away."
  - id: BC-CHATS
    cause: BR-STANDING-PERMISSION
    relationship: applies-to
    digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    cause-digest: sha256:036a383ecfa238311e499d679ba97123b248c12a6243663e2fde040541d8333c
    reason: "The permission process and Undo stay the same. Only the repeated Plan example goes away."
  - id: BC-CHATS
    cause: BR-TELEGRAM-DELIVERY
    relationship: applies-to
    digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    cause-digest: sha256:feeb3dfe68814badca8f6c90e6ef74a3c48e8b941f20b49d7ab4f2bfb62d143c
    reason: "Only the reminder exception expands. Other sends retain their retry limits and uncertainty handling."
  - id: QR-AGENDA-MOBILE-PARITY
    cause: UC-AGENDA-INSPECT-ENTRY
    relationship: applies-to
    digest: sha256:7096274135e4808dfaec9a30523645cebc0e11bfad842b073078f08052633187
    cause-digest: sha256:45587d41a4c71608deb26948d3ed59e6397c35f6a665760d729988d5866fc0e4
    reason: "The same detail opens in place. The Plan no longer lists recurrence."
  - id: QR-PRODUCT-CAPTURE-EASIER-THAN-REMEMBERING
    cause: UC-TASKS-CREATE-ROUTINE
    relationship: applies-to
    digest: sha256:8481194f2c3fb06e4c6d24ab85b116e0f6f08200e1ece492593e2eb554a4e8ac
    cause-digest: sha256:0265f9b1db54d8f457ab2d49ce195d3f52b810bafd178bc53c467ddd702b5626
    reason: "The two new choices are optional. The existing required fields, validation and initial state still apply."
  - id: QR-TELEGRAM-PRIVACY
    cause: UC-TELEGRAM-CONFIGURE-JOB
    relationship: applies-to
    digest: sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba
    cause-digest: sha256:758b5259b1d69c08cc19007d6eb5c0c361577055995856449650c23e47225d03
    reason: "The daily summary reads the same shared Agenda with the same authority and schedule."
  - id: QR-TELEGRAM-PRIVACY
    cause: UC-TELEGRAM-REMIND
    relationship: applies-to
    digest: sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba
    cause-digest: sha256:642132619dfc7edbf78cdb2760c18792f3fed72dbff1ac7d5affcbeab3e8af44
    reason: "A Plan reminder still reaches the verified group once. The same disclosure limits apply to routines."
  - id: UC-LISTS-ADD-ITEM
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:f165e711919566ba03f2a4ad0ea63dc16beffd9e2b93e2db5351d3caf5148768
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: UC-LISTS-ARCHIVE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:1b1904e7a6583bce2e708950e1b87060cdf5c7ac0ae7432036226211825a0cde
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: UC-LISTS-BROWSE-LISTS
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:a7fa4ea6d5c3f9883d8ac107767c30b803c6125916e499c3a53ec11556436e41
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: UC-LISTS-CLEAR-ITEM-SCHEDULE
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:05f0d58c57bd00c204408ac467a377cf46cb4cd0c45a8ac8c55b715000691046
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: UC-LISTS-CREATE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:82df9acf755674420aae2f412b71663853188987c855c12931e78c38a4db8f4d
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: UC-LISTS-DELETE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:0c3a0dbbd19ff377fb4f71886f1ed876905cbf334a4906f34585c66da568ead0
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: UC-LISTS-MAKE-LIST-PRIVATE
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:ac71fb9e5bdf4e64c753b3e4e4b59cc3fd39741a71b36e75f58e944c6581c4f3
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: UC-LISTS-OPEN-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:8e1a65110f288baa5f7fb827197590037cb9e7255c9cb1d61ac0c85d656cfa10
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: UC-LISTS-REMOVE-ITEM
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:2a51e7adc13cc1faedcd697f14bad87a91fbc9b9ec7eaf3056c0b7d3769c8a33
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: UC-LISTS-REORDER-ITEMS
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:c2f711de4be452a677c289178af777c6ef0ad86bcf2470b02f6302c3beede29b
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: UC-LISTS-RESTORE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:8d6749745dfdea956d173ff87481388095f41038b3308451ff609703da340667
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: UC-LISTS-SCHEDULE-ITEM
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:5b2e3601d86578a482750ded8406f3b40f0df108251b785d75972f89a27028a9
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: UC-LISTS-SEE-ITEMS-IN-AGENDA
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:4a2b8670dfefa2357828395c285d15f925eb46b6d539b601c2ed2788fc8bac85
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: UC-LISTS-SET-ITEM-IMPORTANCE
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:e9ee3917dd20c6c3b2489bb69338cd8b42597b8011f48d62341f7cd4afd1c8e7
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: UC-LISTS-TOGGLE-ITEM
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:591b03f8b2639723dea6a3788c966a07d62a753f8b135195463a686386cb656b
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: UC-LISTS-UPDATE-ITEM
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:da03e156bcb1280aeb5b60d118c85ad437d579fb7b4e5d14331e229d7b51cdc9
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: UC-LISTS-UPDATE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:beeba258dbe3f6ba50f32647f6b064962b1f00a98e110f816e1f4f75f702b52a
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: UC-TASKS-ASSIGN-TASK
    cause: BC-TASKS
    relationship: bounded-context
    digest: sha256:df5b78218f38095e36b6ce8f465db2f20b5f5564a8788a4dbbe59b4175dad514
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "A task remains an explicit piece of work with the same actions."
  - id: UC-TASKS-CANCEL-TASK
    cause: BC-TASKS
    relationship: bounded-context
    digest: sha256:d053307faf2e779cab18860261edc220f47e4b5b8f658610c5212b77a3c2d8f1
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "A task remains an explicit piece of work with the same actions."
  - id: UC-TASKS-CHANGE-DETAILS
    cause: BC-TASKS
    relationship: bounded-context
    digest: sha256:9fe5c76cb0065762692f1b03b9ed72bb537feab1df6fac54c4ae60d3e800d803
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "A task remains an explicit piece of work with the same actions."
  - id: UC-TASKS-COMPLETE-TASK
    cause: BC-TASKS
    relationship: bounded-context
    digest: sha256:b7276dd93c2b33856d6050504e7bdb80aa1cc860598b4f8e2e013422b69f9810
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "A task remains an explicit piece of work with the same actions."
  - id: UC-TASKS-CREATE-TASK
    cause: BC-TASKS
    relationship: bounded-context
    digest: sha256:9988aa6d3fb9f17028e43d7277f51e77665177800da5f88077591a3572817a28
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "A task remains an explicit piece of work with the same actions."
  - id: UC-TASKS-DELETE-ROUTINE
    cause: BC-TASKS
    relationship: bounded-context
    digest: sha256:a58c5e60469db9f04afd59eea3557e32fcdca535d7b0aa49b17f2b1d5817b951
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "Tasks retains its ownership and operations. The broader meaning of Routine adds no task action."
  - id: UC-TASKS-PAUSE-ROUTINE
    cause: BC-TASKS
    relationship: bounded-context
    digest: sha256:e67ca425db05143665cd641e80d70c783a4df3bdfd4b90b056058f0a6c40af25
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "Tasks retains its ownership and operations. The broader meaning of Routine adds no task action."
  - id: UC-TASKS-RENAME-TASK
    cause: BC-TASKS
    relationship: bounded-context
    digest: sha256:3256ba1303ff71c9bbcb9c1654f0f221edfbc9134214565bbe7c64e2fadea32e
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "A task remains an explicit piece of work with the same actions."
  - id: UC-TASKS-RESCHEDULE-TASK
    cause: BC-TASKS
    relationship: bounded-context
    digest: sha256:916912c4f36df9f666f5514b9dc88f1ed121af7603368b01068c442c3752f63e
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "A task remains an explicit piece of work with the same actions."
  - id: UC-TASKS-UNASSIGN-TASK
    cause: BC-TASKS
    relationship: bounded-context
    digest: sha256:291de3c6da21db6a3b4c2dc07ce32764213a20fd5a8b14211dd61088e815c5ed
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "A task remains an explicit piece of work with the same actions."
  - id: TERM-ARCHIVED-LIST
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:3283e585a3a3a503e6af9b70f17f75c99dcc79f5e3a0b7ad58cbaa29bf5ed860
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: TERM-CHECKED-ITEM
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:92b2028e2e875bd9b994751aa25de16c9928b4204734ca2cfe7a77e1ff1bd94b
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: TERM-ITEM-IMPORTANCE
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:e3bbf50c0811e62b653decd8f04508de22754a2f836fd939ffa7cd4fe1ac0de7
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: TERM-ITEM-TEMPORAL-FIELDS
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:15498c7a4246e94ae298569f73d3f6cfa6efdbc366631baae6fe03a5fc8b8578
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: TERM-LIST
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:3972250cf543d9e8e6ea53b2472fb03ba2328475f47ab3202b4e867781b0fd48
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: TERM-LIST-ITEM
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:c6112cdc3c6f6573d978a595cec94145f47269189357e3e50257d39667ca56ee
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: TERM-LIST-KIND
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:2f2700e38b8910125fd9b57d88c64cc3dac9bc863978f52bd2924010052b483e
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: TERM-PROJECTED-LIST-ITEM
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:1d7dee71c8e9ef330968975a9a7b48e15b547f1b823286d462ab6b5ed059078f
    cause-digest: sha256:dc096811681ea61794a01388ad14acb100f909d67da128b9817ffdd8be07c274
    reason: "List ownership and item scheduling stay the same. Only the comparison with a Plan changes."
  - id: TERM-ROUTINE-SCOPE
    cause: BC-TASKS
    relationship: defined-in
    digest: sha256:11b499384d7b2303688eeae1346b8a8e24aea683853b3ef0652431c11a73bf4a
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "Tasks retains its ownership and operations. The broader meaning of Routine adds no task action."
  - id: TERM-TASK-ASSIGNEE
    cause: BC-TASKS
    relationship: defined-in
    digest: sha256:328950839699916bd8bfdef05542dd8ee7176d0a432ae6bbb09c35a5c2929b36
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "Tasks retains its ownership and operations. The broader meaning of Routine adds no task action."
  - id: TERM-TASK-STATUS
    cause: BC-TASKS
    relationship: defined-in
    digest: sha256:b475aed3fb5dfbad995fd2267193ca4ca6c14d746d422064d2ca48a7f8cab6d7
    cause-digest: sha256:7190f6ed7a217295915e8eab0810e4ac2b45692b29b55e8dac8dadbdf714c917
    reason: "Tasks retains its ownership and operations. The broader meaning of Routine adds no task action."
  - id: FR-QUIET-HOURS
    cause: BR-QUIET-HOURS
    relationship: derived-from
    digest: sha256:f066713b613f29fb31f43a258d23dc894f7bf6cfe96135088d6e975013df702c
    cause-digest: sha256:c84ba8953ecd077aad62cced491f92c3a585bef785bd0c138489b4f2cf7bc3a6
    reason: "The household setting, waiting rules and one-off exceptions still apply."
  - id: FR-STANDING-PERMISSIONS
    cause: BR-STANDING-PERMISSION
    relationship: derived-from
    digest: sha256:bd6b4df1925a48c8ed7f74a08f7b7798afa37bf16c782935ce6b5b16429d06e4
    cause-digest: sha256:036a383ecfa238311e499d679ba97123b248c12a6243663e2fde040541d8333c
    reason: "The permission process and Undo stay the same. Only the repeated Plan example goes away."
  - id: FR-TELEGRAM-PUBLICATION
    cause: BR-TELEGRAM-DELIVERY
    relationship: derived-from
    digest: sha256:bc757f6fdf8ffe5ba15a383e654c3740511dd4485b5640fffbf61c9d244fb1e1
    cause-digest: sha256:feeb3dfe68814badca8f6c90e6ef74a3c48e8b941f20b49d7ab4f2bfb62d143c
    reason: "Only the reminder exception expands. Other sends retain their retry limits and uncertainty handling."
  - id: FR-TELEGRAM-REPLY
    cause: BR-TELEGRAM-DELIVERY
    relationship: derived-from
    digest: sha256:a59f04e78897e4067fff351849bdd61f9d3cc99969957d72ef613d5e60624799
    cause-digest: sha256:feeb3dfe68814badca8f6c90e6ef74a3c48e8b941f20b49d7ab4f2bfb62d143c
    reason: "Only the reminder exception expands. Other sends retain their retry limits and uncertainty handling."
  - id: FR-AGENDA-EXTERNAL-ENTRY-PRESENTATION
    cause: UC-AGENDA-INSPECT-ENTRY
    relationship: derived-from
    digest: sha256:007078bbe84f23b70f3937b7642d11f84ce881127f76b10651ff7ecd18c174d6
    cause-digest: sha256:45587d41a4c71608deb26948d3ed59e6397c35f6a665760d729988d5866fc0e4
    reason: "The same detail opens in place. The Plan no longer lists recurrence."
  - id: FR-AGENDA-INSPECT-ENTRY
    cause: UC-AGENDA-INSPECT-ENTRY
    relationship: derived-from
    digest: sha256:7ceb40a9ad20a73f0e2360115bb75194c92925ac953784b97fb37184f26354c0
    cause-digest: sha256:45587d41a4c71608deb26948d3ed59e6397c35f6a665760d729988d5866fc0e4
    reason: "The same detail opens in place. The Plan no longer lists recurrence."
  - id: FR-WEB-CONTEXTUAL-DETAIL-PATTERNS
    cause: UC-AGENDA-INSPECT-ENTRY
    relationship: derived-from
    digest: sha256:8a18a02f1f2de3a9e405887440bd12a45ed9a2c87c96857f79ab3f6b89a3a83f
    cause-digest: sha256:45587d41a4c71608deb26948d3ed59e6397c35f6a665760d729988d5866fc0e4
    reason: "The same detail opens in place. The Plan no longer lists recurrence."
  - id: FR-TASKS-ROUTINE-END-TIME-AREA
    cause: UC-TASKS-CREATE-ROUTINE
    relationship: derived-from
    digest: sha256:d61b73bafef44c53c07abd016fb6f0677eb296588e46a3dbc3c484f031a36922
    cause-digest: sha256:0265f9b1db54d8f457ab2d49ce195d3f52b810bafd178bc53c467ddd702b5626
    reason: "The two new choices are optional. The existing required fields, validation and initial state still apply."
  - id: FR-TASKS-RESUME-ROUTINE
    cause: UC-TASKS-RESUME-ROUTINE
    relationship: derived-from
    digest: sha256:ca14a5d469152463f35cf906cc9e4e84cd6f987682c54d4710f5c30744e29052
    cause-digest: sha256:8d0490a56c7fae9412898471064275c7f58c754e1eb5ad3f383323a4cc8e751c
    reason: "Resuming still restores the active state without replaying paused days."
  - id: FR-TASKS-ROUTINE-END-TIME-AREA
    cause: UC-TASKS-UPDATE-ROUTINE
    relationship: derived-from
    digest: sha256:d61b73bafef44c53c07abd016fb6f0677eb296588e46a3dbc3c484f031a36922
    cause-digest: sha256:b32da407ea54be2587010e41b165a2879c5cafc4d6f535ce7bdbf31d69b340d1
    reason: "The usual edit keeps the routine identity, history and existing time and Area checks."
  - id: FR-TELEGRAM-PUBLICATION
    cause: UC-TELEGRAM-CONFIGURE-JOB
    relationship: derived-from
    digest: sha256:bc757f6fdf8ffe5ba15a383e654c3740511dd4485b5640fffbf61c9d244fb1e1
    cause-digest: sha256:758b5259b1d69c08cc19007d6eb5c0c361577055995856449650c23e47225d03
    reason: "The daily summary reads the same shared Agenda with the same authority and schedule."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: BR-CALENDAR-WHO-PLANS-FOR-WHOM
    relationship: governed-by
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:b83e6c71a889b29c0d2db4f78a5fc3ba0aee5307220cc7fc756c2f985ca830b9
    reason: "The same people may act on a single Plan. The removed exception only covered repeated Plans."
  - id: UC-TELEGRAM-GIVE-NOTICE
    cause: BR-QUIET-HOURS
    relationship: governed-by
    digest: sha256:9b4d65d1b25f3251fcb7951785090609f663955c1bd2f9d2fec2a5e76b518d13
    cause-digest: sha256:c84ba8953ecd077aad62cced491f92c3a585bef785bd0c138489b4f2cf7bc3a6
    reason: "The household setting, waiting rules and one-off exceptions still apply."
  - id: UC-GIVE-STANDING-PERMISSION
    cause: BR-STANDING-PERMISSION
    relationship: governed-by
    digest: sha256:1b3c80a501219f0a43869fa5a67762856dd9d33037d12ad6f3a49c396704590a
    cause-digest: sha256:036a383ecfa238311e499d679ba97123b248c12a6243663e2fde040541d8333c
    reason: "The permission process and Undo stay the same. Only the repeated Plan example goes away."
  - id: UC-TELEGRAM-ASK
    cause: BR-TELEGRAM-DELIVERY
    relationship: governed-by
    digest: sha256:d735e36ebda59a1cd79dd19ec11c236746b6ed1c56c208047b858b7d7902f44b
    cause-digest: sha256:feeb3dfe68814badca8f6c90e6ef74a3c48e8b941f20b49d7ab4f2bfb62d143c
    reason: "Only the reminder exception expands. Other sends retain their retry limits and uncertainty handling."
  - id: UC-TELEGRAM-IMPORT-DOCUMENT
    cause: BR-TELEGRAM-DELIVERY
    relationship: governed-by
    digest: sha256:1b87a67550acb7156dca62908a38b7af727437eddcde1a0d85876ad986c4f4e0
    cause-digest: sha256:feeb3dfe68814badca8f6c90e6ef74a3c48e8b941f20b49d7ab4f2bfb62d143c
    reason: "Only the reminder exception expands. Other sends retain their retry limits and uncertainty handling."
  - id: UC-TELEGRAM-PUBLISH
    cause: BR-TELEGRAM-DELIVERY
    relationship: governed-by
    digest: sha256:aa360614e29c6b9dea2fda727e7c1e84fbe0d1266fa115cd0c40e51d85929936
    cause-digest: sha256:feeb3dfe68814badca8f6c90e6ef74a3c48e8b941f20b49d7ab4f2bfb62d143c
    reason: "Only the reminder exception expands. Other sends retain their retry limits and uncertainty handling."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: BR-TELEGRAM-DELIVERY
    relationship: governed-by
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:feeb3dfe68814badca8f6c90e6ef74a3c48e8b941f20b49d7ab4f2bfb62d143c
    reason: "Only the reminder exception expands. Other sends retain their retry limits and uncertainty handling."
  - id: SB-CALENDAR-CHILD-OWN-PLANS
    cause: BR-CALENDAR-WHO-PLANS-FOR-WHOM
    relationship: illustrates
    digest: sha256:5a95723960f0c0a1e0d77f1e125a5c350d95449ae96698805f2fb1647c28b07f
    cause-digest: sha256:b83e6c71a889b29c0d2db4f78a5fc3ba0aee5307220cc7fc756c2f985ca830b9
    reason: "The same people may act on a single Plan. The removed exception only covered repeated Plans."
  - id: SB-CALENDAR-CHILD-READS-OTHER-PLANS
    cause: BR-CALENDAR-WHO-PLANS-FOR-WHOM
    relationship: illustrates
    digest: sha256:f2d188a4a8d1b99d3dc67fb4dc40f1062765661a0851c460b91d39b2133eb11a
    cause-digest: sha256:b83e6c71a889b29c0d2db4f78a5fc3ba0aee5307220cc7fc756c2f985ca830b9
    reason: "The same people may act on a single Plan. The removed exception only covered repeated Plans."
  - id: SB-CHILD-CANNOT-CANCEL-PARENTS-PLAN
    cause: BR-CALENDAR-WHO-PLANS-FOR-WHOM
    relationship: illustrates
    digest: sha256:7329a00460bb9ae475fde7780c1a3ef0537e5fe9a9f197ea369985823d033c83
    cause-digest: sha256:b83e6c71a889b29c0d2db4f78a5fc3ba0aee5307220cc7fc756c2f985ca830b9
    reason: "The same people may act on a single Plan. The removed exception only covered repeated Plans."
  - id: SB-PLAN-FOR-SOMEONE-ELSE
    cause: BR-CALENDAR-WHO-PLANS-FOR-WHOM
    relationship: illustrates
    digest: sha256:69f6aac9314789627339cdf7efc90bef8c44f7e3399f3860b3636974c06a6f73
    cause-digest: sha256:b83e6c71a889b29c0d2db4f78a5fc3ba0aee5307220cc7fc756c2f985ca830b9
    reason: "The same people may act on a single Plan. The removed exception only covered repeated Plans."
  - id: SB-QUIET-HOURS-EXCEPTION
    cause: BR-QUIET-HOURS
    relationship: illustrates
    digest: sha256:0933383aac109eb5d634d3650c566bd4ddbb9967a568d24dec415d3c6e7d4d09
    cause-digest: sha256:c84ba8953ecd077aad62cced491f92c3a585bef785bd0c138489b4f2cf7bc3a6
    reason: "The household setting, waiting rules and one-off exceptions still apply."
  - id: SB-REMINDER-PUBLISHED
    cause: BR-REMINDER-DELIVERY
    relationship: illustrates
    digest: sha256:9432ad8e81eb7354667a847b1e7da573c1dddb16480af5a8ea2170bd0c1e34f1
    cause-digest: sha256:5ea044584445f662d57bdb1f868e6be34854dd7bcef7a3a71ea95f54a1f5a9ee
    reason: "The verified family group and delivery of a Plan reminder stay the same."
  - id: SB-TASKS-AGENDA-SHOWS-ROUTINE-OCCURRENCE
    cause: BR-TASKS-ROUTINES-PROJECTED
    relationship: illustrates
    digest: sha256:8f906c3cd815100e77ad9e58b7644e040d6a56fb5a90e044e9d10374723ffe57
    cause-digest: sha256:5206eec8f3666c8d97fca6bf1c3632be3d00df52fa6a8f9f3c73cfa5cc70671a
    reason: "An active routine without exceptions still appears on each matching day."
  - id: SB-TASKS-CREATE-WEEKLY-ROUTINE
    cause: BR-TASKS-ROUTINES-PROJECTED
    relationship: illustrates
    digest: sha256:65a8de7739f2b91097d53b213361c6abbff255bd889a5635014f0428d5ff9125
    cause-digest: sha256:5206eec8f3666c8d97fca6bf1c3632be3d00df52fa6a8f9f3c73cfa5cc70671a
    reason: "An active routine without exceptions still appears on each matching day."
  - id: SB-TELEGRAM-UNCERTAIN-DELIVERY
    cause: BR-TELEGRAM-DELIVERY
    relationship: illustrates
    digest: sha256:84c3ca12b313cfc67e23dd63e33d522081ed978912eddd554545bfa2fd8fb183
    cause-digest: sha256:feeb3dfe68814badca8f6c90e6ef74a3c48e8b941f20b49d7ab4f2bfb62d143c
    reason: "Only the reminder exception expands. Other sends retain their retry limits and uncertainty handling."
  - id: SB-AGENDA-ENTRY-OPENS-IN-PLACE
    cause: UC-AGENDA-INSPECT-ENTRY
    relationship: illustrates
    digest: sha256:687e77459f6cb06a2fbbf3207cd3bfeb4eaf3a4b2a75375ecad82f0203e46f74
    cause-digest: sha256:45587d41a4c71608deb26948d3ed59e6397c35f6a665760d729988d5866fc0e4
    reason: "The same detail opens in place. The Plan no longer lists recurrence."
  - id: SB-AGENDA-IMPORTED-ENTRY-SAYS-ITS-SOURCE
    cause: UC-AGENDA-INSPECT-ENTRY
    relationship: illustrates
    digest: sha256:f44dafa907b152e1bceec29549c2b8d9219cc31502cdb45b3c09d9ea6b973a08
    cause-digest: sha256:45587d41a4c71608deb26948d3ed59e6397c35f6a665760d729988d5866fc0e4
    reason: "The same detail opens in place. The Plan no longer lists recurrence."
  - id: SB-AGENDA-MEMBER-LIST-ITEMS-READ-ONLY
    cause: UC-AGENDA-INSPECT-ENTRY
    relationship: illustrates
    digest: sha256:8231ad3d04776f037c212779854491d81a971d0eca1fd320e617a373d65c93df
    cause-digest: sha256:45587d41a4c71608deb26948d3ed59e6397c35f6a665760d729988d5866fc0e4
    reason: "The same detail opens in place. The Plan no longer lists recurrence."
  - id: SB-TASKS-CREATE-WEEKLY-ROUTINE
    cause: UC-TASKS-CREATE-ROUTINE
    relationship: illustrates
    digest: sha256:65a8de7739f2b91097d53b213361c6abbff255bd889a5635014f0428d5ff9125
    cause-digest: sha256:0265f9b1db54d8f457ab2d49ce195d3f52b810bafd178bc53c467ddd702b5626
    reason: "The two new choices are optional. The existing required fields, validation and initial state still apply."
  - id: SB-TASKS-FOREIGN-AREA-REJECTED
    cause: UC-TASKS-CREATE-ROUTINE
    relationship: illustrates
    digest: sha256:f59d69f19dacc40941162021101448a6d2c15f03d186b3408afa8631e06d3628
    cause-digest: sha256:0265f9b1db54d8f457ab2d49ce195d3f52b810bafd178bc53c467ddd702b5626
    reason: "The two new choices are optional. The existing required fields, validation and initial state still apply."
  - id: SB-TASKS-ROUTINE-ASKS-ABOUT-SHORT-MONTHS
    cause: UC-TASKS-CREATE-ROUTINE
    relationship: illustrates
    digest: sha256:5e03d9cb7f0cdd6e2855266c04debe02f196d9081db3aafcbb13ba3208a30a64
    cause-digest: sha256:0265f9b1db54d8f457ab2d49ce195d3f52b810bafd178bc53c467ddd702b5626
    reason: "The two new choices are optional. The existing required fields, validation and initial state still apply."
  - id: SB-TASKS-ROUTINE-END-TIME-REJECTED
    cause: UC-TASKS-CREATE-ROUTINE
    relationship: illustrates
    digest: sha256:3234724cf030c4514982ef5a940abc36854ab0782c7ea431da68948e0a6ea884
    cause-digest: sha256:0265f9b1db54d8f457ab2d49ce195d3f52b810bafd178bc53c467ddd702b5626
    reason: "The two new choices are optional. The existing required fields, validation and initial state still apply."
  - id: SB-TASKS-ROUTINE-INVALID-RECURRENCE-REJECTED
    cause: UC-TASKS-CREATE-ROUTINE
    relationship: illustrates
    digest: sha256:1aed84198c977170f9713d462020534a7bf93731f9221a08201e0261990b5bce
    cause-digest: sha256:0265f9b1db54d8f457ab2d49ce195d3f52b810bafd178bc53c467ddd702b5626
    reason: "The two new choices are optional. The existing required fields, validation and initial state still apply."
  - id: SB-TASKS-ROUTINE-LAST-DAY-OF-MONTH
    cause: UC-TASKS-CREATE-ROUTINE
    relationship: illustrates
    digest: sha256:3ed72781ab94f81b20d76ebc1aa03197f44074deb1c344e0a72981826c21615a
    cause-digest: sha256:0265f9b1db54d8f457ab2d49ce195d3f52b810bafd178bc53c467ddd702b5626
    reason: "The two new choices are optional. The existing required fields, validation and initial state still apply."
  - id: SB-TASKS-ROUTINE-NOT-BEFORE-CREATION
    cause: UC-TASKS-CREATE-ROUTINE
    relationship: illustrates
    digest: sha256:3ff5950a206e7958fcee116f4d81d16ac969c94930dba5b6de9065df6ab38546
    cause-digest: sha256:0265f9b1db54d8f457ab2d49ce195d3f52b810bafd178bc53c467ddd702b5626
    reason: "The two new choices are optional. The existing required fields, validation and initial state still apply."
  - id: SB-TASKS-ROUTINE-PEOPLE-SCOPE-NEEDS-TARGETS
    cause: UC-TASKS-CREATE-ROUTINE
    relationship: illustrates
    digest: sha256:36e2317bdc8e4bfe2037c5761ce3b7f245ff5b4eaef5e2ee2534e2f81b083aa5
    cause-digest: sha256:0265f9b1db54d8f457ab2d49ce195d3f52b810bafd178bc53c467ddd702b5626
    reason: "The two new choices are optional. The existing required fields, validation and initial state still apply."
  - id: SB-TASKS-ROUTINE-SHORT-MONTH-SKIPPED
    cause: UC-TASKS-CREATE-ROUTINE
    relationship: illustrates
    digest: sha256:38233fd836251338da14e647c83aceb80bc2b17fe3ab61487992383708948fb4
    cause-digest: sha256:0265f9b1db54d8f457ab2d49ce195d3f52b810bafd178bc53c467ddd702b5626
    reason: "The two new choices are optional. The existing required fields, validation and initial state still apply."
  - id: SB-TASKS-ROUTINE-TIME-SPAN-AND-AREA
    cause: UC-TASKS-CREATE-ROUTINE
    relationship: illustrates
    digest: sha256:ca5b06b0fb371d0d085872e6484c9473175a8e24dcf4dc210da056901de7baf5
    cause-digest: sha256:0265f9b1db54d8f457ab2d49ce195d3f52b810bafd178bc53c467ddd702b5626
    reason: "The two new choices are optional. The existing required fields, validation and initial state still apply."
  - id: SB-TASKS-RESUME-ACTIVE-REJECTED
    cause: UC-TASKS-RESUME-ROUTINE
    relationship: illustrates
    digest: sha256:1d800781e760a2aa51115b8d6e6df0e4f552c2a2736b7275b21c4b474575bfba
    cause-digest: sha256:8d0490a56c7fae9412898471064275c7f58c754e1eb5ad3f383323a4cc8e751c
    reason: "Resuming still restores the active state without replaying paused days."
  - id: SB-TASKS-RESUME-ROUTINE
    cause: UC-TASKS-RESUME-ROUTINE
    relationship: illustrates
    digest: sha256:d599e1ba868b9f3e6ff952ddfab86373427a3f256dfcf2f832a85de2d543903e
    cause-digest: sha256:8d0490a56c7fae9412898471064275c7f58c754e1eb5ad3f383323a4cc8e751c
    reason: "Resuming still restores the active state without replaying paused days."
  - id: SB-TASKS-AGENDA-HIDES-PAUSED-ROUTINE
    cause: UC-TASKS-SEE-WORK-IN-AGENDA
    relationship: illustrates
    digest: sha256:4ed39d227d297aa35758b20d17a7e98b67baaba8868678eb2ed1354a11df16c1
    cause-digest: sha256:4aa89596c0b3c3a8f014d5fc7e03b4869e41aaa0c11520a40c4a9f2703a59fa4
    reason: "The view still shows due tasks and scheduled occurrences, and hides paused routines."
  - id: SB-TASKS-AGENDA-KEEPS-COMPLETED-TASK
    cause: UC-TASKS-SEE-WORK-IN-AGENDA
    relationship: illustrates
    digest: sha256:25685bd55360d6ee4f2b5a4a97e78f4d08eadb8bfed46812c5b8ee7755bf75c5
    cause-digest: sha256:4aa89596c0b3c3a8f014d5fc7e03b4869e41aaa0c11520a40c4a9f2703a59fa4
    reason: "The view still shows due tasks and scheduled occurrences, and hides paused routines."
  - id: SB-TASKS-AGENDA-SHOWS-DUE-TASK
    cause: UC-TASKS-SEE-WORK-IN-AGENDA
    relationship: illustrates
    digest: sha256:df5be20d603c04e9d6e88b7ce37b20301bae1f7aeda2bad1dd9203424f5d845b
    cause-digest: sha256:4aa89596c0b3c3a8f014d5fc7e03b4869e41aaa0c11520a40c4a9f2703a59fa4
    reason: "The view still shows due tasks and scheduled occurrences, and hides paused routines."
  - id: SB-TASKS-AGENDA-SHOWS-ROUTINE-OCCURRENCE
    cause: UC-TASKS-SEE-WORK-IN-AGENDA
    relationship: illustrates
    digest: sha256:8f906c3cd815100e77ad9e58b7644e040d6a56fb5a90e044e9d10374723ffe57
    cause-digest: sha256:4aa89596c0b3c3a8f014d5fc7e03b4869e41aaa0c11520a40c4a9f2703a59fa4
    reason: "The view still shows due tasks and scheduled occurrences, and hides paused routines."
  - id: SB-TASKS-DUE-AT-A-TIME
    cause: UC-TASKS-SEE-WORK-IN-AGENDA
    relationship: illustrates
    digest: sha256:bc859c43d6f2cd20bfd83d4547ae83ac5fc71e6fb8127d3ff3f780b27d6ee9f2
    cause-digest: sha256:4aa89596c0b3c3a8f014d5fc7e03b4869e41aaa0c11520a40c4a9f2703a59fa4
    reason: "The view still shows due tasks and scheduled occurrences, and hides paused routines."
  - id: SB-TASKS-ROUTINE-CHANGE-FROM-ITS-DAY
    cause: UC-TASKS-UPDATE-ROUTINE
    relationship: illustrates
    digest: sha256:6ced8368b055b7bfc6652d1fe053b256bf516dff92eb1e1560576d68d21b82b8
    cause-digest: sha256:b32da407ea54be2587010e41b165a2879c5cafc4d6f535ce7bdbf31d69b340d1
    reason: "The usual edit keeps the routine identity, history and existing time and Area checks."
  - id: SB-TASKS-UPDATE-ROUTINE
    cause: UC-TASKS-UPDATE-ROUTINE
    relationship: illustrates
    digest: sha256:21edeb0c219f76d65f74dfa7228a1c6b75e5c4e70b091947c573a0f3fa0172ca
    cause-digest: sha256:b32da407ea54be2587010e41b165a2879c5cafc4d6f535ce7bdbf31d69b340d1
    reason: "The usual edit keeps the routine identity, history and existing time and Area checks."
  - id: SB-TELEGRAM-ONE-DECISION
    cause: UC-TELEGRAM-CONFIGURE-JOB
    relationship: illustrates
    digest: sha256:52b6019009079a44db1273ff902cc99116764426f3a5bc38005785dcf7461b53
    cause-digest: sha256:758b5259b1d69c08cc19007d6eb5c0c361577055995856449650c23e47225d03
    reason: "The daily summary reads the same shared Agenda with the same authority and schedule."
  - id: SB-REMINDER-PUBLISHED
    cause: UC-TELEGRAM-REMIND
    relationship: illustrates
    digest: sha256:9432ad8e81eb7354667a847b1e7da573c1dddb16480af5a8ea2170bd0c1e34f1
    cause-digest: sha256:642132619dfc7edbf78cdb2760c18792f3fed72dbff1ac7d5affcbeab3e8af44
    reason: "A Plan reminder still reaches the verified group once. The same disclosure limits apply to routines."
  - id: JRN-PRODUCT-WHAT-MATTERS-TODAY
    cause: UC-AGENDA-INSPECT-ENTRY
    relationship: steps[].use-case
    digest: sha256:0141c11a6de8436467e7c0007acec5cd3b70927d7eae149b31b82f7cb685ad7f
    cause-digest: sha256:45587d41a4c71608deb26948d3ed59e6397c35f6a665760d729988d5866fc0e4
    reason: "The same detail opens in place. The Plan no longer lists recurrence."
  - id: JRN-PRODUCT-ONBOARD-HOUSEHOLD
    cause: UC-TASKS-CREATE-ROUTINE
    relationship: steps[].use-case
    digest: sha256:f21d920d853e8f4ef84be73c179bc7bb861424fc0df11e49181e4c70461a1da0
    cause-digest: sha256:0265f9b1db54d8f457ab2d49ce195d3f52b810bafd178bc53c467ddd702b5626
    reason: "The two new choices are optional. The existing required fields, validation and initial state still apply."
  - id: LC-PLAN
    cause: TERM-PLAN
    relationship: subject
    digest: sha256:72e5a3e4ad583d8faad55297332c8fc0fcfe7a9b5455d92d183573340ae8f586
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: LC-ROUTINE
    cause: TERM-ROUTINE
    relationship: subject
    digest: sha256:541ee42267ff58eb2c4a27d0189c4108c12607c65eb5e8fce4ddd0fba0efc9ac
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: LC-TASK
    cause: TERM-TASK
    relationship: subject
    digest: sha256:06808e1becbd5246d9fb4c42fcdc4c2e837f292c73834d05b883a9b270ee0de7
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: LC-ROUTINE
    cause: UC-TASKS-RESUME-ROUTINE
    relationship: transitions[].realized-by
    digest: sha256:541ee42267ff58eb2c4a27d0189c4108c12607c65eb5e8fce4ddd0fba0efc9ac
    cause-digest: sha256:8d0490a56c7fae9412898471064275c7f58c754e1eb5ad3f383323a4cc8e751c
    reason: "Resuming still restores the active state without replaying paused days."
  - id: BR-LISTS-REPEAT-DAYS
    cause: TERM-ITEM-REPEAT-RULE
    relationship: uses-terms
    digest: sha256:1902350a048d96049e57290a06a0e14dcfd9cc6aa48b68991e1f4f35ba667f97
    cause-digest: sha256:d23deacc18c1a4a82d80b822cdcfa38d1fa2f58f0d0f3134d714c1cdb7eb3ad4
    reason: "The list item still repeats independently of Calendar. Only the comparison with a Plan changes."
  - id: BR-LISTS-TEMPORAL-FIELDS-INDEPENDENT
    cause: TERM-ITEM-REPEAT-RULE
    relationship: uses-terms
    digest: sha256:88fa4dda19ba3d6cd4e9e92b1d43d08fb0d96717d76e1428747adf70df3e55bb
    cause-digest: sha256:d23deacc18c1a4a82d80b822cdcfa38d1fa2f58f0d0f3134d714c1cdb7eb3ad4
    reason: "The list item still repeats independently of Calendar. Only the comparison with a Plan changes."
  - id: FR-LISTS-SET-ITEM-TIMING
    cause: TERM-ITEM-REPEAT-RULE
    relationship: uses-terms
    digest: sha256:bfff3a484102a3732a4e53c5ba5f59903b3812be250c68d9feccc7dd4de78659
    cause-digest: sha256:d23deacc18c1a4a82d80b822cdcfa38d1fa2f58f0d0f3134d714c1cdb7eb3ad4
    reason: "The list item still repeats independently of Calendar. Only the comparison with a Plan changes."
  - id: SB-LISTS-CLEAR-DUE-DATE-KEEPS-REPEAT
    cause: TERM-ITEM-REPEAT-RULE
    relationship: uses-terms
    digest: sha256:2e7957683b02f0baf99f18ea48ad91eb4ae571fb3d7d7e695b698d8fb844db08
    cause-digest: sha256:d23deacc18c1a4a82d80b822cdcfa38d1fa2f58f0d0f3134d714c1cdb7eb3ad4
    reason: "The list item still repeats independently of Calendar. Only the comparison with a Plan changes."
  - id: SB-LISTS-REPEAT-ASKS-SHORT-MONTH
    cause: TERM-ITEM-REPEAT-RULE
    relationship: uses-terms
    digest: sha256:0fda72fd6756c5d70bb95d80e83aa7f0377bee55029126ec77e36cfd16230aa6
    cause-digest: sha256:d23deacc18c1a4a82d80b822cdcfa38d1fa2f58f0d0f3134d714c1cdb7eb3ad4
    reason: "The list item still repeats independently of Calendar. Only the comparison with a Plan changes."
  - id: SB-LISTS-REPEAT-MONTHLY
    cause: TERM-ITEM-REPEAT-RULE
    relationship: uses-terms
    digest: sha256:3733edfafffcc892426737001c50aef6cc7c44dd0f254090ac5746c56ce4167c
    cause-digest: sha256:d23deacc18c1a4a82d80b822cdcfa38d1fa2f58f0d0f3134d714c1cdb7eb3ad4
    reason: "The list item still repeats independently of Calendar. Only the comparison with a Plan changes."
  - id: SB-LISTS-REPEAT-SHORT-MONTH
    cause: TERM-ITEM-REPEAT-RULE
    relationship: uses-terms
    digest: sha256:8a81c5fdd5e42c6564529d06a5c8dc182e437722cc05650957ead6650461a00a
    cause-digest: sha256:d23deacc18c1a4a82d80b822cdcfa38d1fa2f58f0d0f3134d714c1cdb7eb3ad4
    reason: "The list item still repeats independently of Calendar. Only the comparison with a Plan changes."
  - id: SB-LISTS-REPEAT-SKIPS-SHORT-MONTH
    cause: TERM-ITEM-REPEAT-RULE
    relationship: uses-terms
    digest: sha256:a02d22adf842a3046275a9cd189115d487f9a638a2eca3d291b4395071a808e1
    cause-digest: sha256:d23deacc18c1a4a82d80b822cdcfa38d1fa2f58f0d0f3134d714c1cdb7eb3ad4
    reason: "The list item still repeats independently of Calendar. Only the comparison with a Plan changes."
  - id: SB-LISTS-REPEAT-WITHOUT-DUE-DATE
    cause: TERM-ITEM-REPEAT-RULE
    relationship: uses-terms
    digest: sha256:0cb7e511da8c6c084fe985abbd35111e0cb18efd67a5de3b411a658755552330
    cause-digest: sha256:d23deacc18c1a4a82d80b822cdcfa38d1fa2f58f0d0f3134d714c1cdb7eb3ad4
    reason: "The list item still repeats independently of Calendar. Only the comparison with a Plan changes."
  - id: SB-LISTS-REPEAT-YEARLY
    cause: TERM-ITEM-REPEAT-RULE
    relationship: uses-terms
    digest: sha256:9efea4ead9beed325ce06c9c58ddcf3d3d38fa8f14b13b694a2688ca99d8e2dc
    cause-digest: sha256:d23deacc18c1a4a82d80b822cdcfa38d1fa2f58f0d0f3134d714c1cdb7eb3ad4
    reason: "The list item still repeats independently of Calendar. Only the comparison with a Plan changes."
  - id: SB-LISTS-SET-REPEAT-ONLY
    cause: TERM-ITEM-REPEAT-RULE
    relationship: uses-terms
    digest: sha256:8d1cb8d55715a6d35a4d46352756355e8b5382ed26bcdb4e4b1c9ddde9d9fd74
    cause-digest: sha256:d23deacc18c1a4a82d80b822cdcfa38d1fa2f58f0d0f3134d714c1cdb7eb3ad4
    reason: "The list item still repeats independently of Calendar. Only the comparison with a Plan changes."
  - id: TERM-ITEM-TEMPORAL-FIELDS
    cause: TERM-ITEM-REPEAT-RULE
    relationship: uses-terms
    digest: sha256:15498c7a4246e94ae298569f73d3f6cfa6efdbc366631baae6fe03a5fc8b8578
    cause-digest: sha256:d23deacc18c1a4a82d80b822cdcfa38d1fa2f58f0d0f3134d714c1cdb7eb3ad4
    reason: "The list item still repeats independently of Calendar. Only the comparison with a Plan changes."
  - id: UC-LISTS-SCHEDULE-ITEM
    cause: TERM-ITEM-REPEAT-RULE
    relationship: uses-terms
    digest: sha256:5b2e3601d86578a482750ded8406f3b40f0df108251b785d75972f89a27028a9
    cause-digest: sha256:d23deacc18c1a4a82d80b822cdcfa38d1fa2f58f0d0f3134d714c1cdb7eb3ad4
    reason: "The list item still repeats independently of Calendar. Only the comparison with a Plan changes."
  - id: BR-AGENDA-ENTRY-PRIORITY-ORDER
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:01ee179e2c1be8bd924a388eda85bc3ef705c8cad586dd06e93d1858a2e25090
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: BR-AGENDA-MEMBER-SCOPE-PLANS
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:fb1cc45142f9871212ec0c144e92003d0cdeeb427ce92397612c38ca1f2a175a
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: BR-AREAS-ARCHIVED-LEAVES-WORK
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:a27c89d38a0bcdf511c4c7148eb56a4d9bbbc71b4798caa29748cf8a5e49ea66
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: BR-CALENDAR-CANCELLED-PLAN-IS-CLOSED
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:599c500bb2d7c2fe55ab003998aad87f2aa58f667553ba880045ed02a70120a9
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: BR-CALENDAR-EXTERNAL-ENTRIES-NEVER-BECOME-PLANS
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:f538589cc3d3dd54bfc8539b59e38f13f87b49547cf25e651e8ce2906810583e
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: BR-CALENDAR-PLAN-BELONGS-TO-ONE-HOUSEHOLD
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:49a257891acf96132d3b06683a506f5d8bc0967daddbbbcb8e992dd9049d000f
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: BR-CALENDAR-PLAN-END-AFTER-START
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:6d0419337b4972f996926be897f47ef476618d4c0625aeb2b329502d5b6371ad
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: BR-CALENDAR-PLAN-REQUIRES-TITLE-AND-START
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:285002bc7e1031cb3d8357f5d6c9a63ebf2a3d7aae3518884b46eecd846ab03f
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: BR-CALENDAR-REMINDER-BEFORE-START
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:f2d7b2ea5566604e52fc9639e3d7a31efe73cfe682fd21926e8fe19c4e0eed4b
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: BR-CALENDAR-REMINDER-OFFSET-UNIQUE
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:c01cb2c91642c63975eb58fc956c40913bfad385ffea1c0b69b97f8ddd118a1e
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: BR-LISTS-CONTEXT-LINKS-INFORMATIONAL
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:c5d604a88b3d0a26c3005ee116c6145fd451a9fd4e2f1b56f4e48f0c5fdd7f16
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: BR-LISTS-ITEM-IS-NOT-A-TASK
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:3d1bef6b9be254d8683460f8e32fdc7e3dfe406720927975e5ec5dbc646f1faa
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: BR-LISTS-PLAN-LINK-DOES-NOT-PROJECT
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:2bdc7fe6d5bc3727361258ac8d5fd7e22f16d3056002e48b7eaa663a2ff1c150
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: BR-TASKS-TASKS-CREATED-EXPLICITLY
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:c2a305156d0d43401168dae42980d9284c308e1da6eda64cc4682a732fff9095
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: BR-WEB-SETTINGS-STAYS-CONFIGURATION
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:359161ae6d2ae57e66e5f0e4d264593cac97a51760fdf377c0018076b62037f7
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: CON-PRODUCT-NO-MAGIC-AUTOMATION
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:b2f70ae133049977a0b4fbca579a482a53648c8733522c106f17b031fd7d9471
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: CON-PRODUCT-NON-GOALS
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:a192bbe575ba5ee708703220fbc4f25d5bd7f8243475b28880bca3804cc3e2bb
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: CON-PRODUCT-SEPARATE-AXES
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:52907608cc98a5b9cdc0a9ecbf43c840741d24e8661c610c28bc77560295741f
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-AGENDA-ENTRY-TYPES-DISTINGUISHABLE
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:34fcb8400955765eb87f379cb37c5d9eb9f2d3173e4835b7b9d365de7bbd2f06
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-AGENDA-HOUSEHOLD-TIMELINE
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:63d42626b1ae5adb59517418d3f3cf0f0d0092cf9a56602c1922256eafa2917b
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-AGENDA-INSPECT-ENTRY
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:7ceb40a9ad20a73f0e2360115bb75194c92925ac953784b97fb37184f26354c0
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-AGENDA-MEMBER-AGENDA
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:e38a286704259f281f9568b19b7e821dee83a4e2912049819d4fe9fc1fa1baac
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-AGENDA-MEMBER-DAY-TIMELINE
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:468f460da88a922175d20f4719a1b3113414c378413def4086fee8d2ef981f2b
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-AREAS-CREATE-WORK-FROM-AREA
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:c2fc6bd61ede49f389aa6a3d4b5eee7587922fa081719b43de7e31779e74ae5f
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-AREAS-CROSS-CONTEXT-REFERENCE
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:79a713f51c250ee739e56168e25abf38566aa204af08f745fc6136c511c7d1a1
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-AREAS-LINKED-WORK
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:a956ecea89cd24f89b20b92f8380f819a1c7d8a83930853987ab0b4233474a2c
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-CALENDAR-CANCEL-PLAN
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:be1a28b52c9c35a75cc92bf37c867625573d7f6e8e27885289fbfde820e90e20
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-CALENDAR-EDIT-PLAN-DETAILS
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:79294d27d4ef3ed671022c38aa8da69e015ae748e1fbaf4e10f7552960e3a254
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-CALENDAR-MANAGE-PLAN-PARTICIPANTS
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:3686bc1700e62a6e65e586b4e68f2b12b74b583fa0cf87ffa64baef414fa15a7
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-CALENDAR-MANAGE-PLAN-REMINDERS
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:c481f625ef86504a6e8227fa0f684b7473cea47971ebf601e43bf89bc96fe90a
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-CALENDAR-RESCHEDULE-PLAN
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:b18ae7b58c14ec1aaef8b9ac808537fb6e28695e0b2448b834b2c5f74d18e5ed
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-CALENDAR-SCHEDULE-PLAN
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:a6dd65e5c529e0188fa8192a295597ce003d7238b27a5430d4751fdbbc618e41
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-CALENDAR-SERVE-SUBSCRIPTION-FEED
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:31fec4683506c48e449bfcfa68a3a9200aa532a78026cf3b5e4bf0bce6d878cb
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-LISTS-CREATE-LIST
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:25c9cc803d305300a243539bd99da341cbda24a290f61af4894dbd02f91b0e6d
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-LISTS-PLAN-LIST-CUE
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:206adffe5c4190a441fd78734262ee179c6b67e9590700bc5e126845f63d3341
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-LISTS-UPDATE-LIST
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:a5698e5ecdb6992e2c43258f224916174fd099cca0c59f6ba559391ca3d9901f
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-WEB-CONFIRM-DISCONNECT
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:1cbeb290a7623298a0504c813901a94e5f7e4d678de0dd33b13e9b659f85d640
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: FR-WEB-LOCAL-CAPTURE
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:e859e8e8e458c11a0675afe3b1fee41563e0dc16781b088a249e4cd7c6c0d814
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: QR-PRODUCT-CAPTURE-EASIER-THAN-REMEMBERING
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:8481194f2c3fb06e4c6d24ab85b116e0f6f08200e1ece492593e2eb554a4e8ac
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: SB-AGENDA-ADD-FROM-WEEK
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:041fdae234d76cd0283380ffca852b5033c5e843c1f6f7314223940194a87df8
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-AGENDA-ADD-IN-CONTEXT
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:f70ce6ddc170e81fa5bbe724013eddc0c1284227c8c1ad3fa293b66166b7a7b0
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-AGENDA-ENTRIES-IN-ORDER
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:f5b71d951fb26bd3c3d7ead2ee91dd4986f150dc927f708cd2fb36a8aa72b0ed
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-AGENDA-ENTRY-OPENS-IN-PLACE
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:687e77459f6cb06a2fbbf3207cd3bfeb4eaf3a4b2a75375ecad82f0203e46f74
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-AGENDA-HOUSEHOLD-ALL-SOURCES
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:6cc0744da108b831d0721c583bd408eed23fe39d4c6c4a62496104e98de52b5c
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-AGENDA-MEMBER-HOUSEHOLD-PLAN-WITHOUT-PARTICIPANTS
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:d8d590d90b5ca72952ef0cb73e71e4fe022c50e4fe547cf21da0150a1eb8af53
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-AGENDA-PERSON-DAY-IS-A-TIMELINE
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:04a0b38ffaf4f929029e92a7f47ab9c679a4d7e998f962dda7c374abc858fc41
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-AREAS-ARCHIVED-LEAVES-WORK
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:a9ef3e3bf9b83ad64a03e2978cb622fd3b270b66e3b642dab1735effe4392fa9
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-AREAS-FOREIGN-AREA-REJECTED
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:a5f7b8fe2aaab127e1ecccf6dd48055d259b3b763cea3f96d8f6a6ebb5813dc3
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-ADD-DUPLICATE-PARTICIPANT
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:8ad0a40cc4e8ad521329be5954b5696702164334e147e779cd5752fd763853b8
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-ADD-DUPLICATE-REMINDER
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:1e83384c59bdbda6e89b7fb867f28adddd29c565ccb56a86c5a19cac60dca966
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-ADD-PARTICIPANT
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:a668d057a0cb15861bdc29a2db948b80df094f9f7bbc8010400f3915b0c345c8
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-ADD-PARTICIPANT-CANCELLED-PLAN
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:4e66bc1d19ad6bac18675f3040358a5ec3f40f98b2ea8e6722c8d577246fd668
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-ADD-REMINDER
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:7187bfa5569469aa3d110d79fe757c79208bf6e767fd32ebf87f451e0049acec
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-CANCEL-CANCELLED-PLAN
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:cfff3ff5d8a8c573a7aac5c289fb4862225f35f4c6fafa2c848502b3102d843d
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-CANCEL-PLAN
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:0f3fcb8c9fb6afd6778ae7e62177eb35fe720a75e558228cfc880f6fd76a2bf3
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-CHANGE-REMINDER-CANCELLED-PLAN
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:3b9d7c2f3a373f14dd6da506e39a66eaec8d42465de25c38d8cfd13b0c7ea15d
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-CHILD-OWN-PLANS
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:5a95723960f0c0a1e0d77f1e125a5c350d95449ae96698805f2fb1647c28b07f
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-CHILD-READS-OTHER-PLANS
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:f2d188a4a8d1b99d3dc67fb4dc40f1062765661a0851c460b91d39b2133eb11a
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-CONNECT-OUTLOOK
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:ccc495aab7a5f152ae5cd027a6c82491bfe64c0d8ad8e0938ffd10aff893d732
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-DATED-NOTE
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:e66beaf593735703ec86300586180bd782bf2f0d1a4fff41737d60029d70747e
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-EDIT-CANCELLED-PLAN
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:6cdde1dfa95489b97af3edd3eb103e69f5087735d758fd9e1b36e12fee9d3c74
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-EDIT-PLAN-DETAILS
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:fabd6f9518ba30ef445f33eb07637ea9c83f7ccc18a35361636b897e58c1a1a5
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-REMOVE-MISSING-REMINDER
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:a4861167aedb5073221e926ebf2b5460b002219d1f7cec4e44192724e3e5a056
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-REMOVE-NON-PARTICIPANT
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:da3e7d4e873e5e51abbdbfc4453a8a702c33826b63c3ed4502644796d5c9de55
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-REMOVE-PARTICIPANT
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:7a3168aefbee3875be165bdbb01625cc71bd2fd55366fe0053186eb9b50ebdfd
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-REMOVE-REMINDER
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:b0d2e277e6afe0aba8d16fe3fa1a3f1fd663735984ba36053d2c0e7f122d0bf1
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-RESCHEDULE-CANCELLED-PLAN
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:c4da368bf019f8373db923f9f98330546b5dc28614732e33172f4b06113e7b77
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-RESCHEDULE-INVALID-TIMES
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:ae47b032ef0620b656f3e32d49454eddc80e607650c017c97aee51fe1e5106c9
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-RESCHEDULE-PLAN
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:dcf03361cf3257f87fe790a12a4fe120da8dcf9f1a0f4e3ae9db2f9ad124cedf
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-SCHEDULE-ALL-DAY-PLAN
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:1cee6b7ebccd3f4ed7cc6470f0b8a33913bb19d62f0d0e2db427be66331d46b2
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-SCHEDULE-PLAN-END-BEFORE-START
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:aa28c4c106a13ac18df98b31ffbad0634055660ff1d8a7820b22db1a2fef8b20
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-SCHEDULE-PLAN-MINIMUM
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:6eca8e70d013bcaacfa9b6c4c7193fb1ce6c9edc78655c0fe5a856f7306c0a45
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CALENDAR-SCHEDULE-PLAN-UNKNOWN-PARTICIPANT
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:d0285426afc652cf64e1784ea223f40cf3a2e9144e4e0c1b05bbfba892d8fe0f
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-CHILD-CANNOT-CANCEL-PARENTS-PLAN
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:7329a00460bb9ae475fde7780c1a3ef0537e5fe9a9f197ea369985823d033c83
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-FAMILY-ACTION-OVERLAP
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:a18357efdd31fab161b686d037703e3a9ce977a1631bde36cc9a4dc3b01c5ef0
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-FAMILY-PET-JOINS-PLANS
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:4db6a8debec8ab44386f69f8c43d770a437ca2067b22101985ad1267f345a278
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-LISTS-ARCHIVED-PLAN-CUE
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:203338dd0a69880065d39f552d91f8371008d57f01e490974e6c62c86eb409a9
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-LISTS-CLEAR-PLAN-LINK
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:6aad6d7f2b8338dd0fcadda2efe32d87ce19b9e38365b24e13c8b5d7945c74d0
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-LISTS-CREATE-LINKED-TO-PLAN
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:4e14bcad3e1cb911e53dc7975241e0ceab0a6953a1ea11fbfe67b921a2e51450
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-LISTS-DUE-TODAY-IN-AGENDA
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:e6df1ad8bf5fd5a70a423032de6fbd1f91c568ab0251ff5ccf5ce4a23c60726e
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-LISTS-PLAN-SHOWS-LIST-CUE
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:3169ca4492683504ddb7d24d63cfb2413048b80ebfe6b27bc5b66ca7731661dd
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-PLAN-FOR-SOMEONE-ELSE
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:69f6aac9314789627339cdf7efc90bef8c44f7e3399f3860b3636974c06a6f73
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: SB-WEB-CAPTURE-STAYS-LOCAL
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:3f49fc180cfdf0cb39ecdc1d212fa384d384ac176b7bd6bedcf675ac995637b8
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The example concerns a single Plan or its links. It needs no repeating Plan."
  - id: TERM-AGENDA
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:33774c64622b00c9f63f756eb629bc119e67acc557bbc446555a6111cf790976
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: TERM-CALENDAR-SUBSCRIPTION
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:cedc0b1c2b89b20e16f3332e222c5db3aedd6c2ad530cb30a74e665f0ef72c83
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: TERM-EXTERNAL-CALENDAR-ENTRY
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: TERM-HOUSEHOLD-TIMELINE
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:36a5f8f4457d08ce2acd207c69aaba66f247b8fa7b1084d8330850d8af3b0331
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: TERM-LIST
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:3972250cf543d9e8e6ea53b2472fb03ba2328475f47ab3202b4e867781b0fd48
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: TERM-PLAN-PARTICIPANT
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:d26d0159e743bf71f303e354e9c99b328c0601388d7378c6e2fb1ea03d6126b4
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: UC-AGENDA-CREATE-FROM-AGENDA
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:d8e18c21d14a7b50b62db989c3360720412e377f6b5d0379a700392cbd62aa6d
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:48ba472a1b3007a05e546fc9409b20a6f48bc4c9da1ef0b62c69ccb243751f82
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: UC-AGENDA-VIEW-MEMBER-AGENDA
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: UC-AREAS-CREATE-WORK-FROM-AREA
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:93188716d7c460d79f684d3840b0b65e64602afc0838f7979171f351da423fc2
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: UC-CALENDAR-CANCEL-PLAN
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:8a289622c9baf49e172796a21809e638e83d1772fb8bdd0090d2005dc33aca4c
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: UC-CALENDAR-EDIT-PLAN-DETAILS
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:720ea4a65f794b9cc1b7700c96547f7ad8c88dbfa9dd90c61caa668b1fd619c4
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: UC-CALENDAR-MANAGE-PLAN-PARTICIPANTS
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:c43784ff07de595c417768030d8d857dbaff95ca32aa2125626048e27d082e22
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: UC-CALENDAR-MANAGE-PLAN-REMINDERS
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:a18c706609245afb9e80b31a9d7a4784cab0a0490daa724bdd4c9185328335b9
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: UC-CALENDAR-READ-SUBSCRIPTION-FEED
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:fc4358be16ccbfa6e64d244d9268b545063c25b9c3225badcb4cf86f27f5daba
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: UC-CALENDAR-RESCHEDULE-PLAN
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:777bf61d1c1cbaddb516b1ecd3d74db18e6f6b028017803cc4c25753624b1918
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: UC-CALENDAR-SCHEDULE-PLAN
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:49424b92fd90f39819f0a4cb4637214cb34741972c3990484a2ee8bede16ba17
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: UC-LISTS-CREATE-LIST
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:82df9acf755674420aae2f412b71663853188987c855c12931e78c38a4db8f4d
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: UC-LISTS-SEE-ITEMS-IN-AGENDA
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:4a2b8670dfefa2357828395c285d15f925eb46b6d539b601c2ed2788fc8bac85
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: UC-LISTS-UPDATE-LIST
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:beeba258dbe3f6ba50f32647f6b064962b1f00a98e110f816e1f4f75f702b52a
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: TERM-PLAN
    relationship: uses-terms
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:df42f0974870be69f726a9b4e49823a3c4fea79e2984e0ec1919e2d63bf113db
    reason: "The Plan remains a single Calendar commitment. Its existing fields, permissions and lifecycle still apply."
  - id: BR-CALENDAR-REMINDER-BEFORE-START
    cause: TERM-REMINDER
    relationship: uses-terms
    digest: sha256:f2d7b2ea5566604e52fc9639e3d7a31efe73cfe682fd21926e8fe19c4e0eed4b
    cause-digest: sha256:7c21bd1e9a66d17c76266d1acd2f92428f7c92a9e7ce1ec769e001729d413048
    reason: "The separate definition of a Plan reminder still uses an offset before its start."
  - id: BR-CALENDAR-REMINDER-OFFSET-UNIQUE
    cause: TERM-REMINDER
    relationship: uses-terms
    digest: sha256:c01cb2c91642c63975eb58fc956c40913bfad385ffea1c0b69b97f8ddd118a1e
    cause-digest: sha256:7c21bd1e9a66d17c76266d1acd2f92428f7c92a9e7ce1ec769e001729d413048
    reason: "The separate definition of a Plan reminder still uses an offset before its start."
  - id: FR-CALENDAR-MANAGE-PLAN-REMINDERS
    cause: TERM-REMINDER
    relationship: uses-terms
    digest: sha256:c481f625ef86504a6e8227fa0f684b7473cea47971ebf601e43bf89bc96fe90a
    cause-digest: sha256:7c21bd1e9a66d17c76266d1acd2f92428f7c92a9e7ce1ec769e001729d413048
    reason: "The separate definition of a Plan reminder still uses an offset before its start."
  - id: SB-CALENDAR-ADD-DUPLICATE-REMINDER
    cause: TERM-REMINDER
    relationship: uses-terms
    digest: sha256:1e83384c59bdbda6e89b7fb867f28adddd29c565ccb56a86c5a19cac60dca966
    cause-digest: sha256:7c21bd1e9a66d17c76266d1acd2f92428f7c92a9e7ce1ec769e001729d413048
    reason: "The separate definition of a Plan reminder still uses an offset before its start."
  - id: SB-CALENDAR-ADD-REMINDER
    cause: TERM-REMINDER
    relationship: uses-terms
    digest: sha256:7187bfa5569469aa3d110d79fe757c79208bf6e767fd32ebf87f451e0049acec
    cause-digest: sha256:7c21bd1e9a66d17c76266d1acd2f92428f7c92a9e7ce1ec769e001729d413048
    reason: "The separate definition of a Plan reminder still uses an offset before its start."
  - id: SB-CALENDAR-CHANGE-REMINDER-CANCELLED-PLAN
    cause: TERM-REMINDER
    relationship: uses-terms
    digest: sha256:3b9d7c2f3a373f14dd6da506e39a66eaec8d42465de25c38d8cfd13b0c7ea15d
    cause-digest: sha256:7c21bd1e9a66d17c76266d1acd2f92428f7c92a9e7ce1ec769e001729d413048
    reason: "The separate definition of a Plan reminder still uses an offset before its start."
  - id: SB-CALENDAR-EDIT-PLAN-DETAILS
    cause: TERM-REMINDER
    relationship: uses-terms
    digest: sha256:fabd6f9518ba30ef445f33eb07637ea9c83f7ccc18a35361636b897e58c1a1a5
    cause-digest: sha256:7c21bd1e9a66d17c76266d1acd2f92428f7c92a9e7ce1ec769e001729d413048
    reason: "The separate definition of a Plan reminder still uses an offset before its start."
  - id: SB-CALENDAR-REMOVE-MISSING-REMINDER
    cause: TERM-REMINDER
    relationship: uses-terms
    digest: sha256:a4861167aedb5073221e926ebf2b5460b002219d1f7cec4e44192724e3e5a056
    cause-digest: sha256:7c21bd1e9a66d17c76266d1acd2f92428f7c92a9e7ce1ec769e001729d413048
    reason: "The separate definition of a Plan reminder still uses an offset before its start."
  - id: SB-CALENDAR-REMOVE-REMINDER
    cause: TERM-REMINDER
    relationship: uses-terms
    digest: sha256:b0d2e277e6afe0aba8d16fe3fa1a3f1fd663735984ba36053d2c0e7f122d0bf1
    cause-digest: sha256:7c21bd1e9a66d17c76266d1acd2f92428f7c92a9e7ce1ec769e001729d413048
    reason: "The separate definition of a Plan reminder still uses an offset before its start."
  - id: SB-REMINDER-PUBLISHED
    cause: TERM-REMINDER
    relationship: uses-terms
    digest: sha256:9432ad8e81eb7354667a847b1e7da573c1dddb16480af5a8ea2170bd0c1e34f1
    cause-digest: sha256:7c21bd1e9a66d17c76266d1acd2f92428f7c92a9e7ce1ec769e001729d413048
    reason: "The separate definition of a Plan reminder still uses an offset before its start."
  - id: UC-CALENDAR-MANAGE-PLAN-REMINDERS
    cause: TERM-REMINDER
    relationship: uses-terms
    digest: sha256:a18c706609245afb9e80b31a9d7a4784cab0a0490daa724bdd4c9185328335b9
    cause-digest: sha256:7c21bd1e9a66d17c76266d1acd2f92428f7c92a9e7ce1ec769e001729d413048
    reason: "The separate definition of a Plan reminder still uses an offset before its start."
  - id: BR-AGENDA-ENTRY-PRIORITY-ORDER
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:01ee179e2c1be8bd924a388eda85bc3ef705c8cad586dd06e93d1858a2e25090
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: BR-TASKS-ARCHIVED-AREA-CLEARED
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:3334e78310889e51497c45b324544bef1b473b448e751656b8f5ddcc1ff2a43d
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: BR-TASKS-PAUSE-RESUME
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:cb9742c0594f5caa828c8d828424d4bd6c132e2ab43fa923717aa5d390a9727f
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: BR-TASKS-PAUSE-UNTIL-RESUMES
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:f7e306965c8b2e727b4db954a76ad2b159daa19eb0f6b1d18df9143783a8e332
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: BR-TASKS-PEOPLE-SCOPE-NEEDS-TARGETS
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:30dc111977f0134237132b0f58f88b5228ac2149483649f25228438ba73f079a
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: BR-TASKS-ROUTINE-HISTORY
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:a1b6ae4b819e64579a6e7b8abac7839c24a16dc89c8554957d895a8d0e40a3f9
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: BR-TASKS-TASKS-CREATED-EXPLICITLY
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:c2a305156d0d43401168dae42980d9284c308e1da6eda64cc4682a732fff9095
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: BR-TASKS-VALID-ROUTINE-RECURRENCE
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:33652d01d75ae80eb136e2d63a2d61770270f0f2115c0a21082c2a0baec9f51b
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: FR-AGENDA-ENTRY-TYPES-DISTINGUISHABLE
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:34fcb8400955765eb87f379cb37c5d9eb9f2d3173e4835b7b9d365de7bbd2f06
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: FR-AGENDA-HOUSEHOLD-TIMELINE
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:63d42626b1ae5adb59517418d3f3cf0f0d0092cf9a56602c1922256eafa2917b
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: FR-AGENDA-MEMBER-AGENDA
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:e38a286704259f281f9568b19b7e821dee83a4e2912049819d4fe9fc1fa1baac
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: FR-AREAS-CREATE-WORK-FROM-AREA
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:c2fc6bd61ede49f389aa6a3d4b5eee7587922fa081719b43de7e31779e74ae5f
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: FR-AREAS-CROSS-CONTEXT-REFERENCE
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:79a713f51c250ee739e56168e25abf38566aa204af08f745fc6136c511c7d1a1
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: FR-AREAS-LINKED-WORK
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:a956ecea89cd24f89b20b92f8380f819a1c7d8a83930853987ab0b4233474a2c
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: FR-TASKS-DELETE-ROUTINE
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:f36ad9eb42db00750a087547a3cafe37f1020966d5beed3165e6a7fb06b8f4ec
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: FR-TASKS-PAUSE-ROUTINE
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:8059ca8e3c8a08d6d4627760012c7ee4083b609c6c45182d54c4ab5cb6fdef35
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: FR-TASKS-PAUSE-ROUTINE-UNTIL
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:46368e9f4f5e08f1d6dccd088778ce4476496b50ec8c18df282544001c783869
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: FR-TASKS-RESUME-ROUTINE
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:ca14a5d469152463f35cf906cc9e4e84cd6f987682c54d4710f5c30744e29052
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: FR-TASKS-ROUTINE-END-TIME-AREA
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:d61b73bafef44c53c07abd016fb6f0677eb296588e46a3dbc3c484f031a36922
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: QR-PRODUCT-CAPTURE-EASIER-THAN-REMEMBERING
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:8481194f2c3fb06e4c6d24ab85b116e0f6f08200e1ece492593e2eb554a4e8ac
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: SB-AGENDA-HOUSEHOLD-ALL-SOURCES
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:6cc0744da108b831d0721c583bd408eed23fe39d4c6c4a62496104e98de52b5c
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-AGENDA-HIDES-PAUSED-ROUTINE
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:4ed39d227d297aa35758b20d17a7e98b67baaba8868678eb2ed1354a11df16c1
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-AGENDA-SHOWS-ROUTINE-OCCURRENCE
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:8f906c3cd815100e77ad9e58b7644e040d6a56fb5a90e044e9d10374723ffe57
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-ARCHIVED-AREA-CLEARED
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:af69b30dcbb73d0b5d4b707bc775af1fa2c82df3cb8d1950dae6f499bde53b39
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-CREATE-WEEKLY-ROUTINE
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:65a8de7739f2b91097d53b213361c6abbff255bd889a5635014f0428d5ff9125
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-DELETE-ROUTINE
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:0da657cb75e794044cc649ad44c6e664ec1a5469f4308afc6057d3e579db8126
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-FOREIGN-AREA-REJECTED
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:f59d69f19dacc40941162021101448a6d2c15f03d186b3408afa8631e06d3628
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-PAUSE-PAUSED-REJECTED
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:d8abc9a465e274ab1fe94ca193410bb5d5e5e4620b62689aa7206570388139d3
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-PAUSE-ROUTINE
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:0f644c50dcaba4ad549c1d51fceaaf33c6dd9bc46e7077158f62630188838641
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-PAUSE-UNTIL-AUTO-RESUME
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:57868fef1d22d7a2c8126356c88020882a9ba9e06d76bb9462045c2b82405d32
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-RESUME-ACTIVE-REJECTED
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:1d800781e760a2aa51115b8d6e6df0e4f552c2a2736b7275b21c4b474575bfba
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-RESUME-ROUTINE
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:d599e1ba868b9f3e6ff952ddfab86373427a3f256dfcf2f832a85de2d543903e
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-ROUTINE-ASKS-ABOUT-SHORT-MONTHS
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:5e03d9cb7f0cdd6e2855266c04debe02f196d9081db3aafcbb13ba3208a30a64
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-ROUTINE-CHANGE-FROM-ITS-DAY
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:6ced8368b055b7bfc6652d1fe053b256bf516dff92eb1e1560576d68d21b82b8
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-ROUTINE-END-TIME-REJECTED
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:3234724cf030c4514982ef5a940abc36854ab0782c7ea431da68948e0a6ea884
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-ROUTINE-INVALID-RECURRENCE-REJECTED
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:1aed84198c977170f9713d462020534a7bf93731f9221a08201e0261990b5bce
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-ROUTINE-LAST-DAY-OF-MONTH
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:3ed72781ab94f81b20d76ebc1aa03197f44074deb1c344e0a72981826c21615a
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-ROUTINE-NOT-BEFORE-CREATION
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:3ff5950a206e7958fcee116f4d81d16ac969c94930dba5b6de9065df6ab38546
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-ROUTINE-PEOPLE-SCOPE-NEEDS-TARGETS
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:36e2317bdc8e4bfe2037c5761ce3b7f245ff5b4eaef5e2ee2534e2f81b083aa5
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-ROUTINE-SHORT-MONTH-SKIPPED
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:38233fd836251338da14e647c83aceb80bc2b17fe3ab61487992383708948fb4
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-ROUTINE-TIME-SPAN-AND-AREA
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:ca5b06b0fb371d0d085872e6484c9473175a8e24dcf4dc210da056901de7baf5
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: SB-TASKS-UPDATE-ROUTINE
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:21edeb0c219f76d65f74dfa7228a1c6b75e5c4e70b091947c573a0f3fa0172ca
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The example uses the existing routine controls or Agenda view without a date exception."
  - id: TERM-AGENDA
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:33774c64622b00c9f63f756eb629bc119e67acc557bbc446555a6111cf790976
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: TERM-HOUSEHOLD-TIMELINE
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:36a5f8f4457d08ce2acd207c69aaba66f247b8fa7b1084d8330850d8af3b0331
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: TERM-ROUTINE-SCOPE
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:11b499384d7b2303688eeae1346b8a8e24aea683853b3ef0652431c11a73bf4a
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:48ba472a1b3007a05e546fc9409b20a6f48bc4c9da1ef0b62c69ccb243751f82
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: UC-AGENDA-VIEW-MEMBER-AGENDA
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: UC-AREAS-CREATE-WORK-FROM-AREA
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:93188716d7c460d79f684d3840b0b65e64602afc0838f7979171f351da423fc2
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: UC-TASKS-DELETE-ROUTINE
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:a58c5e60469db9f04afd59eea3557e32fcdca535d7b0aa49b17f2b1d5817b951
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: UC-TASKS-PAUSE-ROUTINE
    cause: TERM-ROUTINE
    relationship: uses-terms
    digest: sha256:e67ca425db05143665cd641e80d70c783a4df3bdfd4b90b056058f0a6c40af25
    cause-digest: sha256:ef83c2692c81a8d04d68ff6c313a4c645551ea74aac540e24d20486d4652567b
    reason: "The same routine identity, scope and lifecycle apply to the wider range of activities."
  - id: BR-AGENDA-PROJECTION-READ-ONLY
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:2015362ad94c475610325e274559cae42a373f28c1165969a7d599896a319e07
    cause-digest: sha256:6cb323e91ad2fcf30bb8a05a3e62ee535ca2e2edb89fae2d6e993566aee1b008
    reason: "The occurrence remains a read-only projection with the same history and pause rules."
  - id: BR-TASKS-PAUSE-RESUME
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:cb9742c0594f5caa828c8d828424d4bd6c132e2ab43fa923717aa5d390a9727f
    cause-digest: sha256:6cb323e91ad2fcf30bb8a05a3e62ee535ca2e2edb89fae2d6e993566aee1b008
    reason: "The occurrence remains a read-only projection with the same history and pause rules."
  - id: BR-TASKS-PAUSE-UNTIL-RESUMES
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:f7e306965c8b2e727b4db954a76ad2b159daa19eb0f6b1d18df9143783a8e332
    cause-digest: sha256:6cb323e91ad2fcf30bb8a05a3e62ee535ca2e2edb89fae2d6e993566aee1b008
    reason: "The occurrence remains a read-only projection with the same history and pause rules."
  - id: BR-TASKS-ROUTINE-HISTORY
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:a1b6ae4b819e64579a6e7b8abac7839c24a16dc89c8554957d895a8d0e40a3f9
    cause-digest: sha256:6cb323e91ad2fcf30bb8a05a3e62ee535ca2e2edb89fae2d6e993566aee1b008
    reason: "The occurrence remains a read-only projection with the same history and pause rules."
  - id: FR-TASKS-RESUME-ROUTINE
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:ca14a5d469152463f35cf906cc9e4e84cd6f987682c54d4710f5c30744e29052
    cause-digest: sha256:6cb323e91ad2fcf30bb8a05a3e62ee535ca2e2edb89fae2d6e993566aee1b008
    reason: "The occurrence remains a read-only projection with the same history and pause rules."
  - id: SB-TASKS-AGENDA-SHOWS-ROUTINE-OCCURRENCE
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:8f906c3cd815100e77ad9e58b7644e040d6a56fb5a90e044e9d10374723ffe57
    cause-digest: sha256:6cb323e91ad2fcf30bb8a05a3e62ee535ca2e2edb89fae2d6e993566aee1b008
    reason: "The occurrence remains a read-only projection with the same history and pause rules."
  - id: SB-TASKS-RESUME-ROUTINE
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:d599e1ba868b9f3e6ff952ddfab86373427a3f256dfcf2f832a85de2d543903e
    cause-digest: sha256:6cb323e91ad2fcf30bb8a05a3e62ee535ca2e2edb89fae2d6e993566aee1b008
    reason: "The occurrence remains a read-only projection with the same history and pause rules."
  - id: SB-TASKS-ROUTINE-CHANGE-FROM-ITS-DAY
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:6ced8368b055b7bfc6652d1fe053b256bf516dff92eb1e1560576d68d21b82b8
    cause-digest: sha256:6cb323e91ad2fcf30bb8a05a3e62ee535ca2e2edb89fae2d6e993566aee1b008
    reason: "The occurrence remains a read-only projection with the same history and pause rules."
  - id: SB-TASKS-ROUTINE-NOT-BEFORE-CREATION
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:3ff5950a206e7958fcee116f4d81d16ac969c94930dba5b6de9065df6ab38546
    cause-digest: sha256:6cb323e91ad2fcf30bb8a05a3e62ee535ca2e2edb89fae2d6e993566aee1b008
    reason: "The occurrence remains a read-only projection with the same history and pause rules."
  - id: SB-TASKS-UPDATE-ROUTINE
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:21edeb0c219f76d65f74dfa7228a1c6b75e5c4e70b091947c573a0f3fa0172ca
    cause-digest: sha256:6cb323e91ad2fcf30bb8a05a3e62ee535ca2e2edb89fae2d6e993566aee1b008
    reason: "The occurrence remains a read-only projection with the same history and pause rules."
  - id: UC-TASKS-PAUSE-ROUTINE
    cause: TERM-ROUTINE-OCCURRENCE
    relationship: uses-terms
    digest: sha256:e67ca425db05143665cd641e80d70c783a4df3bdfd4b90b056058f0a6c40af25
    cause-digest: sha256:6cb323e91ad2fcf30bb8a05a3e62ee535ca2e2edb89fae2d6e993566aee1b008
    reason: "The occurrence remains a read-only projection with the same history and pause rules."
  - id: BR-TASKS-VALID-ROUTINE-RECURRENCE
    cause: TERM-ROUTINE-RECURRENCE
    relationship: uses-terms
    digest: sha256:33652d01d75ae80eb136e2d63a2d61770270f0f2115c0a21082c2a0baec9f51b
    cause-digest: sha256:53dc20a3824ae35dceb034df46d798e571e808ab1753e07b441917ada78f0ee8
    reason: "The frequency, day selectors and time checks stay the same. Exceptions apply to the resulting dates."
  - id: FR-TASKS-ROUTINE-END-TIME-AREA
    cause: TERM-ROUTINE-RECURRENCE
    relationship: uses-terms
    digest: sha256:d61b73bafef44c53c07abd016fb6f0677eb296588e46a3dbc3c484f031a36922
    cause-digest: sha256:53dc20a3824ae35dceb034df46d798e571e808ab1753e07b441917ada78f0ee8
    reason: "The frequency, day selectors and time checks stay the same. Exceptions apply to the resulting dates."
  - id: SB-TASKS-CREATE-WEEKLY-ROUTINE
    cause: TERM-ROUTINE-RECURRENCE
    relationship: uses-terms
    digest: sha256:65a8de7739f2b91097d53b213361c6abbff255bd889a5635014f0428d5ff9125
    cause-digest: sha256:53dc20a3824ae35dceb034df46d798e571e808ab1753e07b441917ada78f0ee8
    reason: "The frequency, day selectors and time checks stay the same. Exceptions apply to the resulting dates."
  - id: SB-TASKS-ROUTINE-ASKS-ABOUT-SHORT-MONTHS
    cause: TERM-ROUTINE-RECURRENCE
    relationship: uses-terms
    digest: sha256:5e03d9cb7f0cdd6e2855266c04debe02f196d9081db3aafcbb13ba3208a30a64
    cause-digest: sha256:53dc20a3824ae35dceb034df46d798e571e808ab1753e07b441917ada78f0ee8
    reason: "The frequency, day selectors and time checks stay the same. Exceptions apply to the resulting dates."
  - id: SB-TASKS-ROUTINE-END-TIME-REJECTED
    cause: TERM-ROUTINE-RECURRENCE
    relationship: uses-terms
    digest: sha256:3234724cf030c4514982ef5a940abc36854ab0782c7ea431da68948e0a6ea884
    cause-digest: sha256:53dc20a3824ae35dceb034df46d798e571e808ab1753e07b441917ada78f0ee8
    reason: "The frequency, day selectors and time checks stay the same. Exceptions apply to the resulting dates."
  - id: SB-TASKS-ROUTINE-INVALID-RECURRENCE-REJECTED
    cause: TERM-ROUTINE-RECURRENCE
    relationship: uses-terms
    digest: sha256:1aed84198c977170f9713d462020534a7bf93731f9221a08201e0261990b5bce
    cause-digest: sha256:53dc20a3824ae35dceb034df46d798e571e808ab1753e07b441917ada78f0ee8
    reason: "The frequency, day selectors and time checks stay the same. Exceptions apply to the resulting dates."
  - id: SB-TASKS-ROUTINE-LAST-DAY-OF-MONTH
    cause: TERM-ROUTINE-RECURRENCE
    relationship: uses-terms
    digest: sha256:3ed72781ab94f81b20d76ebc1aa03197f44074deb1c344e0a72981826c21615a
    cause-digest: sha256:53dc20a3824ae35dceb034df46d798e571e808ab1753e07b441917ada78f0ee8
    reason: "The frequency, day selectors and time checks stay the same. Exceptions apply to the resulting dates."
  - id: SB-TASKS-ROUTINE-SHORT-MONTH-SKIPPED
    cause: TERM-ROUTINE-RECURRENCE
    relationship: uses-terms
    digest: sha256:38233fd836251338da14e647c83aceb80bc2b17fe3ab61487992383708948fb4
    cause-digest: sha256:53dc20a3824ae35dceb034df46d798e571e808ab1753e07b441917ada78f0ee8
    reason: "The frequency, day selectors and time checks stay the same. Exceptions apply to the resulting dates."
  - id: BR-AGENDA-ENTRY-PRIORITY-ORDER
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:01ee179e2c1be8bd924a388eda85bc3ef705c8cad586dd06e93d1858a2e25090
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: BR-LISTS-HOUSEHOLD-SCOPED
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:4b6ceded7b878e265d641f2ebf7a89d99c1d32e15cf0c25231c8591d1d76f199
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: BR-LISTS-ITEM-IS-NOT-A-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:3d1bef6b9be254d8683460f8e32fdc7e3dfe406720927975e5ec5dbc646f1faa
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: BR-MEALS-NO-AUTOMATIC-TASKS
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:fb43c529b3556c47fe37a866b4988ad3f1ca17b5e3a8d2fc5e25790436507440
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: BR-TASKS-ARCHIVED-AREA-CLEARED
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:3334e78310889e51497c45b324544bef1b473b448e751656b8f5ddcc1ff2a43d
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: BR-TASKS-AREA-CATEGORISES-ONLY
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:ce8e5cddc66ea41f7f9dbfa41834a89820ad284041b1e206fea01069c26ae8e1
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: BR-TASKS-ASSIGNEE-IN-HOUSEHOLD
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:a9a887ffc284e8db810cf2fd7eee1d859c35371ac3f8c21082cb0eb09b031b29
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: BR-TASKS-CLOSED-TASK-FINAL
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:e60f101770703f8596b1d95801c33166e909f67f4c762b909f84c0837e98b4e6
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: BR-TASKS-TASKS-CREATED-EXPLICITLY
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:c2a305156d0d43401168dae42980d9284c308e1da6eda64cc4682a732fff9095
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: BR-TASKS-TITLE-REQUIRED
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:539e1e0e3f7b209b9de26048cfcef846fa5cb1531c6cbb843db54fd994e49b51
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: CON-LISTS-ITEM-CAPABILITY-BOUNDARY
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:f0b4e3bfe38b1249e7261996f8b21420e271b1c5ee0d349e7a42264f23bdfe9e
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: CON-PRODUCT-NO-MAGIC-AUTOMATION
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:b2f70ae133049977a0b4fbca579a482a53648c8733522c106f17b031fd7d9471
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: CON-PRODUCT-NON-GOALS
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:a192bbe575ba5ee708703220fbc4f25d5bd7f8243475b28880bca3804cc3e2bb
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: CON-PRODUCT-SEPARATE-AXES
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:52907608cc98a5b9cdc0a9ecbf43c840741d24e8661c610c28bc77560295741f
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: FR-AGENDA-ENTRY-TYPES-DISTINGUISHABLE
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:34fcb8400955765eb87f379cb37c5d9eb9f2d3173e4835b7b9d365de7bbd2f06
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: FR-AGENDA-HOUSEHOLD-TIMELINE
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:63d42626b1ae5adb59517418d3f3cf0f0d0092cf9a56602c1922256eafa2917b
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: FR-AGENDA-MEMBER-AGENDA
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:e38a286704259f281f9568b19b7e821dee83a4e2912049819d4fe9fc1fa1baac
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: FR-AREAS-CREATE-WORK-FROM-AREA
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:c2fc6bd61ede49f389aa6a3d4b5eee7587922fa081719b43de7e31779e74ae5f
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: FR-AREAS-CROSS-CONTEXT-REFERENCE
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:79a713f51c250ee739e56168e25abf38566aa204af08f745fc6136c511c7d1a1
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: FR-AREAS-LINKED-WORK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:a956ecea89cd24f89b20b92f8380f819a1c7d8a83930853987ab0b4233474a2c
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: FR-TASKS-ASSIGN-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:1e20add7481e8ce3665dd5c74325c52edfe44581db6131d4e3a2e18cbd1bbd3f
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: FR-TASKS-CANCEL-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:5e9f0c5cf475c71536ee549c99d2c638354aa58c6f462e44350123df286b41ae
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: FR-TASKS-COMPLETE-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:37265014449d4bc6e107f6c0a712fef40f79ca2b9ad05b0f1744d5efea99a9e7
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: FR-TASKS-CREATE-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:8b9546bf1713e9bac9aaaead08733c58d07091b8fc828d8e831749c58048c1ee
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: FR-TASKS-RENAME-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:32d6a6fff38e28a37603a49c1b8ca4a5dc15b0a7126059a89273fb044b4bf811
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: FR-TASKS-RESCHEDULE-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:fac1dd4789a915678dad0cc3e00cc4ad23c4c586386daaa76eb3db93116bcb18
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: FR-TASKS-TASK-DETAILS
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:25fbcfc281a997bcbd86a40eef0b072ca00854922a336b6bae934c083bb53afc
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: FR-TASKS-UNASSIGN-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:2d53e9c6453df4fe6d7c9d9b36cdd42ab11974fc3ae2803b84792c73a16acb59
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: FR-WEB-APP-SHELL
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:afc9f7506b5a313864318b2d84517a801261cb37156e63aa61bd1599f86c4ab5
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: FR-WEB-LOCAL-CAPTURE
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:e859e8e8e458c11a0675afe3b1fee41563e0dc16781b088a249e4cd7c6c0d814
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: QR-PRODUCT-CAPTURE-EASIER-THAN-REMEMBERING
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:8481194f2c3fb06e4c6d24ab85b116e0f6f08200e1ece492593e2eb554a4e8ac
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: SB-AGENDA-ENTRIES-IN-ORDER
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:f5b71d951fb26bd3c3d7ead2ee91dd4986f150dc927f708cd2fb36a8aa72b0ed
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-AGENDA-HOUSEHOLD-ALL-SOURCES
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:6cc0744da108b831d0721c583bd408eed23fe39d4c6c4a62496104e98de52b5c
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-AREAS-LINKED-WORK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:27b5fb264150315e6cb88c6ad7e7c606ab479e5932951b99a8c728ef41b4f9ff
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-AREAS-NEW-TASK-FROM-AREA
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:a46b9466570245248e316be96cc2ed243aa009eaf431a97c185f2b4e7c7166f6
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-AREAS-TASK-REFERENCES-AREA
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:d057b816b76bc1de4c4dec91f5ab82f757cdaf742aaa8548dbfe051758cf3c99
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-FAMILY-PET-JOINS-PLANS
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:4db6a8debec8ab44386f69f8c43d770a437ca2067b22101985ad1267f345a278
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-LISTS-CREATE-LINKED-TO-PLAN
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:4e14bcad3e1cb911e53dc7975241e0ceab0a6953a1ea11fbfe67b921a2e51450
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-LISTS-DUE-TODAY-IN-AGENDA
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:e6df1ad8bf5fd5a70a423032de6fbd1f91c568ab0251ff5ccf5ce4a23c60726e
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-LISTS-SET-DUE-DATE
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:9004b57d0b5c5577d6a1378a626ab2ae38e81e5e89c5c42fda4e65e2b52e404e
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-AGENDA-KEEPS-COMPLETED-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:25685bd55360d6ee4f2b5a4a97e78f4d08eadb8bfed46812c5b8ee7755bf75c5
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-AGENDA-SHOWS-DUE-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:df5be20d603c04e9d6e88b7ce37b20301bae1f7aeda2bad1dd9203424f5d845b
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-ARCHIVED-AREA-CLEARED
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:af69b30dcbb73d0b5d4b707bc775af1fa2c82df3cb8d1950dae6f499bde53b39
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-ASSIGN-MEMBER
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:425ca4ed9a429b9a175bb91b68c0900c17268553a4f9b2de91b7b79a54e01f21
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-ASSIGN-NON-MEMBER-REJECTED
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:a6613fa721464e1f6d5625403045ddb4c5ecd52eb51df19623bb0bb84eedb4f0
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-CANCEL-COMPLETED-REJECTED
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:39a82947223d2619dfe0843efad64280ebd9f24a6b60b6d9a30b54a7faca3111
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-CANCEL-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:b303095cc87548586f3adf3ecf9a84d66899780ecd2a219b639e7ad65ad02a38
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-CANCEL-TWICE-REJECTED
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:c57195479865c3c8011e543afed3ff920397c99af7a2092a9d31baf134d27fa0
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-CHANGE-DETAILS
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:d026547ce716f17ecc22bb131b37b605fadef4026f83f319f69dc3b50bf6165e
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-COMPLETE-CANCELLED-REJECTED
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:c2d472fae4055737dd7c149f164d86b15ca3a13c65fb0ca0c828ffa272660c7e
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-COMPLETE-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:3ae707f9f316ff0ea29829ec4d8d1ca8eaddb830fe9e6741c1e8db599ac06dfa
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-COMPLETE-TWICE-REJECTED
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:52c4ea998b1fa7c9360ac72fa9c6dae7b7b45f2f8e7c688592e3f15476af31ee
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-CREATE-NON-MEMBER-REJECTED
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:d019f7ec0755b3ad54ce0daa687185573c376e5cee3972cdd880bda27790b635
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-CREATE-TITLE-ONLY
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:bcbf32fd1f327efefaa0c56ffaed2c4f54081c811afc71b7d1505d19602d6acd
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-CREATE-WITH-ASSIGNEE-DUE
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:64d57651301e3967dc29a1dde6e10cdc0988ca5cd9432bf5dabbd096c9e8e386
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-DESCRIPTION-AND-COLOUR
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:e8623706d820aee987f95d11c73222382c9faa6956823a8c43bf4becfd312249
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-DUE-AT-A-TIME
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:bc859c43d6f2cd20bfd83d4547ae83ac5fc71e6fb8127d3ff3f780b27d6ee9f2
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-FOREIGN-AREA-REJECTED
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:f59d69f19dacc40941162021101448a6d2c15f03d186b3408afa8631e06d3628
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-RENAME-CLOSED-REJECTED
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:de9d14c78ae3e627f6266becadd36a2edc18643a83435f7458b13b5e62c53dd0
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-RENAME-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:0ae3608381b524359b14a6728533d3928b83828eda1bdab135672a145e497a41
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-RESCHEDULE-CANCELLED-REJECTED
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:0641f801074f6b8dca8663cad2694ad989e31d834d99f942fc2980253581180a
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-RESCHEDULE-COMPLETED-REJECTED
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:1f151eb49fdccb72641b3debf883f5b7bfb1c48085c197f69ddfbe59dae86e79
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-RESCHEDULE-PENDING
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:c39d0c045cbfc4538b88edae4bf4fb79789904da6a1dfe9b4840e8b65d45ccb8
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: SB-TASKS-UNASSIGN-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:28619ec39d478ac2dfddb26be98d5398422775459a3a99c6f56b2c405d714a7d
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "The example uses the same explicit task and requires no repeating Plan."
  - id: TERM-AGENDA
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:33774c64622b00c9f63f756eb629bc119e67acc557bbc446555a6111cf790976
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: TERM-HOUSEHOLD-TIMELINE
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:36a5f8f4457d08ce2acd207c69aaba66f247b8fa7b1084d8330850d8af3b0331
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: TERM-LIST
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:3972250cf543d9e8e6ea53b2472fb03ba2328475f47ab3202b4e867781b0fd48
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: TERM-LIST-ITEM
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:c6112cdc3c6f6573d978a595cec94145f47269189357e3e50257d39667ca56ee
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: TERM-TASK-ASSIGNEE
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:328950839699916bd8bfdef05542dd8ee7176d0a432ae6bbb09c35a5c2929b36
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: TERM-TASK-STATUS
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:b475aed3fb5dfbad995fd2267193ca4ca6c14d746d422064d2ca48a7f8cab6d7
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: UC-AGENDA-CREATE-FROM-AGENDA
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:d8e18c21d14a7b50b62db989c3360720412e377f6b5d0379a700392cbd62aa6d
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:48ba472a1b3007a05e546fc9409b20a6f48bc4c9da1ef0b62c69ccb243751f82
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: UC-AGENDA-VIEW-MEMBER-AGENDA
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: UC-AREAS-CREATE-WORK-FROM-AREA
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:93188716d7c460d79f684d3840b0b65e64602afc0838f7979171f351da423fc2
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: UC-TASKS-ASSIGN-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:df5b78218f38095e36b6ce8f465db2f20b5f5564a8788a4dbbe59b4175dad514
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: UC-TASKS-CANCEL-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:d053307faf2e779cab18860261edc220f47e4b5b8f658610c5212b77a3c2d8f1
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: UC-TASKS-CHANGE-DETAILS
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:9fe5c76cb0065762692f1b03b9ed72bb537feab1df6fac54c4ae60d3e800d803
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: UC-TASKS-COMPLETE-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:b7276dd93c2b33856d6050504e7bdb80aa1cc860598b4f8e2e013422b69f9810
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: UC-TASKS-CREATE-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:9988aa6d3fb9f17028e43d7277f51e77665177800da5f88077591a3572817a28
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: UC-TASKS-RENAME-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:3256ba1303ff71c9bbcb9c1654f0f221edfbc9134214565bbe7c64e2fadea32e
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: UC-TASKS-RESCHEDULE-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:916912c4f36df9f666f5514b9dc88f1ed121af7603368b01068c442c3752f63e
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
  - id: UC-TASKS-UNASSIGN-TASK
    cause: TERM-TASK
    relationship: uses-terms
    digest: sha256:291de3c6da21db6a3b4c2dc07ce32764213a20fd5a8b14211dd61088e815c5ed
    cause-digest: sha256:a00821499520448a9164734b5b17accc7468476b2337d5bde36c76b0c1fce8e2
    reason: "Only the example of a Plan changes. The task fields, actions and lifecycle stay the same."
---

## Problem

The model calls a weekly lesson a Plan, yet Plans have no repeat controls. A family can pause a routine but cannot express a single missed lesson, the end of term, a reminder for each lesson or a one-off change of time.

## Intended Product Outcome

A family uses one routine for the weekly lesson and a Plan for a single recital. Plans never repeat. The family can skip a day, set an optional end date, choose a reminder for the whole routine and move just one occurrence. The Agenda and the family’s Telegram reminders follow the same dates and times.

## Rationale

Owner decision D5 of 1 January 2027 and [issue #740](https://github.com/juangcarmona/domusmind/issues/740) put repeating activities in Tasks. A family should be able to say “just this Thursday” without rewriting the rest of the term.

## Affected Product Areas

Tasks owns the routine and its schedule. Calendar owns individual Plans. The Agenda and the daily summary read the resulting occurrences. Telegram uses the existing Plan reminder delivery and quiet hours. Conversation permissions lose the repeated Plan exception.

## Open Questions

- If the family sets 30 June as the end date and there is a lesson that day, should it be the last lesson or should lessons stop before it? **Recommendation** — include 30 June and call it “Last day”.
- If Mira moves Thursday’s lesson to Saturday and there is already a lesson on Saturday, should the family see both or be asked to pick another day? **Recommendation** — show both so the other lesson stays intact.
- If a fixed reminder at 16:00 would come after a lesson moved to 15:00, should the family be asked to change the move or should the reminder be skipped that day? **Recommendation** — ask before saving so the family knows the reminder would be too late.
- If an untimed routine has a 07:00 reminder during quiet hours, should it wait until quiet hours end or arrive just before they begin the previous evening? **Recommendation** — wait until quiet hours end because there is no start time to beat.

## Product Acceptance

Each step has its own acceptance check. The four PRs follow this order.

1. **Skip one day** — check the skipped Thursday in FR-TASKS-UPDATE-ROUTINE and the distinction between a routine and a Plan in BR-TASKS-DISTINCT-EXECUTION-MODELS.
2. **End date** — check the end of term and the return to an open schedule in FR-TASKS-UPDATE-ROUTINE.
3. **Reminders** — check the timed and untimed choices in FR-TASKS-UPDATE-ROUTINE, the skipped day and the quiet-hours example in FR-TELEGRAM-REMINDERS.
4. **Change one day** — check the Friday move and the Saturday time change in FR-TASKS-UPDATE-ROUTINE.

## Out of Scope

List repeats, imported calendars, task creation and new notification channels. This proposal covers product behaviour only. Implementation and delivery are separate.
