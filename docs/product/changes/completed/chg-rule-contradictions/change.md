---
id: CHG-RULE-CONTRADICTIONS
type: product-change
title: Make five pairs of rules about documents, quiet hours and publications agree
status: applied
base-revision: 'd1eb77d1'
operations:
  add: []
  modify:
    - BR-DOCUMENT-WHO-MAY-ASK
    - BR-TELEGRAM-CLOSED-AUDIENCE
    - BR-QUIET-HOURS
    - BR-REMINDER-DELIVERY
    - BR-TELEGRAM-JOB-POLICY
    - BR-TELEGRAM-DELIVERY
    - BR-TRIGGER-IS-NOT-PUBLICATION
    - UC-TELEGRAM-PUBLISH
    - UC-TELEGRAM-GIVE-NOTICE
    - FR-TELEGRAM-PUBLICATION
    - FR-TELEGRAM-REMINDERS
  remove: []
unaffected:
  - id: BC-HOUSEHOLD-DOCUMENTS
    cause: BR-DOCUMENT-WHO-MAY-ASK
    relationship: applies-to
    digest: sha256:395583149e6ee3081b35d7b479f34b58a50a848823531323797a78651c3324b6
    cause-digest: sha256:a403a19de6cd71a7bcaefe7fc75e51002fb16658924cb8598e2ea6d7b7a44513
    reason: "The context still owns who may learn from a document. The notice about a date was already part of BR-DOCUMENT-DATES-PROPOSED."
  - id: BC-CHATS
    cause: BR-QUIET-HOURS
    relationship: applies-to
    digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    cause-digest: sha256:01595f897d99182914dc80547eb7e0e82a3c0670cf93bbf7fb4034cbe70bbcb2
    reason: "Quiet hours still apply to whatever DomusMind starts and not to its answers. The context does not say what happens to a message that falls in them."
  - id: BC-FAMILY
    cause: BR-QUIET-HOURS
    relationship: applies-to
    digest: sha256:1b48c9a4b2eba0dfb34314f7afbe1b5801e4f8c41e0ab5a586a9e7da57f7ee4f
    cause-digest: sha256:01595f897d99182914dc80547eb7e0e82a3c0670cf93bbf7fb4034cbe70bbcb2
    reason: "The household still owns the quiet-hours setting. Only what Chats does with each kind of message changes."
  - id: BC-CALENDAR
    cause: BR-REMINDER-DELIVERY
    relationship: applies-to
    digest: sha256:a365941e30ed9ca7e5a897db9bfbf057484fb0f87caa0c7a2dc4fdb1275c771f
    cause-digest: sha256:2501bef37723e57ffb0a0b010c0c45378463edb6dc7b4f6c72b43b481e9064d6
    reason: "Calendar still says when a reminder is due. Chats decides when it is sent."
  - id: BC-CHATS
    cause: BR-REMINDER-DELIVERY
    relationship: applies-to
    digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    cause-digest: sha256:2501bef37723e57ffb0a0b010c0c45378463edb6dc7b4f6c72b43b481e9064d6
    reason: "Chats still publishes the reminders that Calendar makes due. The context sets no time for one that falls in quiet hours."
  - id: BC-CHATS
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: applies-to
    digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    cause-digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    reason: "Everyone in a conversation must still be a known, linked member. The exception is for a notice, and the context limits what answers may use."
  - id: BC-CHATS
    cause: BR-TELEGRAM-DELIVERY
    relationship: applies-to
    digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    cause-digest: sha256:d3f67a63b4d1980b2edc6880da858d38a0e68fd60f64cb76554739753687d507
    reason: "The context leaves delivery to this rule and states no time limits."
  - id: BC-CHATS
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: applies-to
    digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    cause-digest: sha256:86bf4f204f82c5a986378c3cd9bb712e85273978619ca7a2434a951e6d72f820
    reason: "Chats still owns publications, which still change no household record. The context does not state their timing."
  - id: BC-AGENTS
    cause: BR-TRIGGER-IS-NOT-PUBLICATION
    relationship: applies-to
    digest: sha256:b5e11ce0d85204011e5be0bdb31efb0ab6718be411e1f2fdef1e126581e74cde
    cause-digest: sha256:f03f8cacecdc090221d79681b1438efc61cf2bea3ce3d63ef0bc736801b8f903
    reason: "Triggers still cover operator work, and a personal agent's owner still decides when it works. The rule only makes clear which results Telegram does not deliver."
  - id: QR-AGENTS-HELP-AT-HOME
    cause: UC-TELEGRAM-GIVE-NOTICE
    relationship: applies-to
    digest: sha256:d5a68386408bd80af65d8dac4ab8fbf4bfee37ee75bfd688582fba60aa08537e
    cause-digest: sha256:9b4d65d1b25f3251fcb7951785090609f663955c1bd2f9d2fec2a5e76b518d13
    reason: "The four results for the family and how they are measured do not depend on this check."
  - id: QR-TELEGRAM-PRIVACY
    cause: UC-TELEGRAM-GIVE-NOTICE
    relationship: applies-to
    digest: sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba
    cause-digest: sha256:9b4d65d1b25f3251fcb7951785090609f663955c1bd2f9d2fec2a5e76b518d13
    reason: "The text of a notice is still erased after it is sent. Retention does not change."
  - id: QR-TELEGRAM-PRIVACY
    cause: UC-TELEGRAM-PUBLISH
    relationship: applies-to
    digest: sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba
    cause-digest: sha256:aa360614e29c6b9dea2fda727e7c1e84fbe0d1266fa115cd0c40e51d85929936
    reason: "A publication that waits is prepared when it is sent, so no text is kept overnight. A retry keeps no earlier message body."
  - id: FR-DOCUMENTS-ANSWER-WITH-EVIDENCE
    cause: BR-DOCUMENT-WHO-MAY-ASK
    relationship: derived-from
    digest: sha256:563303d04731fe5696cc088a058555da3921fdfe9a836a74d2c0468b3eb97aa3
    cause-digest: sha256:a403a19de6cd71a7bcaefe7fc75e51002fb16658924cb8598e2ea6d7b7a44513
    reason: "Answers follow the same permissions. The exception covers a notice, not an answer."
  - id: FR-DOCUMENTS-KNOW-FOLDERS
    cause: BR-DOCUMENT-WHO-MAY-ASK
    relationship: derived-from
    digest: sha256:3258db685557f082f377f8dc0e51315d455e2e913383fcfcee510b3f937fa249
    cause-digest: sha256:a403a19de6cd71a7bcaefe7fc75e51002fb16658924cb8598e2ea6d7b7a44513
    reason: "Which folders DomusMind reads, and who chooses them, does not change."
  - id: FR-DOCUMENTS-SCREEN
    cause: BR-DOCUMENT-WHO-MAY-ASK
    relationship: derived-from
    digest: sha256:be3818ba1d9dbb3cef310eed5437a080c217fc131b419e2cda84554ad334d042
    cause-digest: sha256:a403a19de6cd71a7bcaefe7fc75e51002fb16658924cb8598e2ea6d7b7a44513
    reason: "The screen still lists only the documents that the member can open."
  - id: FR-QUIET-HOURS
    cause: BR-QUIET-HOURS
    relationship: derived-from
    digest: sha256:f066713b613f29fb31f43a258d23dc894f7bf6cfe96135088d6e975013df702c
    cause-digest: sha256:01595f897d99182914dc80547eb7e0e82a3c0670cf93bbf7fb4034cbe70bbcb2
    reason: "The setting, its default and the exception for one occasion are the same. Reminders, notices and publications still follow quiet hours."
  - id: FR-TELEGRAM-PAIRING
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: derived-from
    digest: sha256:05f59ee070641d886da38399e14adb41e5b108ab5788f9725e63207b8e552a56
    cause-digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    reason: "Pairing, the full roster and the checks of every person do not change."
  - id: FR-TELEGRAM-REPLY
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: derived-from
    digest: sha256:95e93fa6941b7360e9d9d7232f54cddd44476d10f0768067aaed58b5a406de73
    cause-digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    reason: "The new exception is for a notice. A reply still uses only what everyone in the conversation may read."
  - id: FR-TELEGRAM-RESUME-AFTER-OUTAGE
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: derived-from
    digest: sha256:76628546d6bd284cc189ec2edb5462f762b4852c3c973ec10d19b2fefc7096f6
    cause-digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    reason: "The audience checks after an outage do not change."
  - id: FR-TELEGRAM-REPLY
    cause: BR-TELEGRAM-DELIVERY
    relationship: derived-from
    digest: sha256:95e93fa6941b7360e9d9d7232f54cddd44476d10f0768067aaed58b5a406de73
    cause-digest: sha256:d3f67a63b4d1980b2edc6880da858d38a0e68fd60f64cb76554739753687d507
    reason: "The 30-minute window for a request and the treatment of uncertain sends do not change."
  - id: FR-WORK-TRIGGERS
    cause: BR-TRIGGER-IS-NOT-PUBLICATION
    relationship: derived-from
    digest: sha256:3c5becd708e018ce126d92bd17ac9b6b3986d99d035ce8ce8660c0df7a67cf52
    cause-digest: sha256:f03f8cacecdc090221d79681b1438efc61cf2bea3ce3d63ef0bc736801b8f903
    reason: "Telling the person responsible and offering one retry do not change. The requirement does not say where a result is delivered."
  - id: FR-TELEGRAM-NOTICES
    cause: UC-TELEGRAM-GIVE-NOTICE
    relationship: derived-from
    digest: sha256:42b6e103ee548c980053cdd40f02d91cf30429b9fe42325670a66eb451db609a
    cause-digest: sha256:9b4d65d1b25f3251fcb7951785090609f663955c1bd2f9d2fec2a5e76b518d13
    reason: "Notices still follow BR-AGENT-INITIATIVE, which already allowed the date and subject of a paper in a family folder."
  - id: FR-TELEGRAM-RESUME-AFTER-OUTAGE
    cause: UC-TELEGRAM-PUBLISH
    relationship: derived-from
    digest: sha256:76628546d6bd284cc189ec2edb5462f762b4852c3c973ec10d19b2fefc7096f6
    cause-digest: sha256:aa360614e29c6b9dea2fda727e7c1e84fbe0d1266fa115cd0c40e51d85929936
    reason: "Publications still resume by themselves after the audience checks. An occurrence missed in the outage still needs a person to retry it."
  - id: UC-DOCUMENTS-ASK-QUESTION
    cause: BR-DOCUMENT-WHO-MAY-ASK
    relationship: governed-by
    digest: sha256:a94fbf6070cce60fa1bff72b7cbfe137bd3a585f88ba63ee2c976f74959ee35c
    cause-digest: sha256:a403a19de6cd71a7bcaefe7fc75e51002fb16658924cb8598e2ea6d7b7a44513
    reason: "A question still searches only documents that everybody present can open. Having seen a notice changes nothing."
  - id: UC-DOCUMENTS-CHOOSE-FOLDERS
    cause: BR-DOCUMENT-WHO-MAY-ASK
    relationship: governed-by
    digest: sha256:bb38666d7421fc95c7cda5e066725ec7f9a40aca80e718016bafd009a4a954c3
    cause-digest: sha256:a403a19de6cd71a7bcaefe7fc75e51002fb16658924cb8598e2ea6d7b7a44513
    reason: "Choosing a folder still lets only those who can open it ask about its papers."
  - id: UC-TELEGRAM-IMPORT-DOCUMENT
    cause: BR-DOCUMENT-WHO-MAY-ASK
    relationship: governed-by
    digest: sha256:1b87a67550acb7156dca62908a38b7af727437eddcde1a0d85876ad986c4f4e0
    cause-digest: sha256:a403a19de6cd71a7bcaefe7fc75e51002fb16658924cb8598e2ea6d7b7a44513
    reason: "A saved file still goes to a folder shared with the people in the conversation."
  - id: UC-TELEGRAM-REMIND
    cause: BR-QUIET-HOURS
    relationship: governed-by
    digest: sha256:25f1dd0876dd8332bce86fec71d1e41292b3f0b403d81afc57b1d5ce267dcd78
    cause-digest: sha256:01595f897d99182914dc80547eb7e0e82a3c0670cf93bbf7fb4034cbe70bbcb2
    reason: "The use case leaves what happens in quiet hours to BR-REMINDER-DELIVERY."
  - id: UC-TELEGRAM-REMIND
    cause: BR-REMINDER-DELIVERY
    relationship: governed-by
    digest: sha256:25f1dd0876dd8332bce86fec71d1e41292b3f0b403d81afc57b1d5ce267dcd78
    cause-digest: sha256:2501bef37723e57ffb0a0b010c0c45378463edb6dc7b4f6c72b43b481e9064d6
    reason: "The use case refers to this rule for quiet hours. Its steps, the late reminder after an outage and its failures stay true."
  - id: UC-ASK-ABOUT-THE-HOME
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:28bd4c5ef7012ce4833478d8f3b6b8d114f0565b010dae01cafd03a54ae2fb0e
    cause-digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    reason: "The exception is only about papers. Home readings keep the same audience checks."
  - id: UC-CONTROL-HOME-DEVICE
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:681da9459d7587186568cdf873128f503205e80b8917de3f23ec65654c39d00e
    cause-digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    reason: "The exception is only about papers. Who may act on a device does not change."
  - id: UC-DOCUMENTS-ASK-QUESTION
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:a94fbf6070cce60fa1bff72b7cbfe137bd3a585f88ba63ee2c976f74959ee35c
    cause-digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    reason: "The exception covers a notice that DomusMind starts, not the answer to a question."
  - id: UC-RECOVER-PLATFORM
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:dc7d6c68af66de3e76090091f22fc284b3855b1251dc06b89ed8bc3a945f7469
    cause-digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    reason: "The group is checked in the same way before it resumes."
  - id: UC-TELEGRAM-ASK
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:63949cc560c5382af851c2bef8426e0c0ade0fd26936e9d0e912f72444098e30
    cause-digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    reason: "An answer still leaves out what someone present may not read."
  - id: UC-TELEGRAM-CONFIGURE-JOB
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:ae7a7a6a0a869c234d6271513061d652bb01584304e5f3867727f864a6a36ef5
    cause-digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    reason: "The audience checks for a publication do not change. A publication gains no access to papers."
  - id: UC-TELEGRAM-IMPORT-DOCUMENT
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:1b87a67550acb7156dca62908a38b7af727437eddcde1a0d85876ad986c4f4e0
    cause-digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    reason: "The people in the conversation are checked in the same way before a file is saved."
  - id: UC-TELEGRAM-PAIR-GROUP
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
    cause-digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    reason: "How a manager pairs and reconciles the group does not change."
  - id: UC-TELEGRAM-REMIND
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:25f1dd0876dd8332bce86fec71d1e41292b3f0b403d81afc57b1d5ce267dcd78
    cause-digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    reason: "The audience checks before a reminder do not change."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    reason: "The checks of the sender and the audience before a change do not change."
  - id: UC-TELEGRAM-ASK
    cause: BR-TELEGRAM-DELIVERY
    relationship: governed-by
    digest: sha256:63949cc560c5382af851c2bef8426e0c0ade0fd26936e9d0e912f72444098e30
    cause-digest: sha256:d3f67a63b4d1980b2edc6880da858d38a0e68fd60f64cb76554739753687d507
    reason: "Sending an answer again keeps its 30-minute window, and an uncertain one is still not sent again."
  - id: UC-TELEGRAM-IMPORT-DOCUMENT
    cause: BR-TELEGRAM-DELIVERY
    relationship: governed-by
    digest: sha256:1b87a67550acb7156dca62908a38b7af727437eddcde1a0d85876ad986c4f4e0
    cause-digest: sha256:d3f67a63b4d1980b2edc6880da858d38a0e68fd60f64cb76554739753687d507
    reason: "A repeated message still saves one file. The new time limits are only for jobs and reminders."
  - id: UC-TELEGRAM-REMIND
    cause: BR-TELEGRAM-DELIVERY
    relationship: governed-by
    digest: sha256:25f1dd0876dd8332bce86fec71d1e41292b3f0b403d81afc57b1d5ce267dcd78
    cause-digest: sha256:d3f67a63b4d1980b2edc6880da858d38a0e68fd60f64cb76554739753687d507
    reason: "A late reminder is still sent once, only before its Plan starts, and never again after an uncertain result."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: BR-TELEGRAM-DELIVERY
    relationship: governed-by
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:d3f67a63b4d1980b2edc6880da858d38a0e68fd60f64cb76554739753687d507
    reason: "A repeated delivery still never repeats a change."
  - id: UC-TELEGRAM-CONFIGURE-JOB
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: governed-by
    digest: sha256:ae7a7a6a0a869c234d6271513061d652bb01584304e5f3867727f864a6a36ef5
    cause-digest: sha256:86bf4f204f82c5a986378c3cd9bb712e85273978619ca7a2434a951e6d72f820
    reason: "The manager still sees the next occurrence and the quiet-hours rules that apply before activating the job. The use case does not say what those rules are."
  - id: UC-MANAGE-WORK-TRIGGER
    cause: BR-TRIGGER-IS-NOT-PUBLICATION
    relationship: governed-by
    digest: sha256:399ce276b70612f2fb707d42a58e95cc60763f755e555047ae17139812868583
    cause-digest: sha256:f03f8cacecdc090221d79681b1438efc61cf2bea3ce3d63ef0bc736801b8f903
    reason: "The operator still previews, enables, pauses and retries in the same way."
  - id: SB-DOCUMENT-ANSWER-WITHHELD
    cause: BR-DOCUMENT-WHO-MAY-ASK
    relationship: illustrates
    digest: sha256:63dfe0d148ad04205c38c86c98ab9eb03eac3fa3962d7cff88a54c06248435bb
    cause-digest: sha256:a403a19de6cd71a7bcaefe7fc75e51002fb16658924cb8598e2ea6d7b7a44513
    reason: "The example is about an answer, which is still withheld when a reader is removed."
  - id: SB-DOCUMENT-SHARED-WITH-TWO
    cause: BR-DOCUMENT-WHO-MAY-ASK
    relationship: illustrates
    digest: sha256:ce17f33e68c97fee69a4b0b9bf3ae42fca0f48511f4aa4977301cb4ade16558c
    cause-digest: sha256:a403a19de6cd71a7bcaefe7fc75e51002fb16658924cb8598e2ea6d7b7a44513
    reason: "The example is about a question in the family group, which still finds nothing and does not say that the contract exists."
  - id: SB-QUIET-HOURS-EXCEPTION
    cause: BR-QUIET-HOURS
    relationship: illustrates
    digest: sha256:0933383aac109eb5d634d3650c566bd4ddbb9967a568d24dec415d3c6e7d4d09
    cause-digest: sha256:01595f897d99182914dc80547eb7e0e82a3c0670cf93bbf7fb4034cbe70bbcb2
    reason: "An adult's exception for one occasion works in the same way."
  - id: SB-REMINDER-PUBLISHED
    cause: BR-REMINDER-DELIVERY
    relationship: illustrates
    digest: sha256:9432ad8e81eb7354667a847b1e7da573c1dddb16480af5a8ea2170bd0c1e34f1
    cause-digest: sha256:2501bef37723e57ffb0a0b010c0c45378463edb6dc7b4f6c72b43b481e9064d6
    reason: "The reminder in the example falls at 15:00, outside quiet hours."
  - id: SB-TELEGRAM-CHANGED-AUDIENCE-STAYS-PAUSED
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: illustrates
    digest: sha256:7e2af18072243362657dab7b8046e6ee8153cf5f8ab4cd97bf5c45f40a61d056
    cause-digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    reason: "A changed group still stays paused."
  - id: SB-TELEGRAM-GROUP-READ
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: illustrates
    digest: sha256:0af9f082160a532a6f9c009584f1c877b08cb84d97d823ec6eb5e4c2bd628b4a
    cause-digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    reason: "The example is an Agenda answer. The exception is for a notice about a paper."
  - id: SB-TELEGRAM-OUTSIDER-PAUSE
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: illustrates
    digest: sha256:eec2c3d5f5eb9f2d1ff06e37075d24128733fd55a73a7abbf21c0b01e53eaf17
    cause-digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    reason: "An outsider still pauses everything, including notices."
  - id: SB-TELEGRAM-RESUMES-AFTER-OUTAGE
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: illustrates
    digest: sha256:0c951878c24ff49fc5731bb315e1f1be32c531cf0911fa1997ed3a7677fcc853
    cause-digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    reason: "The checks that let the group resume do not change."
  - id: SB-TELEGRAM-UNCERTAIN-DELIVERY
    cause: BR-TELEGRAM-DELIVERY
    relationship: illustrates
    digest: sha256:84c3ca12b313cfc67e23dd63e33d522081ed978912eddd554545bfa2fd8fb183
    cause-digest: sha256:d3f67a63b4d1980b2edc6880da858d38a0e68fd60f64cb76554739753687d507
    reason: "An uncertain send is still not repeated. The retry is only for an occurrence that did not run."
  - id: SB-TELEGRAM-DAILY-AGENDA
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: illustrates
    digest: sha256:f985f8adff463c6801b5881dfc527552f58ee4bbd300d0ee74762576608ff96c
    cause-digest: sha256:86bf4f204f82c5a986378c3cd9bb712e85273978619ca7a2434a951e6d72f820
    reason: "The example runs at 09:00, outside quiet hours and on time."
  - id: SB-NOTICE-PROPOSES
    cause: UC-TELEGRAM-GIVE-NOTICE
    relationship: illustrates
    digest: sha256:62cfc88a30a9579b47d159807d9131bd3620c1612e2365f38bcb9c10b98ecd99
    cause-digest: sha256:9b4d65d1b25f3251fcb7951785090609f663955c1bd2f9d2fec2a5e76b518d13
    reason: "The notice in the example comes from the shared Agenda and not from a paper."
  - id: SB-TELEGRAM-DAILY-AGENDA
    cause: UC-TELEGRAM-PUBLISH
    relationship: illustrates
    digest: sha256:f985f8adff463c6801b5881dfc527552f58ee4bbd300d0ee74762576608ff96c
    cause-digest: sha256:aa360614e29c6b9dea2fda727e7c1e84fbe0d1266fa115cd0c40e51d85929936
    reason: "The example is an occurrence on time, whose steps do not change."
  - id: SB-TELEGRAM-UNCERTAIN-DELIVERY
    cause: UC-TELEGRAM-PUBLISH
    relationship: illustrates
    digest: sha256:84c3ca12b313cfc67e23dd63e33d522081ed978912eddd554545bfa2fd8fb183
    cause-digest: sha256:aa360614e29c6b9dea2fda727e7c1e84fbe0d1266fa115cd0c40e51d85929936
    reason: "The occurrence in the example ran, so the manager's retry does not apply to it."
  - id: LC-FAMILY-ACTION-OFFER
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: transitions[].governed-by
    digest: sha256:68db3c3d98f1630d491762b711b99bf2c3dd45b9c4d93af7b56c0b3531a2eebd
    cause-digest: sha256:b87cd57c85c307a1273bda4e5c0b0076bdb6a0c7c5a662cc4e56a9e7c5632f3d
    reason: "An offer is still refused when the audience changed. Its states and transitions stay the same."
  - id: LC-WORK-TRIGGER
    cause: BR-TRIGGER-IS-NOT-PUBLICATION
    relationship: transitions[].governed-by
    digest: sha256:ed9596817a2a9efc410245f7e22e150b6c4c77588c328d925c197f43125fe81d
    cause-digest: sha256:f03f8cacecdc090221d79681b1438efc61cf2bea3ce3d63ef0bc736801b8f903
    reason: "Enabling and changing a trigger still need the same decisions. The person responsible can still retry what was missed."
---

## Problem

A review of the 153 business rules in force on 29 December 2026 found five places where the definition says two different things. Validation does not find them, because it checks links and not meaning.

1. **Papers that only some can open.** BR-DOCUMENT-WHO-MAY-ASK says that nobody learns that such a paper exists, with one exception for managers and children. BR-DOCUMENT-DATES-PROPOSED tells the family group its subject and date. BR-TELEGRAM-CLOSED-AUDIENCE also forbids it.
2. **Publications in quiet hours.** BR-QUIET-HOURS says that they wait until quiet hours end. BR-TELEGRAM-JOB-POLICY says that they are skipped and not delayed.
3. **Reminders in quiet hours.** BR-QUIET-HOURS says that they wait. BR-REMINDER-DELIVERY sends them just before quiet hours start.
4. **Retrying a missed publication.** BR-TELEGRAM-JOB-POLICY offers a retry for an occurrence more than 30 minutes late. BR-TELEGRAM-DELIVERY and UC-TELEGRAM-PUBLISH allow nothing after 30 minutes.
5. **Private Telegram conversations.** BR-TRIGGER-IS-NOT-PUBLICATION sends the result of a personal agent's job to its owner's private Telegram conversation, and then says that such a conversation cannot yet be linked to one person.

## Intended Product Outcome

1. The notice about a paper's date is a named exception in the rules on documents and on the Telegram audience. It gives the subject and the date only. Any question about the paper still finds nothing for whoever cannot open it.
2. A publication that falls in quiet hours waits until they end. It is prepared then, so that it does not arrive with old information. If quiet hours start before a publication could be sent, it waits in the same way. When another occurrence of the same job is due by then, only the newer one is sent.
3. A reminder that falls in quiet hours also waits until they end. If its Plan starts before that, or within the hour after, the reminder is sent just before quiet hours start. An adult can still choose its own time. BR-QUIET-HOURS states what happens to every kind of message.
4. A person can retry an occurrence that did not run, also after 30 minutes. The attempts of that retry have 30 minutes from the request. A family publication can be retried until the end of its day.
5. Telegram still does not deliver operator-only results. The rule says that this limit is only for them, and no longer describes what is built.

## Rationale

Three of these questions already had an answer from the owner, and the rest of the definition did not follow it. The owner discussed the other two on 29 December 2026: "Prefiero que se retrasen (reprogramen) y verlos que perdérmelos". They were open to debate or to a setting, and then accepted the behaviour described here. No setting is added: quiet hours can already be changed, and an adult can ask for an exception for one occasion.

| Contradiction | Where the answer comes from |
| --- | --- |
| 1 | Owner decision D47 in CHG-HOUSEHOLD-DOCUMENTS-AND-ANSWERS: dates in papers that only some can open "are announced in the family group anyway" |
| 2 | Owner, 29 December 2026: it waits, also when quiet hours cut short the attempts to send it, and only the newer of two occurrences of one job is sent. This replaces "skipped rather than delayed" in BR-TELEGRAM-JOB-POLICY |
| 3 | Owner, 29 December 2026: it waits, except when the Plan starts before quiet hours end or within the hour after. This replaces sending every one before quiet hours start |
| 4 | Owner decisions D14 and D87 in CHG-PLATFORM-AGENTS-AND-OPERATIONS: the person responsible is told and offered a retry. On 29 December 2026 the owner accepted the 30 minutes from the request and the end of the day |
| 5 | Owner decision of 25 December 2026 in CHG-NOTICES-THREAD-AND-OPERATOR-RESULTS: nothing in Telegram for operator-only results for now. That change left personal-agent publications as they were |

The end-of-day limit is only for family publications. BR-TRIGGER-IS-NOT-PUBLICATION gives the example of a Friday research job retried on Saturday, which stays valid.

## Affected Product Areas

- Household documents: who may learn from a paper.
- Chats and Telegram: quiet hours, notices, publications and delivery.
- Agents: where the result of a job goes.
- BR-DOCUMENT-DATES-PROPOSED and BR-AGENT-INITIATIVE keep their text. The other rules now agree with them.
- Downstream, not edited here: OpenSpec, architecture and design documents that cite the changed artifacts need their citations renewed after apply. `docs/architecture/08-crosscutting-concepts/telegram-safety-and-delivery.md` already records that the implementation does not offer the retry. The same document and `openspec/changes/issue-398-telegram-publications` close work in quiet hours as skipped, so they and the implementation need the new behaviour.

## Open Questions

None.

## Product Acceptance

- The car insurance is in a family folder that only two adults can open. The family group learns that it expires on 3 March. A child who asks there how much it costs learns nothing.
- A summary scheduled for 23:00 arrives at 08:00 with the information of that moment. So does one due at 21:50 that could not be sent before 22:00. If the same job is also due at 08:00, only one summary arrives.
- A reminder that falls at 07:00 arrives at 08:00 when the dentist is at 10:00, and just before 22:00 the evening before when the train leaves at 07:30. News of a Plan changed at 23:00 arrives after they end.
- The 09:00 summary did not run. The manager retries it at 11:00 and it is sent once. The next day it can no longer be retried.
- An operator-only result does not reach Telegram. A personal agent's result can reach its owner's private Telegram conversation.

## Out of Scope

- Two doubtful cases from the same review: whether remembering a fact is an immediate change under BR-FAMILY-ACTION-CONFIRMATION, and whether SB-TELEGRAM-DAILY-AGENDA should measure quiet hours in the household's time zone instead of the job's.
- Where a family publication appears in Chats, where every thread belongs to one member.
- Linking a private Telegram conversation to one person, and delivering operator-only results there.
- Accepting the rules that are still in draft. Each artifact keeps its status.
- Code, screens and delivery.
