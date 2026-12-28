---
id: CHG-PLATFORM-AGENTS-AND-OPERATIONS
type: product-change
title: "Agents that remember, help and stay under the family's control"
status: applied
base-revision: 463e228b5559766dfca06d2ec62eee2a14a97c54
operations:
  add:
    - ACT-AGENT-WORKLOAD
    - ACT-PLATFORM-OPERATOR
    - BC-AGENTS
    - BC-KNOWLEDGE
    - BR-AGENT-WORK-IS-GRANTED
    - BR-HOUSEHOLD-CONNECTIONS
    - BR-KNOWLEDGE-CLASSIFICATION
    - BR-MEMORY-IS-NOT-AUTHORITY
    - BR-NO-CIRCULAR-AUTOMATION
    - BR-OWL-SPEAKS
    - BR-PERSONAL-AGENT-LIMITS
    - BR-REMEMBERED-FACTS
    - BR-REMOVAL-SURVIVES-RESTORE
    - BR-SEARCH-ONLY-WITHIN-SCOPE
    - BR-SKILL-ACTIVATION
    - BR-STANDING-PERMISSION
    - BR-STOPPING-AGENTS
    - BR-TRIGGER-IS-NOT-PUBLICATION
    - BR-WEB-LOOKUP
    - FR-AGENT-COLLABORATION
    - FR-AGENT-GRANTS
    - FR-AGENT-MEMORY
    - FR-AGENT-SKILL-CHANGES
    - FR-HOUSEHOLD-KNOWLEDGE
    - FR-PERSONAL-AGENTS
    - FR-REMEMBERED-FACTS
    - FR-RETRIEVAL-READINESS
    - FR-STANDING-PERMISSIONS
    - FR-STOP-AGENTS
    - FR-WEB-LOOKUP
    - FR-WORK-TRIGGERS
    - LC-AGENT-SKILL
    - LC-WORK-TRIGGER
    - QR-AGENTS-HELP-AT-HOME
    - QR-KNOWLEDGE-RELEVANCE
    - TERM-AGENT-MEMORY
    - TERM-AGENT-SKILL
    - TERM-FAMILY-AGENT
    - TERM-HOUSEHOLD-CONTACT
    - TERM-NAMED-AGENT-GRANT
    - TERM-PERSONAL-AGENT
    - TERM-REMEMBERED-FACT
    - TERM-STANDING-PERMISSION
    - TERM-WORK-TRIGGER
    - UC-ASK-WHAT-THE-FAMILY-KNOWS
    - UC-CHANGE-AGENT-SKILL
    - UC-CONTINUE-AGENT-WORK
    - UC-CREATE-PERSONAL-AGENT
    - UC-GIVE-STANDING-PERMISSION
    - UC-GRANT-AGENT-ACCESS
    - UC-MANAGE-REMEMBERED-FACTS
    - UC-MANAGE-WORK-TRIGGER
    - UC-STOP-AGENTS
  modify:
    - BC-CHATS
    - BR-AGENT-INITIATIVE
    - BR-CALENDAR-WHO-PLANS-FOR-WHOM
    - BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
    - BR-FAMILY-ACTION-CONFIRMATION
    - BR-HOUSEHOLD-CONTENT-PROCESSING
    - BR-TELEGRAM-CONVERSATIONS
    - BR-TELEGRAM-JOB-POLICY
    - CON-PRODUCT-CURRENT-SCOPE
    - CON-PRODUCT-NO-MAGIC-AUTOMATION
    - CON-PRODUCT-NON-GOALS
    - FR-CHAT-ASK-ASSISTANT
    - FR-SHEPHERD-CHILD-AGENDA
    - FR-TELEGRAM-NOTICES
    - FR-TELEGRAM-REPLY
    - QR-TELEGRAM-PRIVACY
    - SB-NOTICE-PROPOSES
    - TERM-TELEGRAM-ATTRIBUTION
    - TERM-TELEGRAM-CONVERSATION
    - TERM-TELEGRAM-GROUP-ANSWER
    - UC-AUTHORIZE-SHEPHERD-CHILD-AGENDA
    - UC-TELEGRAM-ASK
    - UC-TELEGRAM-GIVE-NOTICE
  remove: []
unaffected:
  - id: BR-AGENDA-ANSWER
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:7e9128888cbcd196f7d50716110d78ab7e083d38a2afa12d97f73ea88ecb8afb
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: BR-DIRECT-READS-WITHOUT-AGENTS
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:a124370a89f73ff092d68fceb5482c7b289b968b47470dbaf138b7062122e726
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: BR-INTERPRETATION-HAS-NO-AUTHORITY
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:02ff17a9d19385f9c80a3d4eac524f95c4268256f9789689ce9eeaa73fcb2d84
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: BR-QUIET-HOURS
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:d0aa17e3f518b521db1cbb6dd399f564b46c0aef59f6cebf9cccb9a083ca473a
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: BR-RECENT-MESSAGES
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:f39f0ea656865a66efd543d6918947fb7c9cd7de22940ab781cdc20184688ef7
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Recent messages still start nothing and create no memory. Remembered facts come only from what is said to an agent (D58)."
  - id: BR-REMINDER-DELIVERY
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:1f04b76fb843860ae0446e570e75dfc5466dcd0ba10375364df63d9047dd36f0
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Plan reminders still go to the family group. A personal agent's private messages are not Plan reminders."
  - id: BR-TELEGRAM-CLOSED-AUDIENCE
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: BR-TELEGRAM-DELIVERY
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:cb8badd2dc86a2bd46c3ae3b7a51bf861f7cac7264fce8824f9edf5fa1934c9d
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: BC-CALENDAR
    cause: BR-CALENDAR-WHO-PLANS-FOR-WHOM
    relationship: applies-to
    digest: sha256:a365941e30ed9ca7e5a897db9bfbf057484fb0f87caa0c7a2dc4fdb1275c771f
    cause-digest: sha256:709bc5270f888ab20ef2f4a603f36c98a0b2d9cc19ba5439ad8479deaf6ede55
    reason: "The new exception only removes the per-Plan confirmation under a standing permission. Who may plan for whom, and who is told, are unchanged."
  - id: BC-FAMILY
    cause: BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
    relationship: applies-to
    digest: sha256:1b48c9a4b2eba0dfb34314f7afbe1b5801e4f8c41e0ab5a586a9e7da57f7ee4f
    cause-digest: sha256:6777f5ee5337b761a5698d1ad6bc40290286b96a471a64ecb2dd5bf887f3ac18
    reason: "The rule now also covers a child's personal agents and what they remember. What managers may read here, and that the child is told, are unchanged."
  - scope: product
    cause: CON-PRODUCT-CURRENT-SCOPE
    relationship: applies-to
    cause-digest: sha256:ccb930a3bc6bba4de9538ab5d46424c5c2b8941982f57230df2aebff4b4dae4e
    reason: "Only the isolation of Telegram conversations gains the remembered-facts exception. Every other inclusion and limit of the scope is unchanged."
  - id: BC-CALENDAR
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:a365941e30ed9ca7e5a897db9bfbf057484fb0f87caa0c7a2dc4fdb1275c771f
    cause-digest: sha256:0921973adcf71492802dde1b34abab7b538624f599682fc2512d4ddabbb1f22a
    reason: "A standing permission is still an adult's decision, visible and withdrawable. Nothing in this context changes without a person deciding."
  - id: BC-FAMILY
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:1b48c9a4b2eba0dfb34314f7afbe1b5801e4f8c41e0ab5a586a9e7da57f7ee4f
    cause-digest: sha256:0921973adcf71492802dde1b34abab7b538624f599682fc2512d4ddabbb1f22a
    reason: "A standing permission is still an adult's decision, visible and withdrawable. Nothing in this context changes without a person deciding."
  - id: BC-LISTS
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    cause-digest: sha256:0921973adcf71492802dde1b34abab7b538624f599682fc2512d4ddabbb1f22a
    reason: "A standing permission is still an adult's decision, visible and withdrawable. Nothing in this context changes without a person deciding."
  - id: BC-MEAL-PLANNING
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:bb3de4faf9d7ae3434d0db4180f005236ef81bc3ab84875aaa364e97ac3e66bd
    cause-digest: sha256:0921973adcf71492802dde1b34abab7b538624f599682fc2512d4ddabbb1f22a
    reason: "A standing permission is still an adult's decision, visible and withdrawable. Nothing in this context changes without a person deciding."
  - id: BC-RESPONSIBILITIES
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:031c9bd3da1ee33bb97c7f5b66f5d37827db17703653d1b00013680d61c55e58
    cause-digest: sha256:0921973adcf71492802dde1b34abab7b538624f599682fc2512d4ddabbb1f22a
    reason: "A standing permission is still an adult's decision, visible and withdrawable. Nothing in this context changes without a person deciding."
  - id: BC-TASKS
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:30abcef1a1eaa3f38dfcb0ada4d54bb3a4f83b4b9c50f1ae3d68b0faa4f835d3
    cause-digest: sha256:0921973adcf71492802dde1b34abab7b538624f599682fc2512d4ddabbb1f22a
    reason: "A standing permission is still an adult's decision, visible and withdrawable. Nothing in this context changes without a person deciding."
  - scope: product
    cause: CON-PRODUCT-NON-GOALS
    relationship: applies-to
    cause-digest: sha256:a192bbe575ba5ee708703220fbc4f25d5bd7f8243475b28880bca3804cc3e2bb
    reason: "Only personal agents and changes that a person allowed are added. The other non-goals are unchanged."
  - id: UC-TELEGRAM-CONFIGURE-JOB
    cause: QR-TELEGRAM-PRIVACY
    relationship: applies-to
    digest: sha256:ae7a7a6a0a869c234d6271513061d652bb01584304e5f3867727f864a6a36ef5
    cause-digest: sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba
    reason: "The requirement only adds that remembered facts follow BR-REMEMBERED-FACTS. What this use case keeps from Telegram, and for how long, is unchanged."
  - id: UC-TELEGRAM-PAIR-GROUP
    cause: QR-TELEGRAM-PRIVACY
    relationship: applies-to
    digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
    cause-digest: sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba
    reason: "The requirement only adds that remembered facts follow BR-REMEMBERED-FACTS. What this use case keeps from Telegram, and for how long, is unchanged."
  - id: UC-TELEGRAM-PUBLISH
    cause: QR-TELEGRAM-PRIVACY
    relationship: applies-to
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba
    reason: "The requirement only adds that remembered facts follow BR-REMEMBERED-FACTS. What this use case keeps from Telegram, and for how long, is unchanged."
  - id: UC-TELEGRAM-REMIND
    cause: QR-TELEGRAM-PRIVACY
    relationship: applies-to
    digest: sha256:25f1dd0876dd8332bce86fec71d1e41292b3f0b403d81afc57b1d5ce267dcd78
    cause-digest: sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba
    reason: "The requirement only adds that remembered facts follow BR-REMEMBERED-FACTS. What this use case keeps from Telegram, and for how long, is unchanged."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: QR-TELEGRAM-PRIVACY
    relationship: applies-to
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba
    reason: "The requirement only adds that remembered facts follow BR-REMEMBERED-FACTS. What this use case keeps from Telegram, and for how long, is unchanged."
  - id: UC-TELEGRAM-START-CONVERSATION
    cause: QR-TELEGRAM-PRIVACY
    relationship: applies-to
    digest: sha256:0b25e16abbd9815b29eb0dc17951787f3158fab8284420872be13861cf9ef040
    cause-digest: sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba
    reason: "Members still choose which agents take part. Personal agents never join these conversations (D56)."
  - id: QR-ASSISTANT-PROVIDER-PRIVACY
    cause: UC-TELEGRAM-ASK
    relationship: applies-to
    digest: sha256:53c54e57872a7a64589fc061ad86f73f462ff8e234652657ed0b76d068c86b1d
    cause-digest: sha256:63949cc560c5382af851c2bef8426e0c0ade0fd26936e9d0e912f72444098e30
    reason: "The use case now answers as Owl and lets remembered facts cross between conversations. This artifact depends on neither the answering name nor that exception."
  - id: QR-FAMILY-REQUEST-RELIABILITY
    cause: UC-TELEGRAM-ASK
    relationship: applies-to
    digest: sha256:8ba67fa29bb0708cd466f62f5a097462e3a1620566fcaf424f8f989eacbc6ab4
    cause-digest: sha256:63949cc560c5382af851c2bef8426e0c0ade0fd26936e9d0e912f72444098e30
    reason: "The use case now answers as Owl and lets remembered facts cross between conversations. This artifact depends on neither the answering name nor that exception."
  - id: UC-ASSISTANT-CONFIGURE-PROVIDERS
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:4368dc7f90d60dfc87ce6d3313e2865ec897854ece9e4cbc1f064356c53a4820
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: UC-CHAT-ASK-ASSISTANT
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:e66df42eb85e087fea2b76508e54a34508dd8ac39bbefc902e9d03a6a7faf19d
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: UC-CHAT-USE-CONVERSATIONS
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:12e1a2b26668e20638db0d364e57ee0c210b5a26c23c99bab55fcbdd7e51f2c2
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: UC-TELEGRAM-CONFIGURE-JOB
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:ae7a7a6a0a869c234d6271513061d652bb01584304e5f3867727f864a6a36ef5
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: UC-TELEGRAM-PAIR-GROUP
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: UC-TELEGRAM-PUBLISH
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: UC-TELEGRAM-REMIND
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:25f1dd0876dd8332bce86fec71d1e41292b3f0b403d81afc57b1d5ce267dcd78
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: UC-TELEGRAM-START-CONVERSATION
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:0b25e16abbd9815b29eb0dc17951787f3158fab8284420872be13861cf9ef040
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Members still choose which agents take part. Personal agents never join these conversations (D56)."
  - id: TERM-ASSISTANT-PROVIDER-TARGET
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:e451a68c6cc7a820b44f778d51cae4247627c80ea31a0a3bc3e4b92af69829cd
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: TERM-ASSISTANT-RESPONSE
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:8db4bfbdfe4527ccf64f2b791163fd563787dac8d098766655eba3f8816d13a7
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "A response in the web app still names the agent that produced it, because the web app shows the agents (D52)."
  - id: TERM-CHAT-MESSAGE
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:38f6565f9927a43bcd3c6da52be95191a64d5421fdaecd8429c2e9eaacadda4c
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: TERM-CHAT-THREAD
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:2202944c0ede90363e4e2c091c408d3e0d8229e748bb56939d47579ac5f46318
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: TERM-CURRENT-LIST
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:34906d46c85d7e7f98e59a327513df7c0ac6cd98d6ddd6c9eac3f97a23c46c40
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: TERM-FAMILY-ACTION-OFFER
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:3eebfe13dda8d98033f0ac75ce7dc6c7afc1077da23dcfcdc6ebd537625e2ccb
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: TERM-FAMILY-ACTION-POLICY
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:136e1da3da47ba2190860e19bf0b61c29eedb981edb8c18a6beba1d1ccb6cd3a
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: TERM-RECENT-MESSAGES
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:422da20d5bf21dcce6a2917ced6fc35e86269c2c75a31191d08ac5907ce8f2ec
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: TERM-TELEGRAM-AUTOMATED-PUBLICATION
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:0b80907e3a229f1e38c1d87c59fc2ddb5be44922fe9ac7cce2c5189959e9dfdb
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: TERM-TELEGRAM-BOT-IDENTITY
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:04ec63cba2ff4a52b9856c217609d7196ef1a99758a64fc62bcd1ec466e7124f
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: TERM-TELEGRAM-DELIVERY-OUTCOME
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:57a7ebd83f1d9fdea0c545d6a65413e4b22f5f312163c4570329a55ac0f2267a
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: TERM-TELEGRAM-EXPLICIT-MENTION
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:3dee848153d05168cafc33ad471688635e63a130ede989a6737d51893a4df688
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: TERM-TELEGRAM-FAMILY-GROUP
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:ef2d427deb7beebc69409a292cb9ae9181cf49ba4a4ad3668d45cdd460ba2c94
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: TERM-TELEGRAM-JOB-AUTHORIZATION
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:9925794b1be6696a5f5ac1cd2fe8c54182f1c4da36b0c5202bfa7e4b57d92611
    cause-digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    reason: "Chats adds Owl as the one voice of the family agents, remembered facts and standing permissions. This artifact stays in Chats and states nothing that those additions change."
  - id: FR-TELEGRAM-HOUSEHOLD-ACTIONS
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: derived-from
    digest: sha256:0309ce7bcc8e77918ca0b5b799eb6ea730468c6331251842f480c65d03eef0b2
    cause-digest: sha256:e6bcf273fe53807fd6ab97358768b94204e2045b77a54464127459a7b64d1f1b
    reason: "The new exception covers only changes that an adult allowed in advance. Requests, their confirmation, expiry, Undo and repetition stay as described here."
  - id: FR-TELEGRAM-CONVERSATIONS
    cause: BR-TELEGRAM-CONVERSATIONS
    relationship: derived-from
    digest: sha256:951711429dea5e19ae334836c24c0bace8a36a4e985f309a2d194e1dfc021f05
    cause-digest: sha256:964b4ff1137025924ec1df635264149428db2031b36ed06cd8fdf148ef19caff
    reason: "The rule adds remembered facts and personal agents' private messages. What was asked, answered or recently said still stays in its conversation, which is all this artifact relies on."
  - id: FR-TELEGRAM-PUBLICATION
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: derived-from
    digest: sha256:d89273880eade987c12a5f2c08bde042de09c5c1b6a08ab9bf89f199a79af353
    cause-digest: sha256:e46cac42fd8d700ab1ab8c3981e5cddab3c02babf995978f71f66213768232e4
    reason: "An overdue occurrence is still skipped without backlog replay. The rule only adds that the manager is told and can retry it once, after every check again. This artifact stays true."
  - id: FR-TELEGRAM-RESUME-AFTER-OUTAGE
    cause: UC-TELEGRAM-ASK
    relationship: derived-from
    digest: sha256:76628546d6bd284cc189ec2edb5462f762b4852c3c973ec10d19b2fefc7096f6
    cause-digest: sha256:63949cc560c5382af851c2bef8426e0c0ade0fd26936e9d0e912f72444098e30
    reason: "The use case now answers as Owl and lets remembered facts cross between conversations. This artifact depends on neither the answering name nor that exception."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: BR-CALENDAR-WHO-PLANS-FOR-WHOM
    relationship: governed-by
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:709bc5270f888ab20ef2f4a603f36c98a0b2d9cc19ba5439ad8479deaf6ede55
    reason: "The new exception only removes the per-Plan confirmation under a standing permission. Who may plan for whom, and who is told, are unchanged."
  - id: UC-AGENDA-VIEW-MEMBER-AGENDA
    cause: BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
    relationship: governed-by
    digest: sha256:f78dde4ce1b2758c6d786113e7b59d2df971ad8fbf2d36afa7d57009987b2a9b
    cause-digest: sha256:6777f5ee5337b761a5698d1ad6bc40290286b96a471a64ecb2dd5bf887f3ac18
    reason: "The rule now also covers a child's personal agents and what they remember. What managers may read here, and that the child is told, are unchanged."
  - id: UC-LISTS-MAKE-LIST-PRIVATE
    cause: BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
    relationship: governed-by
    digest: sha256:ac71fb9e5bdf4e64c753b3e4e4b59cc3fd39741a71b36e75f58e944c6581c4f3
    cause-digest: sha256:6777f5ee5337b761a5698d1ad6bc40290286b96a471a64ecb2dd5bf887f3ac18
    reason: "The rule now also covers a child's personal agents and what they remember. What managers may read here, and that the child is told, are unchanged."
  - id: UC-CHAT-ASK-ASSISTANT
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: governed-by
    digest: sha256:e66df42eb85e087fea2b76508e54a34508dd8ac39bbefc902e9d03a6a7faf19d
    cause-digest: sha256:e6bcf273fe53807fd6ab97358768b94204e2045b77a54464127459a7b64d1f1b
    reason: "The new exception covers only changes that an adult allowed in advance. Requests, their confirmation, expiry, Undo and repetition stay as described here."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: governed-by
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:e6bcf273fe53807fd6ab97358768b94204e2045b77a54464127459a7b64d1f1b
    reason: "The new exception covers only changes that an adult allowed in advance. Requests, their confirmation, expiry, Undo and repetition stay as described here."
  - id: UC-CHAT-ASK-ASSISTANT
    cause: BR-HOUSEHOLD-CONTENT-PROCESSING
    relationship: governed-by
    digest: sha256:e66df42eb85e087fea2b76508e54a34508dd8ac39bbefc902e9d03a6a7faf19d
    cause-digest: sha256:e4b8dd259463b3e22d475fca4b3b6b6fb073cf02ae90750278a31a6082ceca65
    reason: "The rule only adds that a remembered fact is a short statement members can see and remove. How this use case processes household content is unchanged."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: BR-HOUSEHOLD-CONTENT-PROCESSING
    relationship: governed-by
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:e4b8dd259463b3e22d475fca4b3b6b6fb073cf02ae90750278a31a6082ceca65
    reason: "The rule only adds that a remembered fact is a short statement members can see and remove. How this use case processes household content is unchanged."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: BR-TELEGRAM-CONVERSATIONS
    relationship: governed-by
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:964b4ff1137025924ec1df635264149428db2031b36ed06cd8fdf148ef19caff
    reason: "The rule adds remembered facts and personal agents' private messages. What was asked, answered or recently said still stays in its conversation, which is all this artifact relies on."
  - id: UC-TELEGRAM-START-CONVERSATION
    cause: BR-TELEGRAM-CONVERSATIONS
    relationship: governed-by
    digest: sha256:0b25e16abbd9815b29eb0dc17951787f3158fab8284420872be13861cf9ef040
    cause-digest: sha256:964b4ff1137025924ec1df635264149428db2031b36ed06cd8fdf148ef19caff
    reason: "Members still choose which agents take part. Personal agents never join these conversations (D56)."
  - id: UC-TELEGRAM-CONFIGURE-JOB
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: governed-by
    digest: sha256:ae7a7a6a0a869c234d6271513061d652bb01584304e5f3867727f864a6a36ef5
    cause-digest: sha256:e46cac42fd8d700ab1ab8c3981e5cddab3c02babf995978f71f66213768232e4
    reason: "An overdue occurrence is still skipped without backlog replay. The rule only adds that the manager is told and can retry it once, after every check again. This artifact stays true."
  - id: UC-TELEGRAM-PUBLISH
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: governed-by
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:e46cac42fd8d700ab1ab8c3981e5cddab3c02babf995978f71f66213768232e4
    reason: "An overdue occurrence is still skipped without backlog replay. The rule only adds that the manager is told and can retry it once, after every check again. This artifact stays true."
  - id: SB-CHILD-CANNOT-CANCEL-PARENTS-PLAN
    cause: BR-CALENDAR-WHO-PLANS-FOR-WHOM
    relationship: illustrates
    digest: sha256:7329a00460bb9ae475fde7780c1a3ef0537e5fe9a9f197ea369985823d033c83
    cause-digest: sha256:709bc5270f888ab20ef2f4a603f36c98a0b2d9cc19ba5439ad8479deaf6ede55
    reason: "The new exception only removes the per-Plan confirmation under a standing permission. Who may plan for whom, and who is told, are unchanged."
  - id: SB-PLAN-FOR-SOMEONE-ELSE
    cause: BR-CALENDAR-WHO-PLANS-FOR-WHOM
    relationship: illustrates
    digest: sha256:69f6aac9314789627339cdf7efc90bef8c44f7e3399f3860b3636974c06a6f73
    cause-digest: sha256:709bc5270f888ab20ef2f4a603f36c98a0b2d9cc19ba5439ad8479deaf6ede55
    reason: "The new exception only removes the per-Plan confirmation under a standing permission. Who may plan for whom, and who is told, are unchanged."
  - id: SB-FAMILY-ACTION-EXPIRED
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: illustrates
    digest: sha256:8b49f448b6b89f2e08aa7b5f74ab0718b25893a2590a8d8468a49df5221b3249
    cause-digest: sha256:e6bcf273fe53807fd6ab97358768b94204e2045b77a54464127459a7b64d1f1b
    reason: "The new exception covers only changes that an adult allowed in advance. Requests, their confirmation, expiry, Undo and repetition stay as described here."
  - id: SB-FAMILY-ACTION-OTHER-MEMBER
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: illustrates
    digest: sha256:54467261da0f94589cf0b6170471dcd54df6cee2939cf5202e8098204928fb61
    cause-digest: sha256:e6bcf273fe53807fd6ab97358768b94204e2045b77a54464127459a7b64d1f1b
    reason: "The new exception covers only changes that an adult allowed in advance. Requests, their confirmation, expiry, Undo and repetition stay as described here."
  - id: SB-FAMILY-ACTION-OVERLAP
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: illustrates
    digest: sha256:fe6caaf2de58fe6d74cee0d2c2622cb6dc8fada515a17b9bf646dbba70f58729
    cause-digest: sha256:e6bcf273fe53807fd6ab97358768b94204e2045b77a54464127459a7b64d1f1b
    reason: "The new exception covers only changes that an adult allowed in advance. Requests, their confirmation, expiry, Undo and repetition stay as described here."
  - id: SB-FAMILY-ACTION-REPEATED
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: illustrates
    digest: sha256:ff738a94a2d5cecdf9f23e92cdf27028f60923662dcb9984baf19bab01331ca8
    cause-digest: sha256:e6bcf273fe53807fd6ab97358768b94204e2045b77a54464127459a7b64d1f1b
    reason: "The new exception covers only changes that an adult allowed in advance. Requests, their confirmation, expiry, Undo and repetition stay as described here."
  - id: SB-FAMILY-SHOPPING-IMMEDIATE
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: illustrates
    digest: sha256:5918e4156f78117eee1b908e670791b13fb668ee5ad916a9dd2113c9d89d3316
    cause-digest: sha256:e6bcf273fe53807fd6ab97358768b94204e2045b77a54464127459a7b64d1f1b
    reason: "The new exception covers only changes that an adult allowed in advance. Requests, their confirmation, expiry, Undo and repetition stay as described here."
  - id: SB-FAMILY-SHOPPING-UNDO
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: illustrates
    digest: sha256:9ff8144ddbe1ac2985dddaf5ad62e14b0cdb1436f72d3efe3fe622fd32bd4bc5
    cause-digest: sha256:e6bcf273fe53807fd6ab97358768b94204e2045b77a54464127459a7b64d1f1b
    reason: "The new exception covers only changes that an adult allowed in advance. Requests, their confirmation, expiry, Undo and repetition stay as described here."
  - id: SB-FAMILY-SHOPPING-UNDO-CHANGED
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: illustrates
    digest: sha256:2f2e5c6bbad343de631e94093b07e914773892fb252ec220ce5eee6b867aecca
    cause-digest: sha256:e6bcf273fe53807fd6ab97358768b94204e2045b77a54464127459a7b64d1f1b
    reason: "The new exception covers only changes that an adult allowed in advance. Requests, their confirmation, expiry, Undo and repetition stay as described here."
  - id: SB-CONVERSATION-STAYS-APART
    cause: BR-TELEGRAM-CONVERSATIONS
    relationship: illustrates
    digest: sha256:2a3c1cede449c53f7e60b83b1eb11d2423395fbb47c5daf627d8df772f45b0f1
    cause-digest: sha256:964b4ff1137025924ec1df635264149428db2031b36ed06cd8fdf148ef19caff
    reason: "The rule adds remembered facts and personal agents' private messages. What was asked, answered or recently said still stays in its conversation, which is all this artifact relies on."
  - id: SB-TELEGRAM-DAILY-AGENDA
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: illustrates
    digest: sha256:f985f8adff463c6801b5881dfc527552f58ee4bbd300d0ee74762576608ff96c
    cause-digest: sha256:e46cac42fd8d700ab1ab8c3981e5cddab3c02babf995978f71f66213768232e4
    reason: "An overdue occurrence is still skipped without backlog replay. The rule only adds that the manager is told and can retry it once, after every check again. This artifact stays true."
  - id: SB-AGENT-LOOKS-BACK
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:c512a364afa29de4c00bae8498db91d88352ac0b841a1b5bc5435d16f3170f93
    cause-digest: sha256:63949cc560c5382af851c2bef8426e0c0ade0fd26936e9d0e912f72444098e30
    reason: "The use case now answers as Owl and lets remembered facts cross between conversations. This artifact depends on neither the answering name nor that exception."
  - id: SB-TELEGRAM-ACTION-TO-INBOX
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:0e597f4ff74f248446f30da58e00fedb23b5ee573c6b1ccf6e367b2464a148b8
    cause-digest: sha256:63949cc560c5382af851c2bef8426e0c0ade0fd26936e9d0e912f72444098e30
    reason: "The use case now answers as Owl and lets remembered facts cross between conversations. This artifact depends on neither the answering name nor that exception."
  - id: SB-TELEGRAM-CHANGED-AUDIENCE-STAYS-PAUSED
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:7e2af18072243362657dab7b8046e6ee8153cf5f8ab4cd97bf5c45f40a61d056
    cause-digest: sha256:63949cc560c5382af851c2bef8426e0c0ade0fd26936e9d0e912f72444098e30
    reason: "The use case now answers as Owl and lets remembered facts cross between conversations. This artifact depends on neither the answering name nor that exception."
  - id: SB-TELEGRAM-GROUP-READ
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:0af9f082160a532a6f9c009584f1c877b08cb84d97d823ec6eb5e4c2bd628b4a
    cause-digest: sha256:63949cc560c5382af851c2bef8426e0c0ade0fd26936e9d0e912f72444098e30
    reason: "The use case now answers as Owl and lets remembered facts cross between conversations. This artifact depends on neither the answering name nor that exception."
  - id: SB-TELEGRAM-ORDINARY-MESSAGE
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:9d1541cecda8115f30022ac911281e6b00b12c4cee8422fed4248dca937ad20c
    cause-digest: sha256:63949cc560c5382af851c2bef8426e0c0ade0fd26936e9d0e912f72444098e30
    reason: "The use case now answers as Owl and lets remembered facts cross between conversations. This artifact depends on neither the answering name nor that exception."
  - id: SB-TELEGRAM-RESUMES-AFTER-OUTAGE
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:0c951878c24ff49fc5731bb315e1f1be32c531cf0911fa1997ed3a7677fcc853
    cause-digest: sha256:63949cc560c5382af851c2bef8426e0c0ade0fd26936e9d0e912f72444098e30
    reason: "The use case now answers as Owl and lets remembered facts cross between conversations. This artifact depends on neither the answering name nor that exception."
  - id: JRN-FAMILY-SHOP-FROM-THE-GROUP
    cause: UC-TELEGRAM-ASK
    relationship: steps[].use-case
    digest: sha256:a91b2146c9285db65918b221477d36fc2e8f4a7942e83d47e1539c87c305ae60
    cause-digest: sha256:63949cc560c5382af851c2bef8426e0c0ade0fd26936e9d0e912f72444098e30
    reason: "The use case now answers as Owl and lets remembered facts cross between conversations. This artifact depends on neither the answering name nor that exception."
  - id: LC-FAMILY-ACTION-OFFER
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: transitions[].governed-by
    digest: sha256:68db3c3d98f1630d491762b711b99bf2c3dd45b9c4d93af7b56c0b3531a2eebd
    cause-digest: sha256:e6bcf273fe53807fd6ab97358768b94204e2045b77a54464127459a7b64d1f1b
    reason: "The new exception covers only changes that an adult allowed in advance. Requests, their confirmation, expiry, Undo and repetition stay as described here."
  - id: BR-TELEGRAM-DELIVERY
    cause: TERM-TELEGRAM-ATTRIBUTION
    relationship: uses-terms
    digest: sha256:cb8badd2dc86a2bd46c3ae3b7a51bf861f7cac7264fce8824f9edf5fa1934c9d
    cause-digest: sha256:d61eacfaf677f5b607b89a0e95faf2d6dad502d467841cb8d85144da09456365
    reason: "Owl now signs for the family agents. This artifact uses attribution without depending on which name is shown."
  - id: TERM-TELEGRAM-AUTOMATED-PUBLICATION
    cause: TERM-TELEGRAM-ATTRIBUTION
    relationship: uses-terms
    digest: sha256:0b80907e3a229f1e38c1d87c59fc2ddb5be44922fe9ac7cce2c5189959e9dfdb
    cause-digest: sha256:d61eacfaf677f5b607b89a0e95faf2d6dad502d467841cb8d85144da09456365
    reason: "Owl now signs for the family agents. This artifact uses attribution without depending on which name is shown."
  - id: UC-TELEGRAM-PUBLISH
    cause: TERM-TELEGRAM-ATTRIBUTION
    relationship: uses-terms
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:d61eacfaf677f5b607b89a0e95faf2d6dad502d467841cb8d85144da09456365
    reason: "Owl now signs for the family agents. This artifact uses attribution without depending on which name is shown."
  - id: BR-DOCUMENT-SAVE-FROM-GROUP
    cause: TERM-TELEGRAM-CONVERSATION
    relationship: uses-terms
    digest: sha256:f4a44cf13448b5747478d99f58d406f92ff74bfafcb5b31dc5b549a42e67091f
    cause-digest: sha256:0abe3bddfbd24bf44597910eeabee0b4e02dbc1da26cb72f1e19c889344b2958
    reason: "The term only adds that a personal agent writes to its owner in private. This artifact uses the term for the conversation and its audience, which are unchanged."
  - id: FR-TELEGRAM-CONVERSATIONS
    cause: TERM-TELEGRAM-CONVERSATION
    relationship: uses-terms
    digest: sha256:951711429dea5e19ae334836c24c0bace8a36a4e985f309a2d194e1dfc021f05
    cause-digest: sha256:0abe3bddfbd24bf44597910eeabee0b4e02dbc1da26cb72f1e19c889344b2958
    reason: "The term only adds that a personal agent writes to its owner in private. This artifact uses the term for the conversation and its audience, which are unchanged."
  - id: FR-TELEGRAM-RESUME-AFTER-OUTAGE
    cause: TERM-TELEGRAM-CONVERSATION
    relationship: uses-terms
    digest: sha256:76628546d6bd284cc189ec2edb5462f762b4852c3c973ec10d19b2fefc7096f6
    cause-digest: sha256:0abe3bddfbd24bf44597910eeabee0b4e02dbc1da26cb72f1e19c889344b2958
    reason: "The term only adds that a personal agent writes to its owner in private. This artifact uses the term for the conversation and its audience, which are unchanged."
  - id: SB-CONVERSATION-STAYS-APART
    cause: TERM-TELEGRAM-CONVERSATION
    relationship: uses-terms
    digest: sha256:2a3c1cede449c53f7e60b83b1eb11d2423395fbb47c5daf627d8df772f45b0f1
    cause-digest: sha256:0abe3bddfbd24bf44597910eeabee0b4e02dbc1da26cb72f1e19c889344b2958
    reason: "The term only adds that a personal agent writes to its owner in private. This artifact uses the term for the conversation and its audience, which are unchanged."
  - id: TERM-RECENT-MESSAGES
    cause: TERM-TELEGRAM-CONVERSATION
    relationship: uses-terms
    digest: sha256:422da20d5bf21dcce6a2917ced6fc35e86269c2c75a31191d08ac5907ce8f2ec
    cause-digest: sha256:0abe3bddfbd24bf44597910eeabee0b4e02dbc1da26cb72f1e19c889344b2958
    reason: "The term only adds that a personal agent writes to its owner in private. This artifact uses the term for the conversation and its audience, which are unchanged."
  - id: UC-TELEGRAM-START-CONVERSATION
    cause: TERM-TELEGRAM-CONVERSATION
    relationship: uses-terms
    digest: sha256:0b25e16abbd9815b29eb0dc17951787f3158fab8284420872be13861cf9ef040
    cause-digest: sha256:0abe3bddfbd24bf44597910eeabee0b4e02dbc1da26cb72f1e19c889344b2958
    reason: "Members still choose which agents take part. Personal agents never join these conversations (D56)."
  - id: BR-AGENDA-ANSWER
    cause: TERM-TELEGRAM-GROUP-ANSWER
    relationship: uses-terms
    digest: sha256:7e9128888cbcd196f7d50716110d78ab7e083d38a2afa12d97f73ea88ecb8afb
    cause-digest: sha256:483abaa9331b0540e1866a559001733887f7df5cc57bc799c25634440cf0b5bd
    reason: "Owl now gives the group's answers. The reads and examples here do not name the answering agent."
  - id: SB-TELEGRAM-ACTION-TO-INBOX
    cause: TERM-TELEGRAM-GROUP-ANSWER
    relationship: uses-terms
    digest: sha256:0e597f4ff74f248446f30da58e00fedb23b5ee573c6b1ccf6e367b2464a148b8
    cause-digest: sha256:483abaa9331b0540e1866a559001733887f7df5cc57bc799c25634440cf0b5bd
    reason: "Owl now gives the group's answers. The reads and examples here do not name the answering agent."
  - id: SB-TELEGRAM-GROUP-READ
    cause: TERM-TELEGRAM-GROUP-ANSWER
    relationship: uses-terms
    digest: sha256:0af9f082160a532a6f9c009584f1c877b08cb84d97d823ec6eb5e4c2bd628b4a
    cause-digest: sha256:483abaa9331b0540e1866a559001733887f7df5cc57bc799c25634440cf0b5bd
    reason: "Owl now gives the group's answers. The reads and examples here do not name the answering agent."
---

## Problem

One person still has to remember everything and tell each tool again. Agents can help only if the family knows what they remember, what they may do alone and how to stop them. The earlier draft covered permissions and schedules for whoever runs the platform. It did not say which agents the family has, what they learn about it, or what the family gets.

## Intended Product Outcome

The family talks to Owl and says things once. Owl passes the work to other animals, each with its own character. They remember what they are told, connect papers, things and people, warn in time, and change nothing that nobody decided. Anyone can see and correct what is remembered, and any adult can stop them.

## Rationale

- **One voice.** The family should not have to know which agent to ask.
- **Say it once, and stay in control.** Remembering without asking saves work. Saying what was remembered, for whom, and how to undo it keeps trust.
- **Private stays private.** Only what is said in the family group belongs to everyone.
- **A yes can last.** An adult can allow a small change for good. Anything that cannot be undone is always asked.
- **Operator rules stay.** Rules on grants, schedules, search and removal come from the Herd and YAKER proposals. The [source map](../../completed/chg-platform-consolidation/source-map.md) gives their origin.

### Owner decisions, 23 December 2026

Quoted answers are verbatim. Where the owner picked an offered option, the option is given. D71 to D74, and then D75 to D77, were recommendations that the owner accepted together. D86 and D87 answer findings of the review of 23 December 2026. D11, D13 and D16 moved to [homes and platform operation](../chg-homes-and-platform-operation/change.md).

| ID | Question | Answer | What it changed |
| --- | --- | --- | --- |
| D12 | Who activates an improvement that an agent proposes? | "Pues realmente no lo sé, o sea, idealmente me gustaría que fuera algo automático. Es decir, la C. Igual podríamos tener algún tipo de verificador con un score de blast radius de cierta skill y en algún caso concreto pedirle a un operador o en el grupo de familia si eso se aprueba o no." D66 completes it | BR-SKILL-ACTIVATION, LC-AGENT-SKILL |
| D14 | What happens when a scheduled job cannot run? | "si no se puede ejecutar, en el timeout, avisar y decir, oye, no me he podido ejecutar. No me he podido ejecutar por esto. Y podría saber la causa o podría no saber la causa, ¿vale? Y debería ofrecer al usuario la posibilidad de reintentar" | BR-TRIGGER-IS-NOT-PUBLICATION, FR-WORK-TRIGGERS |
| D15 | How far can an adult's grant to an agent go? | Managers can read everything that belongs to a child, and the child knows. Quoted in the platform change | BR-AGENT-WORK-IS-GRANTED |
| D50 | Which agents should the family know? | "A mí siempre me gustó la noción de que son animales. Creo que OWL es el único que debería estar a la vista. Al menos en Telegram. (…) Es un juego bonito, pero lo que no veo es el pastor, el shepherd. O todos animales o ninguno. (…) cada animal tiene cierto tipo de personalidad y eso le caracteriza para hacer cierto tipo de acción." Professions or another idea would also do | TERM-FAMILY-AGENT |
| D51 | Which animal replaces Shepherd? | "me quedo con el elephante, porque nunca olvida" | TERM-FAMILY-AGENT |
| D52 | Where are the other animals seen? | Owl signs everything in Telegram and says who helped when asked. The web app shows them. **This replaces the part of D20 that named the answering agent** | BR-OWL-SPEAKS |
| D53 | How is the family's work shared out? | Two more: Squirrel for meals and shopping, Beaver for things, papers and contacts | TERM-FAMILY-AGENT |
| D54 | And agents that help one person, such as Cricket and Dolphin? | Each adult can have their own, in private | TERM-PERSONAL-AGENT |
| D55 | Who can create an agent? | "en principio cualquiera podría crear su bot". Then: children too, with the same limits as their owner, and parents can see a child's | BR-PERSONAL-AGENT-LIMITS |
| D56 | How does a member talk to a personal agent? | In their private conversation and the web app, where it signs with its own name. Never in the family group | BR-OWL-SPEAKS |
| D57 | Which help without asking matters first? | All four offered: tomorrow, in the afternoon; the week, on Sunday; meals and shopping; papers and due dates. And: "En algún momento tendremos integraciones con sistemas externos, con MCPs, con APIs, búsqueda, navegación web, etc." | BR-AGENT-INITIATIVE |
| D58 | How do agents learn about the family? | They remember and say so, with Undo, and only from what is said to them | BR-REMEMBERED-FACTS |
| D59 | Who can use what they remember? | First, that everything belongs to the family. After hearing that a present mentioned in private could come out in the group: what is private stays private, and only what is said in the family group is for everyone | BR-REMEMBERED-FACTS |
| D60 | How long does it last? | Until it changes or is removed. Temporary things end by themselves, and Owl asks about old ones | BR-REMEMBERED-FACTS |
| D61 | Who can see and change it? | Everyone sees what is the family's. Adults change it, and each member what is about them | BR-REMEMBERED-FACTS |
| D62 | Is there anything it should not keep without asking? | It asks first about health, money, personal problems and arguments. Never passwords | BR-REMEMBERED-FACTS |
| D63 | What should the family be able to ask about its home? | All four offered: everything about a thing, everything about a person, whom we deal with, and what happened and when | FR-HOUSEHOLD-KNOWLEDGE |
| D64 | What does an agent do when it finds a connection? | It connects by itself and can be corrected. It creates something new only after a yes | BR-HOUSEHOLD-CONNECTIONS |
| D65 | What may agents do alone? | Read, organise and prepare, and also what an adult allows for good. Only for what one button can undo. Never doors, money, deleting files or writing to outsiders | BR-STANDING-PERMISSION |
| D66 | What is a small improvement? | One that changes only how an agent understands or explains something, when all it does with it can be undone | BR-SKILL-ACTIVATION |
| D67 | Who can stop the agents? | Any adult stops them, all or one. A manager starts them again. Memory stays, and unfinished work waits for someone | BR-STOPPING-AGENTS |
| D68 | May agents use the internet? | Yes, public pages, without sending the family's data. No buying, booking or forms | BR-WEB-LOOKUP |
| D69 | When does this work at home? | All four offered: nobody repeats things, warnings arrive in time, the whole family uses it, and it answers about the home | QR-AGENTS-HELP-AT-HOME |
| D70 | One draft or two? | Two: agents and memory here, homes and machines apart | The [other draft](../chg-homes-and-platform-operation/change.md) |
| D71 | Does what a member tells Owl alone follow them? | Yes, to their other conversations alone with DomusMind, in Telegram and the web app. Never where somebody else is present | BR-REMEMBERED-FACTS |
| D72 | Who agrees to remember something delicate about somebody else? | The person it is about. For a child, a household manager | BR-REMEMBERED-FACTS |
| D73 | Who adds or changes the family's agents? | A household manager, after seeing what they may read and do | BR-AGENT-WORK-IS-GRANTED |
| D74 | Does "stop everything" include personal agents? | Yes, all of them, until a manager starts the agents again | BR-STOPPING-AGENTS |
| D75 | What does Owl do when two members say different things? | It shows both and asks which one is right | UC-MANAGE-REMEMBERED-FACTS |
| D76 | What happens to a fact that nobody has confirmed for a year? | Owl asks whether it is still true before using it | BR-REMEMBERED-FACTS |
| D77 | Who changes contacts, and who sees them? | Adults change them. A contact is seen by whoever may read the paper it came from | BR-HOUSEHOLD-CONNECTIONS |
| D86 | Does "stop everything" stop the operator's own agents, which can change machines? | "que pregunte si quieres parar los de admin" | BR-STOPPING-AGENTS, UC-STOP-AGENTS |
| D87 | Is a family summary that is more than 30 minutes late skipped without a notice? | No: as in D14, the person responsible is told and offered a retry | BR-TELEGRAM-JOB-POLICY |

## Affected Product Areas

Two new areas: agents, and knowledge and memory. Accepted rules on the family conversation change where Owl speaks, where a standing permission replaces a confirmation, and where a family fact can be used outside the group. A child still gains no power that the child did not have. Tracking: [#448](https://github.com/juangcarmona/domusmind/issues/448), [#449](https://github.com/juangcarmona/domusmind/issues/449), [#450](https://github.com/juangcarmona/domusmind/issues/450) and [#452](https://github.com/juangcarmona/domusmind/issues/452).

The accepted definitions of Herd and YAKER are **not** imported here. Each needs its own Product Change when its code is imported under [#446](https://github.com/juangcarmona/domusmind/issues/446). Still to resolve then: YAKER's CON-INDEPENDENCE, and which artifacts of BC-RETRIEVAL move to BC-KNOWLEDGE.

The accepted artifacts that this change touches without changing are listed under `unaffected`, each with its reason. The independent review of 23 December 2026 added FR-CHAT-ASK-ASSISTANT and TERM-TELEGRAM-CONVERSATION to the modified artifacts, because D71 and D56 made them untrue, and D87 added BR-TELEGRAM-JOB-POLICY.

## Open Questions

Nothing blocks the review. The draft assumes these details, which the owner has not been asked:

- **Things with a place of their own.** An appointment is proposed for the Agenda and not kept as a remembered fact.
- **While agents are stopped,** an open proposal cannot be accepted. The family group learns who stopped them.
- **Delicate facts told in private about somebody absent** are not remembered. Asking that person would reveal the conversation.
- **Standing permissions** cover shopping, reminders and creating repeated Plans, never cancelling. Those about shared things are visible to every adult.
- **A manager can turn off** the use of the internet.
- **Schedules.** A changed one starts disabled.
- **Searches** may name a town. Without it, "when does the pool open?" has no answer.
- **Skill changes about documents, permissions or children** always wait for a person, however small.
- **Research agents** keep working for whoever runs the platform. They are not family agents.
- **The operator's own agents,** once stopped with everything else, are started again only by the operator (D86).

Not decided: how a remembered fact or agent memory learns that a household record changed ([#448](https://github.com/juangcarmona/domusmind/issues/448)), how the verifier is tested ([#449](https://github.com/juangcarmona/domusmind/issues/449)), and how connections are stored ([#445](https://github.com/juangcarmona/domusmind/issues/445)). A connection to another external system needs its own decision.

**Proposed thresholds.** None is agreed.

| Measure | Baseline | Proposal |
| --- | --- | --- |
| Questions about the household's things, people, contacts and past answered correctly, or with "I do not know" | Not measured | 45 of 50 |
| Wrong facts in those 50 | Not measured | At most 1, as for documents |
| Time to stop the agents | Not measured | 5 seconds |
| Time before a job that cannot run gives notice | Not measured | 30 minutes, the limit for family publications |
| Working notes of agents | Trial limit of 30 days | 30 days |
| Right passage in the first five results, Spanish | Not measured | 9 of 10 identifiers, 8 of 10 paraphrases |

Applying the definition builds nothing. Today Shepherd reads a few sensors and the children's agendas, nothing is remembered between conversations, and skills are changed by hand.

## Product Acceptance

- Juan says once in the family group that Juanito does not like fish. A month later, a menu that Ana asks for has none.
- Juan tells Owl in private about a present. The family group never learns it.
- "What do we know about the boiler?" returns the invoice, the guarantee, the last service and the plumber, each with its source.
- Juanito asks the same and is not told about a paper that he cannot open.
- On the afternoon before an excursion, Owl says what is missing and proposes it once.
- Milk is added without asking after an adult allowed it. Coffee is not.
- An adult writes "Owl, stop everything". Nothing more is done, and the dentist reminder still arrives.
- Juanito creates an agent. It cannot do anything that he cannot, and he knows that his parents can see it.
- A search on the internet contains only the public subject that somebody wrote and, if needed, a town.
- Stopping or starting the agents reveals nothing about another member's private work.
- Revoking a grant stops the next read and any unfinished answer. An incomplete handoff is refused.
- A new schedule starts disabled and runs each occurrence at most once. A job that could not run says so and waits for a retry.
- A skill change that widens what an agent reads waits for a person, whatever its results are.
- Content removed after a backup stays unavailable when that backup is restored.
- After a month, the family says that the four results of QR-AGENTS-HELP-AT-HOME are true.

## Out of Scope

- Home devices, cameras, machines, connections and recovery, which are in the [other draft](../chg-homes-and-platform-operation/change.md).
- Buying, booking, forms and messages to people outside the family.
- Learning from what people say to each other.
- Agent councils, missions, incident management and autonomous repair.
- Third-party assistants, and automatic software delivery ([#456](https://github.com/juangcarmona/domusmind/issues/456)).
- Processes, databases and the form of the connections, which belong to [#445](https://github.com/juangcarmona/domusmind/issues/445).
- Approving or applying this change, and building it. Each is a separate decision.
