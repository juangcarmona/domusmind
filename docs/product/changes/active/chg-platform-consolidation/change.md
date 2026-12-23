---
id: CHG-PLATFORM-CONSOLIDATION
type: product-change
title: "One family platform, with everyday requests finished in the family group"
status: draft
base-revision: 120f779911d938e8dad292ef1e68b3168349ee78
operations:
  add:
    - BR-DIRECT-READS-WITHOUT-AGENTS
    - BR-FAMILY-ACTION-CONFIRMATION
    - BR-HOUSEHOLD-CONTENT-PROCESSING
    - BR-INTERPRETATION-HAS-NO-AUTHORITY
    - FR-TELEGRAM-HOUSEHOLD-ACTIONS
    - FR-TELEGRAM-RESUME-AFTER-OUTAGE
    - JRN-FAMILY-PLAN-FROM-THE-GROUP
    - JRN-FAMILY-SHOP-FROM-THE-GROUP
    - LC-FAMILY-ACTION-OFFER
    - QR-FAMILY-REQUEST-RELIABILITY
    - SB-FAMILY-ACTION-BATCH-CONFIRMED
    - SB-FAMILY-ACTION-EXPIRED
    - SB-FAMILY-ACTION-OTHER-MEMBER
    - SB-FAMILY-ACTION-OVERLAP
    - SB-FAMILY-ACTION-REPEATED
    - SB-TELEGRAM-CHANGED-AUDIENCE-STAYS-PAUSED
    - SB-TELEGRAM-RESUMES-AFTER-OUTAGE
    - TERM-CURRENT-LIST
    - TERM-FAMILY-ACTION-OFFER
    - TERM-FAMILY-ACTION-POLICY
    - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  modify:
    - ACT-TELEGRAM-BOT
    - BC-CHATS
    - BC-INBOX
    - BC-LISTS
    - BR-CHAT-ASSISTANT-READ-ONLY
    - BR-CHAT-MEMBER-ACCESS
    - BR-INBOX-REVIEW-AND-EXECUTION
    - BR-TELEGRAM-CLOSED-AUDIENCE
    - CON-PRODUCT-CURRENT-SCOPE
    - CON-PRODUCT-HOUSEHOLD-FIRST
    - CON-PRODUCT-NO-MAGIC-AUTOMATION
    - CON-PRODUCT-NON-GOALS
    - CON-PRODUCT-PHASED-ROADMAP
    - FR-CHAT-ASK-ASSISTANT
    - FR-CHAT-MANAGE-THREADS
    - FR-INBOX-CAPTURE
    - FR-INBOX-INTERPRET
    - FR-INBOX-REVIEW
    - FR-TELEGRAM-REPLY
    - JRN-CHAT-REVIEW-HOUSEHOLD-ACTION
    - LC-INBOX-PROPOSAL
    - QR-ASSISTANT-PROVIDER-PRIVACY
    - QR-CHAT-PRIVATE-CONTENT
    - QR-INBOX-PRIVATE-HOUSEHOLD-DATA
    - QR-TELEGRAM-PRIVACY
    - SB-CHAT-PRIVATE-ACTION-STAYS-PRIVATE
    - SB-CHAT-STAGE-PLAN-PROPOSAL
    - SB-INBOX-APPLY-PROPOSAL
    - SB-INBOX-APPROVE-PROPOSAL
    - SB-INBOX-CAPTURE-NOTE
    - SB-INBOX-INTERPRET-NOTE
    - SB-INBOX-INVALID-PROPOSAL
    - SB-INBOX-REAPPROVE-CORRECTED-PROPOSAL
    - SB-INBOX-RECOVER-UNAPPLIED-FAILURE
    - SB-INBOX-REJECT-PROPOSAL
    - SB-TELEGRAM-ACTION-TO-INBOX
    - TERM-ASSISTANT-PROVIDER-TARGET
    - TERM-CHAT-MESSAGE
    - TERM-CHAT-THREAD
    - TERM-INBOX-ITEM
    - TERM-INBOX-PROPOSAL
    - TERM-TELEGRAM-EXPLICIT-MENTION
    - TERM-TELEGRAM-GROUP-ANSWER
    - UC-CHAT-ASK-ASSISTANT
    - UC-CHAT-USE-CONVERSATIONS
    - UC-INBOX-CAPTURE-AND-REVIEW
    - UC-TELEGRAM-ASK
    - UC-TELEGRAM-CONFIGURE-JOB
  remove: []
unaffected:
  - scope: product
    cause: CON-PRODUCT-CURRENT-SCOPE
    relationship: applies-to
    cause-digest: sha256:d1f7f61ca0c17b114f84033db51832fe8f4b2003862d8d69042c0ec149b1e708
    reason: "The constraint applies to the whole product. Every accepted artifact that mentions Inbox, Chats, Telegram, documents, the assistant or roadmap phases was read; impact-review.md lists the outcome."
  - scope: product
    cause: CON-PRODUCT-NON-GOALS
    relationship: applies-to
    cause-digest: sha256:23284aea61a51104e73028b4d0eb2385adaa0de254dac671f1160da24bae5a34
    reason: "The constraint applies to the whole product. Only the description of the conversation channel changes; every listed non-goal remains."
  - scope: product
    cause: CON-PRODUCT-PHASED-ROADMAP
    relationship: applies-to
    cause-digest: sha256:631aef50a933db5b096f88609b6029da3e2ff1f32c606d96b7a31c0ce9f5039b
    reason: "No artifact depends on the phases. Remaining V1.1, V2 and V3 mentions in other artifacts are provenance notes and authorize nothing."
  - id: BC-CALENDAR
    cause: BR-DIRECT-READS-WITHOUT-AGENTS
    relationship: applies-to
    digest: sha256:a365941e30ed9ca7e5a897db9bfbf057484fb0f87caa0c7a2dc4fdb1275c771f
    cause-digest: sha256:856507bbacb148805db99e60cb4573826d1b6d64a7a38130bfc3134660d7e31f
    reason: "Calendar already answers Agenda reads itself. The rule keeps that independence and changes no Calendar responsibility."
  - id: BC-CALENDAR
    cause: CON-PRODUCT-HOUSEHOLD-FIRST
    relationship: applies-to
    digest: sha256:a365941e30ed9ca7e5a897db9bfbf057484fb0f87caa0c7a2dc4fdb1275c771f
    cause-digest: sha256:40c8628e2f44fba175c52ed382f24022d58756b9784aeb6d53fc21b0348a2792
    reason: "The household keeps owning this area. The new text concerns agent, research and development work, not household records."
  - id: BC-CALENDAR
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:a365941e30ed9ca7e5a897db9bfbf057484fb0f87caa0c7a2dc4fdb1275c771f
    cause-digest: sha256:fd726a8e4232923a261ff51f03f8b1bcad9f70b03fa2ade29d1c0ed9c6ac5b73
    reason: "A member may confirm a Plan for themselves in the group. Calendar still validates and owns it, and imported entries never become Plans."
  - id: BC-FAMILY
    cause: CON-PRODUCT-HOUSEHOLD-FIRST
    relationship: applies-to
    digest: sha256:1b48c9a4b2eba0dfb34314f7afbe1b5801e4f8c41e0ab5a586a9e7da57f7ee4f
    cause-digest: sha256:40c8628e2f44fba175c52ed382f24022d58756b9784aeb6d53fc21b0348a2792
    reason: "The household keeps owning this area. The new text concerns agent, research and development work, not household records."
  - id: BC-FAMILY
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:1b48c9a4b2eba0dfb34314f7afbe1b5801e4f8c41e0ab5a586a9e7da57f7ee4f
    cause-digest: sha256:fd726a8e4232923a261ff51f03f8b1bcad9f70b03fa2ade29d1c0ed9c6ac5b73
    reason: "Records in this area still need a person to decide, and automatic creation from other areas stays excluded in the same words."
  - id: BC-HOUSEHOLD-ASSETS
    cause: CON-PRODUCT-HOUSEHOLD-FIRST
    relationship: applies-to
    digest: sha256:c906b13f8ea4ee4771790626dc32e494b4d4f705885fba1e4939e04359c498b0
    cause-digest: sha256:40c8628e2f44fba175c52ed382f24022d58756b9784aeb6d53fc21b0348a2792
    reason: "The household keeps owning this area. The new text concerns agent, research and development work, not household records."
  - id: BC-MEAL-PLANNING
    cause: CON-PRODUCT-HOUSEHOLD-FIRST
    relationship: applies-to
    digest: sha256:bb3de4faf9d7ae3434d0db4180f005236ef81bc3ab84875aaa364e97ac3e66bd
    cause-digest: sha256:40c8628e2f44fba175c52ed382f24022d58756b9784aeb6d53fc21b0348a2792
    reason: "The household keeps owning this area. The new text concerns agent, research and development work, not household records."
  - id: BC-MEAL-PLANNING
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:bb3de4faf9d7ae3434d0db4180f005236ef81bc3ab84875aaa364e97ac3e66bd
    cause-digest: sha256:fd726a8e4232923a261ff51f03f8b1bcad9f70b03fa2ade29d1c0ed9c6ac5b73
    reason: "Records in this area still need a person to decide, and automatic creation from other areas stays excluded in the same words."
  - id: BC-RESPONSIBILITIES
    cause: CON-PRODUCT-HOUSEHOLD-FIRST
    relationship: applies-to
    digest: sha256:031c9bd3da1ee33bb97c7f5b66f5d37827db17703653d1b00013680d61c55e58
    cause-digest: sha256:40c8628e2f44fba175c52ed382f24022d58756b9784aeb6d53fc21b0348a2792
    reason: "The household keeps owning this area. The new text concerns agent, research and development work, not household records."
  - id: BC-RESPONSIBILITIES
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:031c9bd3da1ee33bb97c7f5b66f5d37827db17703653d1b00013680d61c55e58
    cause-digest: sha256:fd726a8e4232923a261ff51f03f8b1bcad9f70b03fa2ade29d1c0ed9c6ac5b73
    reason: "Records in this area still need a person to decide, and automatic creation from other areas stays excluded in the same words."
  - id: BC-TASKS
    cause: CON-PRODUCT-HOUSEHOLD-FIRST
    relationship: applies-to
    digest: sha256:30abcef1a1eaa3f38dfcb0ada4d54bb3a4f83b4b9c50f1ae3d68b0faa4f835d3
    cause-digest: sha256:40c8628e2f44fba175c52ed382f24022d58756b9784aeb6d53fc21b0348a2792
    reason: "The household keeps owning this area. The new text concerns agent, research and development work, not household records."
  - id: BC-TASKS
    cause: CON-PRODUCT-NO-MAGIC-AUTOMATION
    relationship: applies-to
    digest: sha256:30abcef1a1eaa3f38dfcb0ada4d54bb3a4f83b4b9c50f1ae3d68b0faa4f835d3
    cause-digest: sha256:fd726a8e4232923a261ff51f03f8b1bcad9f70b03fa2ade29d1c0ed9c6ac5b73
    reason: "Records in this area still need a person to decide, and automatic creation from other areas stays excluded in the same words."
  - id: BR-ASSISTANT-PROVIDER-FALLBACK
    cause: TERM-ASSISTANT-PROVIDER-TARGET
    relationship: uses-terms
    digest: sha256:2c98370c1a0aaaff6a236833daf18682088f617825e15cc6f789cf8718597ba9
    cause-digest: sha256:e451a68c6cc7a820b44f778d51cae4247627c80ea31a0a3bc3e4b92af69829cd
    reason: "Only the purpose of a request was reworded. Selection, order, fallback and disclosure are unchanged."
  - id: BR-LISTS-AGENDA-PROJECTION
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:043eef067ee7db97dd23b7dc3dc2e7c9b7c52b4c9f5aefc6e3d2066abd179350
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "List ownership, structure and projection do not depend on where the change was requested."
  - id: BR-LISTS-HOUSEHOLD-SCOPED
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:4b6ceded7b878e265d641f2ebf7a89d99c1d32e15cf0c25231c8591d1d76f199
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "List ownership, structure and projection do not depend on where the change was requested."
  - id: BR-LISTS-ITEM-IS-NOT-A-TASK
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:3d1bef6b9be254d8683460f8e32fdc7e3dfe406720927975e5ec5dbc646f1faa
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "List ownership, structure and projection do not depend on where the change was requested."
  - id: BR-LISTS-PRIVATE-LIST
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:27f8133a3b62fe78be068c439804784048af6cb561af6fc59443a1170b51b904
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "Private lists stay outside the family group. The code stores the visibility of each list and already leaves private lists out of group reads, but members have no way to make a list private yet. That gap existed before this change."
  - id: BR-PRODUCT-HOUSEHOLD-LANGUAGE
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:4cd49287d1f3497a9d6c1d3bbeed577f7bc501645133e490326fe48cacf6f7ef
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "List ownership, structure and projection do not depend on where the change was requested."
  - id: BR-TELEGRAM-DELIVERY
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:0daf37ca1fa32a9ea7badb69a37cff8eecd545f8b44ca2905cab338f583330ee
    cause-digest: sha256:02abec4b247f397fcc5467379fb2428fdb31ba9c9075644e285b583b19e16291
    reason: "The rule already separates delivery, publication and household actions. It stays valid when members confirm changes in the group."
  - id: BR-TELEGRAM-JOB-POLICY
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:35acd47ae7e4a3596641b7cf921f64d08b8dad928296ac3c54ce451bfe5f26f1
    cause-digest: sha256:02abec4b247f397fcc5467379fb2428fdb31ba9c9075644e285b583b19e16291
    reason: "The rule already separates delivery, publication and household actions. It stays valid when members confirm changes in the group."
  - id: CON-LISTS-ITEM-CAPABILITY-BOUNDARY
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:f0b4e3bfe38b1249e7261996f8b21420e271b1c5ee0d349e7a42264f23bdfe9e
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "Group requests add a name and quantity only. No assignee or status is introduced."
  - id: CON-PRODUCT-HOUSEHOLD-ASSETS-BOUNDARIES
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:cdc3766e60717f042d2a1c5b99f93b4e62ec710bfaa9fa7c4b7fe798d661a659
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "List ownership, structure and projection do not depend on where the change was requested."
  - id: CON-PRODUCT-SEPARATE-AXES
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:f0adb53673dfbfd7051791182578f9ee2f44e0a37b7699c16258854579342a13
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "List ownership, structure and projection do not depend on where the change was requested."
  - id: FR-ASSISTANT-CONFIGURE-PROVIDERS
    cause: TERM-ASSISTANT-PROVIDER-TARGET
    relationship: uses-terms
    digest: sha256:cbc68a46b1c8cdec569c82e15ae1ae4de01a615795e09a8f543c24e2ad215d99
    cause-digest: sha256:e451a68c6cc7a820b44f778d51cae4247627c80ea31a0a3bc3e4b92af69829cd
    reason: "Only the purpose of a request was reworded. Selection, order, fallback and disclosure are unchanged."
  - id: FR-TELEGRAM-PAIRING
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: derived-from
    digest: sha256:05f59ee070641d886da38399e14adb41e5b108ab5788f9725e63207b8e552a56
    cause-digest: sha256:53698d34c3397b78a3d37efa4acaa4ab8a2a9fa4729fcf57820eb2b47e6444d6
    reason: "The requirement keeps its checks. Technical recovery may only confirm the same audience."
  - id: FR-TELEGRAM-PUBLICATION
    cause: UC-TELEGRAM-CONFIGURE-JOB
    relationship: derived-from
    digest: sha256:83a142e9ff14fe5a7cae1a0370b40d2a5b39b92a8905923c056417bfde274e3f
    cause-digest: sha256:85980a18761e86e633903d8ddc2fc20f407ea4d316f94007f92742fd2490d7e5
    reason: "The requirement already needs an explicitly chosen IANA time zone. The use case now says how a manager confirms it."
  - id: QR-LISTS-REAL-TIME-SHARING
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:f6395989e6f67550ef00dca8128c89a18c06d7f918afd3c90d3300b5e2c64b9e
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "A change confirmed in the group must reach open lists like any other. The requirement and its existing gap are unchanged."
  - id: SB-INBOX-APPLIED-PROPOSAL-CANNOT-EXECUTE-AGAIN
    cause: BR-INBOX-REVIEW-AND-EXECUTION
    relationship: illustrates
    digest: sha256:1648350c0aae8c7c8419cfe297fea3da7eea2f4197d46a1898d30c593974f704
    cause-digest: sha256:16604e06ad5a7cc04c4f56ea5d55c9aff61b587f3c1b5516335742381e3c4a23
    reason: "The example protects archived proposals and remains true."
  - id: SB-INBOX-APPLIED-PROPOSAL-CANNOT-EXECUTE-AGAIN
    cause: TERM-INBOX-PROPOSAL
    relationship: uses-terms
    digest: sha256:1648350c0aae8c7c8419cfe297fea3da7eea2f4197d46a1898d30c593974f704
    cause-digest: sha256:5e1a5c386f70d00e657b3ea5b21d429dca5b3d4a91e405993a68d70023c2a74e
    reason: "The example describes a recorded decision that still cannot run again or be decided without access."
  - id: SB-INBOX-APPLIED-PROPOSAL-CANNOT-EXECUTE-AGAIN
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: illustrates
    digest: sha256:1648350c0aae8c7c8419cfe297fea3da7eea2f4197d46a1898d30c593974f704
    cause-digest: sha256:139f745c8fd7ccf431ff65f35b34886f5abf2b38e0cf81a647ec74bb17d604b8
    reason: "The example protects archived proposals and remains true."
  - id: SB-INBOX-UNAUTHORIZED-PROPOSAL
    cause: BR-INBOX-REVIEW-AND-EXECUTION
    relationship: illustrates
    digest: sha256:c799f331deda3233b0c67382da1aa6d29ebdf2b6abf084ae30c0255f4378b8f6
    cause-digest: sha256:16604e06ad5a7cc04c4f56ea5d55c9aff61b587f3c1b5516335742381e3c4a23
    reason: "The example protects archived proposals and remains true."
  - id: SB-INBOX-UNAUTHORIZED-PROPOSAL
    cause: TERM-INBOX-ITEM
    relationship: uses-terms
    digest: sha256:c799f331deda3233b0c67382da1aa6d29ebdf2b6abf084ae30c0255f4378b8f6
    cause-digest: sha256:424f70f84b3af4e9686e845b3b9810c4f2af165a603069126321cac760843c68
    reason: "Access to an archived note is as restricted as before."
  - id: SB-INBOX-UNAUTHORIZED-PROPOSAL
    cause: TERM-INBOX-PROPOSAL
    relationship: uses-terms
    digest: sha256:c799f331deda3233b0c67382da1aa6d29ebdf2b6abf084ae30c0255f4378b8f6
    cause-digest: sha256:5e1a5c386f70d00e657b3ea5b21d429dca5b3d4a91e405993a68d70023c2a74e
    reason: "The example describes a recorded decision that still cannot run again or be decided without access."
  - id: SB-INBOX-UNAUTHORIZED-PROPOSAL
    cause: UC-INBOX-CAPTURE-AND-REVIEW
    relationship: illustrates
    digest: sha256:c799f331deda3233b0c67382da1aa6d29ebdf2b6abf084ae30c0255f4378b8f6
    cause-digest: sha256:139f745c8fd7ccf431ff65f35b34886f5abf2b38e0cf81a647ec74bb17d604b8
    reason: "The example protects archived proposals and remains true."
  - id: SB-TELEGRAM-GROUP-READ
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: illustrates
    digest: sha256:57cd6786f8c2f9470aa332db874ac601241c140df80264b4ac4a2758ee041d53
    cause-digest: sha256:53698d34c3397b78a3d37efa4acaa4ab8a2a9fa4729fcf57820eb2b47e6444d6
    reason: "The example still holds: a verified audience receives the answer and an outsider pauses it."
  - id: SB-TELEGRAM-GROUP-READ
    cause: TERM-TELEGRAM-GROUP-ANSWER
    relationship: uses-terms
    digest: sha256:57cd6786f8c2f9470aa332db874ac601241c140df80264b4ac4a2758ee041d53
    cause-digest: sha256:e430295eb1e98d0873beecb5eecc8ab1658cd56e0fd3776c4431435ab9181fee
    reason: "The Agenda example remains one of the supported reads."
  - id: SB-TELEGRAM-GROUP-READ
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:57cd6786f8c2f9470aa332db874ac601241c140df80264b4ac4a2758ee041d53
    cause-digest: sha256:156709819ef78083091e5a0d77c5a26c445a31102de7bde6f8e511e9e4415c37
    reason: "The example describes a read or an ignored message. Neither changes."
  - id: SB-TELEGRAM-ORDINARY-MESSAGE
    cause: TERM-TELEGRAM-EXPLICIT-MENTION
    relationship: uses-terms
    digest: sha256:a00569eed0afb31a8a83905621c091e2a30dadc78572d838be9c685ffe26fec1
    cause-digest: sha256:0009ec9a09b4ed43498c76f8c70e31f4b682000c4a5f0b5dc42dfbf879bf7957
    reason: "A message without a mention that does not answer the bot is still ignored."
  - id: SB-TELEGRAM-ORDINARY-MESSAGE
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:a00569eed0afb31a8a83905621c091e2a30dadc78572d838be9c685ffe26fec1
    cause-digest: sha256:156709819ef78083091e5a0d77c5a26c445a31102de7bde6f8e511e9e4415c37
    reason: "The example describes a read or an ignored message. Neither changes."
  - id: SB-TELEGRAM-OUTSIDER-PAUSE
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: illustrates
    digest: sha256:eec2c3d5f5eb9f2d1ff06e37075d24128733fd55a73a7abbf21c0b01e53eaf17
    cause-digest: sha256:53698d34c3397b78a3d37efa4acaa4ab8a2a9fa4729fcf57820eb2b47e6444d6
    reason: "The example still holds: a verified audience receives the answer and an outsider pauses it."
  - id: TERM-ARCHIVED-LIST
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:3283e585a3a3a503e6af9b70f17f75c99dcc79f5e3a0b7ad58cbaa29bf5ed860
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-ASSISTANT-RESPONSE
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:0c0085ba615181c04dc5f487b86d3d03013b4180202ebca559b55a4e5cec9bec
    cause-digest: sha256:02abec4b247f397fcc5467379fb2428fdb31ba9c9075644e285b583b19e16291
    reason: "It describes retained responses in web threads accurately. No new ones are created."
  - id: TERM-ASSISTANT-RESPONSE
    cause: TERM-CHAT-MESSAGE
    relationship: uses-terms
    digest: sha256:0c0085ba615181c04dc5f487b86d3d03013b4180202ebca559b55a4e5cec9bec
    cause-digest: sha256:a37e1bac873602b3e601ab2db29fb321d79bb53a1867f85e51ab00d7dd19cdb9
    reason: "It refers to retained messages and stays accurate."
  - id: TERM-CHECKED-ITEM
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:92b2028e2e875bd9b994751aa25de16c9928b4204734ca2cfe7a77e1ff1bd94b
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-ITEM-IMPORTANCE
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:e3bbf50c0811e62b653decd8f04508de22754a2f836fd939ffa7cd4fe1ac0de7
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-ITEM-REPEAT-RULE
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:c17e5b8a9590f4c589c30a6ced4799cd5dc4c15de14f93839ab3529e13e952b4
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-ITEM-TEMPORAL-FIELDS
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:15498c7a4246e94ae298569f73d3f6cfa6efdbc366631baae6fe03a5fc8b8578
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-LIST
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:3972250cf543d9e8e6ea53b2472fb03ba2328475f47ab3202b4e867781b0fd48
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-LIST-ITEM
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:c6112cdc3c6f6573d978a595cec94145f47269189357e3e50257d39667ca56ee
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-LIST-KIND
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:2f2700e38b8910125fd9b57d88c64cc3dac9bc863978f52bd2924010052b483e
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-PROJECTED-LIST-ITEM
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:1d7dee71c8e9ef330968975a9a7b48e15b547f1b823286d462ab6b5ed059078f
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-TELEGRAM-ATTRIBUTION
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:5ca0df98e99444ab98782d464d2326dd1af1e627240f8b7a72a1cc8f4351ee5e
    cause-digest: sha256:02abec4b247f397fcc5467379fb2428fdb31ba9c9075644e285b583b19e16291
    reason: "Answers and publications keep this attribution. A confirmed change also identifies the member who asked, because only that member can confirm it."
  - id: TERM-TELEGRAM-ATTRIBUTION
    cause: TERM-ASSISTANT-PROVIDER-TARGET
    relationship: uses-terms
    digest: sha256:5ca0df98e99444ab98782d464d2326dd1af1e627240f8b7a72a1cc8f4351ee5e
    cause-digest: sha256:e451a68c6cc7a820b44f778d51cae4247627c80ea31a0a3bc3e4b92af69829cd
    reason: "Only the purpose of a request was reworded. Selection, order, fallback and disclosure are unchanged."
  - id: TERM-TELEGRAM-AUTOMATED-PUBLICATION
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:0b80907e3a229f1e38c1d87c59fc2ddb5be44922fe9ac7cce2c5189959e9dfdb
    cause-digest: sha256:02abec4b247f397fcc5467379fb2428fdb31ba9c9075644e285b583b19e16291
    reason: "The definition is unchanged and still belongs to the family conversation."
  - id: TERM-TELEGRAM-BOT-IDENTITY
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:04ec63cba2ff4a52b9856c217609d7196ef1a99758a64fc62bcd1ec466e7124f
    cause-digest: sha256:02abec4b247f397fcc5467379fb2428fdb31ba9c9075644e285b583b19e16291
    reason: "The definition is unchanged and still belongs to the family conversation."
  - id: TERM-TELEGRAM-DELIVERY-OUTCOME
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:57a7ebd83f1d9fdea0c545d6a65413e4b22f5f312163c4570329a55ac0f2267a
    cause-digest: sha256:02abec4b247f397fcc5467379fb2428fdb31ba9c9075644e285b583b19e16291
    reason: "The definition is unchanged and still belongs to the family conversation."
  - id: TERM-TELEGRAM-FAMILY-GROUP
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:ef2d427deb7beebc69409a292cb9ae9181cf49ba4a4ad3668d45cdd460ba2c94
    cause-digest: sha256:02abec4b247f397fcc5467379fb2428fdb31ba9c9075644e285b583b19e16291
    reason: "The definition is unchanged and still belongs to the family conversation."
  - id: TERM-TELEGRAM-JOB-AUTHORIZATION
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:9925794b1be6696a5f5ac1cd2fe8c54182f1c4da36b0c5202bfa7e4b57d92611
    cause-digest: sha256:02abec4b247f397fcc5467379fb2428fdb31ba9c9075644e285b583b19e16291
    reason: "The definition is unchanged and still belongs to the family conversation."
  - id: UC-ASSISTANT-CONFIGURE-PROVIDERS
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:4368dc7f90d60dfc87ce6d3313e2865ec897854ece9e4cbc1f064356c53a4820
    cause-digest: sha256:02abec4b247f397fcc5467379fb2428fdb31ba9c9075644e285b583b19e16291
    reason: "Managers still choose and order providers. BR-HOUSEHOLD-CONTENT-PROCESSING limits what may be sent to them."
  - id: UC-ASSISTANT-CONFIGURE-PROVIDERS
    cause: QR-ASSISTANT-PROVIDER-PRIVACY
    relationship: applies-to
    digest: sha256:4368dc7f90d60dfc87ce6d3313e2865ec897854ece9e4cbc1f064356c53a4820
    cause-digest: sha256:b2318f5fba8a83e9b0eb9af0df8792867323c989709e16845f89d417e62e371b
    reason: "Provider configuration and disclosure are unchanged. The requirement now covers questions from the family group."
  - id: UC-ASSISTANT-CONFIGURE-PROVIDERS
    cause: TERM-ASSISTANT-PROVIDER-TARGET
    relationship: uses-terms
    digest: sha256:4368dc7f90d60dfc87ce6d3313e2865ec897854ece9e4cbc1f064356c53a4820
    cause-digest: sha256:e451a68c6cc7a820b44f778d51cae4247627c80ea31a0a3bc3e4b92af69829cd
    reason: "Only the purpose of a request was reworded. Selection, order, fallback and disclosure are unchanged."
  - id: UC-LISTS-ADD-ITEM
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:225a14936af4adf944fc467e7ade4f6dd560a20d6937dac48be51c3afd26663a
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The web flow is unchanged. A member may also add products from the group, and Lists validates them in the same way."
  - id: UC-LISTS-ARCHIVE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:1b1904e7a6583bce2e708950e1b87060cdf5c7ac0ae7432036226211825a0cde
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The web flow is unchanged, and the family group cannot do this."
  - id: UC-LISTS-BROWSE-LISTS
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:3edc8eb98802d84347ef8ae624a29dc866c5dcf0939db22a0067288b42f87f7b
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The web flow is unchanged. Reading shared lists in the group already follows FR-TELEGRAM-REPLY."
  - id: UC-LISTS-CLEAR-ITEM-SCHEDULE
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:05f0d58c57bd00c204408ac467a377cf46cb4cd0c45a8ac8c55b715000691046
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The web flow is unchanged, and the family group cannot do this."
  - id: UC-LISTS-CREATE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:82df9acf755674420aae2f412b71663853188987c855c12931e78c38a4db8f4d
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The web flow is unchanged. A member may also create a named shared list from the group, and Lists validates it in the same way."
  - id: UC-LISTS-DELETE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:0c3a0dbbd19ff377fb4f71886f1ed876905cbf334a4906f34585c66da568ead0
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The web flow is unchanged, and the family group cannot do this."
  - id: UC-LISTS-MAKE-LIST-PRIVATE
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:37a0426696cc05e768edb656629640783715cd687b2d08b7024ebae426036ba9
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The group cannot read, change or make private lists."
  - id: UC-LISTS-OPEN-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:8e1a65110f288baa5f7fb827197590037cb9e7255c9cb1d61ac0c85d656cfa10
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The web flow is unchanged. The group links to it after a change."
  - id: UC-LISTS-REMOVE-ITEM
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:2a51e7adc13cc1faedcd697f14bad87a91fbc9b9ec7eaf3056c0b7d3769c8a33
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The web flow is unchanged, and the family group cannot do this."
  - id: UC-LISTS-REORDER-ITEMS
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:c2f711de4be452a677c289178af777c6ef0ad86bcf2470b02f6302c3beede29b
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The web flow is unchanged, and the family group cannot do this."
  - id: UC-LISTS-RESTORE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:8d6749745dfdea956d173ff87481388095f41038b3308451ff609703da340667
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The web flow is unchanged, and the family group cannot do this."
  - id: UC-LISTS-SCHEDULE-ITEM
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:675600256096facb5293fcbf96e179ba667cd76c400e91d3d7ddf8f1ac5dcff7
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The web flow is unchanged, and the family group cannot do this."
  - id: UC-LISTS-SEE-ITEMS-IN-AGENDA
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:19f437a80c20b0934963cfd836845c4f7d45d3caa9e31b73984860dfd63cc900
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "Agenda answers in the group follow the same projection of shared items. Items are still edited only in Lists."
  - id: UC-LISTS-SET-ITEM-IMPORTANCE
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:e9ee3917dd20c6c3b2489bb69338cd8b42597b8011f48d62341f7cd4afd1c8e7
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The web flow is unchanged, and the family group cannot do this."
  - id: UC-LISTS-TOGGLE-ITEM
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:591b03f8b2639723dea6a3788c966a07d62a753f8b135195463a686386cb656b
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The web toggle is unchanged. FR-TELEGRAM-HOUSEHOLD-ACTIONS defines the different behaviour in the group, where marking a product bought never switches it back."
  - id: UC-LISTS-UPDATE-ITEM
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:da03e156bcb1280aeb5b60d118c85ad437d579fb7b4e5d14331e229d7b51cdc9
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The web flow is unchanged, and the family group cannot do this."
  - id: UC-LISTS-UPDATE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:beeba258dbe3f6ba50f32647f6b064962b1f00a98e110f816e1f4f75f702b52a
    cause-digest: sha256:26febbbc391cf08713076090c041866d3ad651cc20cd48a36717c9b3ef3b0000
    reason: "The web flow is unchanged, and the family group cannot do this."
  - id: UC-TELEGRAM-PAIR-GROUP
    cause: ACT-TELEGRAM-BOT
    relationship: supporting-actors
    digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
    cause-digest: sha256:6d6b6be8ff313293ff0b5fd67ac265e3a35ae1386ab7f1f393c5ca5598ccc297
    reason: "The bot still only carries messages here. Pairing stays a manager decision and publications still change nothing."
  - id: UC-TELEGRAM-PAIR-GROUP
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
    cause-digest: sha256:02abec4b247f397fcc5467379fb2428fdb31ba9c9075644e285b583b19e16291
    reason: "The use case stays in the family conversation context and its flow is unchanged."
  - id: UC-TELEGRAM-PAIR-GROUP
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
    cause-digest: sha256:53698d34c3397b78a3d37efa4acaa4ab8a2a9fa4729fcf57820eb2b47e6444d6
    reason: "First pairing, a changed roster and a changed destination still need the manager. Handled publications are not replayed after recovery."
  - id: UC-TELEGRAM-PAIR-GROUP
    cause: QR-TELEGRAM-PRIVACY
    relationship: applies-to
    digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
    cause-digest: sha256:bc3cfb45b35270d2a35d6c327697415ef109d311a1f760372aae8ae4f83e9a00
    reason: "Pairing and publication keep the same data limits. The added text covers open offers and current-list hints only."
  - id: UC-TELEGRAM-PUBLISH
    cause: ACT-TELEGRAM-BOT
    relationship: supporting-actors
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:6d6b6be8ff313293ff0b5fd67ac265e3a35ae1386ab7f1f393c5ca5598ccc297
    reason: "The bot still only carries messages here. Pairing stays a manager decision and publications still change nothing."
  - id: UC-TELEGRAM-PUBLISH
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:02abec4b247f397fcc5467379fb2428fdb31ba9c9075644e285b583b19e16291
    reason: "The use case stays in the family conversation context and its flow is unchanged."
  - id: UC-TELEGRAM-PUBLISH
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:53698d34c3397b78a3d37efa4acaa4ab8a2a9fa4729fcf57820eb2b47e6444d6
    reason: "First pairing, a changed roster and a changed destination still need the manager. Handled publications are not replayed after recovery."
  - id: UC-TELEGRAM-PUBLISH
    cause: QR-TELEGRAM-PRIVACY
    relationship: applies-to
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:bc3cfb45b35270d2a35d6c327697415ef109d311a1f760372aae8ae4f83e9a00
    reason: "Pairing and publication keep the same data limits. The added text covers open offers and current-list hints only."
---

## Problem

The owner chose one DomusMind platform in [#442](https://github.com/juangcarmona/domusmind/issues/442) and wants everyday requests finished in the family's Telegram group. The accepted definition says the opposite: about 20 artifacts require Inbox or describe it as the way to act. The previous version of this change allowed decisions in the chat and left those artifacts in force, so applying it would have made the model contradict itself.

The code on `main` has already moved. It accepts confirmed shopping changes and Plans from the group, and the web app shows Inbox and Chats as archives. That is evidence of behaviour, not approval.

## Intended Product Outcome

A member writes in the family group, sees the exact change, confirms once and is done. Agenda keeps its household and member scopes and its Day, Week and Month views. The group works again by itself after a power cut. Inbox and Chats remain as readable archives.

## Rationale

- **Decisions stay explicit.** The protections of Inbox review move to the family action offer: one person decides on something exact, the owning area checks it, it happens once, and nothing is retried automatically.
- **One real difference.** An Inbox proposal could wait for days and any member could decide it. An offer expires and belongs to the member who asked.
- **Privacy is not weakened.** The previous draft said that ordinary conversation "does not silently become inference context". This version restores the absolute rule.
- **Exclusions are explicit again.** The previous draft removed the "Outside the current product" list and the rules against automatic creation.
- **The model says what, not how.** Aspire, repository layout, migration and delivery automation move to [#445](https://github.com/juangcarmona/domusmind/issues/445), [#455](https://github.com/juangcarmona/domusmind/issues/455) and [#456](https://github.com/juangcarmona/domusmind/issues/456). See the [requirement map](impact-review.md#what-replaced-the-previous-draft).

The change was split so that each part can be reviewed on its own. They are applied in this order:

| Order | Product Change | Covers |
| --- | --- | --- |
| 1 | This change | Platform scope, family conversation, archives, outage recovery |
| 2 | [Household documents and answers](../chg-household-documents-and-answers/change.md) | Originals, audience, processing, cited answers, saving from the group |
| 3 | [Agents and operations](../chg-platform-agents-and-operations/change.md) | Grants, memory, skills, integrations, schedules, nodes, recovery |

CON-PRODUCT-CURRENT-SCOPE names areas that changes 2 and 3 define. The constraint itself says that it grants them no behaviour. Until change 2 is accepted, files sent to the group stay outside the product, as today.

Superseded definitions are marked `deprecated` rather than removed, so OpenSpec and architecture citations keep resolving while their documents are updated.

## Affected Product Areas

Product scope, family conversation (Chats), Inbox, Lists, Agenda and Telegram. The [source map](source-map.md) records what happened to each of the 27 proposals. The [impact review](impact-review.md) explains every affected accepted artifact. The [#443 inventory](../../../../engineering/platform-443-baseline.md) supplies the evidence about current behaviour.

## Open Questions

Each question needs the owner. The draft is written with the assumption shown so that it can be read as a whole. **An assumption is not a decision.**

| ID | Question | Options | Draft assumes | Blocks |
| --- | --- | --- | --- | --- |
| D1 | When does a change requested in the group need confirmation? | (a) Always one tap by the person who asked. (b) Shopping changes apply at once with a real Undo; the rest need a tap. (c) A manager policy also allows changes nobody asked for | (a). It matches current code. Undo does not exist yet, and (c) contradicts CON-PRODUCT-NON-GOALS | BR-FAMILY-ACTION-CONFIRMATION, LC-FAMILY-ACTION-OFFER |
| D2 | What remains of Inbox and Chats? | (a) A readable archive with no new input on any interface. (b) An archive on screen while the API keeps working. (c) An archive that is deleted after a set time | (a), once pending proposals are reviewed and timeline notes and Plan reminders have another path | FR-INBOX-REVIEW, FR-CHAT-MANAGE-THREADS and 18 deprecated artifacts |
| D3 | What if a new Plan overlaps a commitment? | (a) Refuse. (b) Show it and let the person confirm. (c) Create it and mention the overlap | (b). Current code refuses | SB-FAMILY-ACTION-OVERLAP |
| D4 | Where does someone ask something private? | (a) Only in the web app for now. (b) A private Telegram chat. (c) Keep web Chats for that | (a), which has a cost: with the web assistant retired, **nobody could ask the assistant anything in private**, except about restricted documents (D9). People would use the web screens instead. Reconsider (b) after [#387](https://github.com/juangcarmona/domusmind/issues/387) proves grant and revocation | CON-PRODUCT-NON-GOALS |
| D5 | May household content go to a hosted model? | (a) Never. (b) Only to a provider that a manager chose and members can see. (c) As (b) for ordinary requests; documents stay local | (c). The product supports hosted providers today. This is wider than two agent proposals, which allowed only a local model | BR-HOUSEHOLD-CONTENT-PROCESSING |
| D6 | Keep the phased roadmap as a constraint? | (a) Retire it; keep its ideas as an unapproved list. (b) Rewrite it | (a). #442 holds the sequence | CON-PRODUCT-PHASED-ROADMAP |
| D7 | May a child with a linked account confirm changes? | (a) Yes, the same ones they can make in the web app. (b) Shopping only. (c) No | (a), because the sources only say "linked member" | FR-TELEGRAM-HOUSEHOLD-ACTIONS |

**Proposed thresholds.** These are candidates for the owner to accept, change or postpone until there is a measurement. None is agreed.

| Measure | Baseline | Proposal | Basis |
| --- | --- | --- | --- |
| Agenda or list answer in the group, 95th percentile | Not measured in the group. The Agenda API takes 108 ms | 5 seconds | Leaves room for Telegram; no model is involved |
| Request that needs interpretation, 95th percentile | Not measured. An agent run takes 4.4 s on average | 15 seconds | About three times the average run |
| Wrong household changes in 50 reviewed Spanish requests | Not measured | 0 | Each change is shown before it is applied |
| Requests understood or clarified correctly in the same set | Not measured | 45 of 50 | Judgement; adjust after the first run |
| Time to confirm an offer | 10 minutes in the code | 10 minutes | Current behaviour, never approved |

Please also confirm three decisions that earlier drafts attribute to the owner on 22 December 2026: recovery after outages of any length without verifying the group again; no Inbox or web setup before the first group change; and Inbox and Chats removed from everyday navigation.

## Before Applying

- A manager has reviewed the proposals still pending in Inbox.
- Members can create a dated timeline note and a Plan reminder without Inbox. The API supports both, but no screen that creates them was found.
- D1 to D7 are answered, and the text follows the answers.

These are conditions for applying the change, so the accepted Inbox text stays in force until they are met.

## Product Acceptance

- Alternating between two shopping lists, adding stated quantities and marking products bought each needs one confirmation and changes the household once, also when messages repeat.
- A Plan requested in the group appears in the household and member Agenda and in the Day, Week and Month views.
- Nobody else can confirm a member's offer. An expired, cancelled or no longer valid offer changes nothing and says why.
- With agents and models stopped, the group still answers about today and about shared lists.
- After a six-hour outage with the same members, the group works without setup. With a changed audience it stays paused.
- No interface accepts new notes, approvals, web messages or assistant requests. Earlier records keep their access rules.
- OpenSpec, architecture and design documents that cite changed artifacts are updated in the pull request that applies this change.

## Out of Scope

- Group requests for tasks, routines, meals, assets, Plan updates, reminders or Plans for other people. Each needs its own refinement under [#440](https://github.com/juangcarmona/domusmind/issues/440).
- Immediate changes with Undo, private Telegram chats, voice, other messaging channels and calendar write-back.
- Finance, property management and the 49 roadmap ideas in the superseded CHG-ROADMAP.
- Approving or applying this change, importing repositories, deploying, or changing providers.
