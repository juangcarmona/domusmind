---
id: CHG-PLATFORM-CONSOLIDATION
type: product-change
title: "One family platform, with everyday requests finished in the family group"
status: draft
base-revision: 120f779911d938e8dad292ef1e68b3168349ee78
operations:
  add:
    - BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
    - BR-DIRECT-READS-WITHOUT-AGENTS
    - BR-FAMILY-ACTION-CONFIRMATION
    - BR-HOUSEHOLD-CONTENT-PROCESSING
    - BR-INTERPRETATION-HAS-NO-AUTHORITY
    - FR-TELEGRAM-HOUSEHOLD-ACTIONS
    - FR-TELEGRAM-RESUME-AFTER-OUTAGE
    - JRN-ASK-THE-AGENTS-IN-PRIVATE
    - JRN-FAMILY-PLAN-FROM-THE-GROUP
    - JRN-FAMILY-SHOP-FROM-THE-GROUP
    - LC-FAMILY-ACTION-OFFER
    - QR-FAMILY-REQUEST-RELIABILITY
    - SB-CHAT-MANAGER-READS-CHILD
    - SB-CHAT-PRIVATE-STAYS-PRIVATE
    - SB-FAMILY-ACTION-EXPIRED
    - SB-FAMILY-ACTION-OTHER-MEMBER
    - SB-FAMILY-ACTION-OVERLAP
    - SB-FAMILY-ACTION-REPEATED
    - SB-FAMILY-SHOPPING-IMMEDIATE
    - SB-FAMILY-SHOPPING-UNDO
    - SB-FAMILY-SHOPPING-UNDO-CHANGED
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
    - BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY
    - BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS
    - BR-CHAT-ASSISTANT-READ-ONLY
    - BR-CHAT-MEMBER-ACCESS
    - BR-INBOX-REVIEW-AND-EXECUTION
    - BR-LISTS-PRIVATE-LIST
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
    - FR-LISTS-PRIVATE-LIST
    - FR-TELEGRAM-REPLY
    - JRN-CHAT-REVIEW-HOUSEHOLD-ACTION
    - LC-INBOX-PROPOSAL
    - QR-ASSISTANT-PROVIDER-PRIVACY
    - QR-CHAT-PRIVATE-CONTENT
    - QR-INBOX-PRIVATE-HOUSEHOLD-DATA
    - QR-TELEGRAM-PRIVACY
    - SB-CHAT-PRIVATE-ACTION-STAYS-PRIVATE
    - SB-CHAT-STAGE-PLAN-PROPOSAL
    - SB-INBOX-APPLIED-PROPOSAL-CANNOT-EXECUTE-AGAIN
    - SB-INBOX-APPLY-PROPOSAL
    - SB-INBOX-APPROVE-PROPOSAL
    - SB-INBOX-CAPTURE-NOTE
    - SB-INBOX-INTERPRET-NOTE
    - SB-INBOX-INVALID-PROPOSAL
    - SB-INBOX-REAPPROVE-CORRECTED-PROPOSAL
    - SB-INBOX-RECOVER-UNAPPLIED-FAILURE
    - SB-INBOX-REJECT-PROPOSAL
    - SB-INBOX-UNAUTHORIZED-PROPOSAL
    - SB-TELEGRAM-ACTION-TO-INBOX
    - TERM-ASSISTANT-PROVIDER-TARGET
    - TERM-ASSISTANT-RESPONSE
    - TERM-CHAT-MESSAGE
    - TERM-CHAT-THREAD
    - TERM-INBOX-ITEM
    - TERM-INBOX-PROPOSAL
    - TERM-TELEGRAM-EXPLICIT-MENTION
    - TERM-TELEGRAM-GROUP-ANSWER
    - UC-AGENDA-VIEW-MEMBER-AGENDA
    - UC-CHAT-ASK-ASSISTANT
    - UC-CHAT-USE-CONVERSATIONS
    - UC-INBOX-CAPTURE-AND-REVIEW
    - UC-LISTS-MAKE-LIST-PRIVATE
    - UC-TELEGRAM-ASK
    - UC-TELEGRAM-CONFIGURE-JOB
  remove: []
unaffected:
  - scope: product
    cause: CON-PRODUCT-CURRENT-SCOPE
    relationship: applies-to
    cause-digest: sha256:86b71111215cc3162c7edf7e655388197d920deb7cd5b1f814006d2e33e8de0a
    reason: "The constraint applies to the whole product. Every accepted artifact that mentions Inbox, Chats, Telegram, documents, the assistant or roadmap phases was read; impact-review.md lists the outcome."
  - scope: product
    cause: CON-PRODUCT-NON-GOALS
    relationship: applies-to
    cause-digest: sha256:564166261ad3b1af7bbefcfa94c3e545f0b30228ee09de4b6ab5532c9c95e50d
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
    cause-digest: sha256:e5a32bbda5505a8ab2530c32ed5f7b540413a1336a64e0552872edce0a3f1a48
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
    cause-digest: sha256:03dc3452187f02e9a667de37bdeeccf35b2685f52418d40f7b02eca33be4b1ec
    reason: "A member may ask for a Plan for themselves in the group or in Chats and confirms it once. Calendar still validates and owns it, and imported entries never become Plans."
  - id: BC-FAMILY
    cause: BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
    relationship: applies-to
    digest: sha256:1b48c9a4b2eba0dfb34314f7afbe1b5801e4f8c41e0ab5a586a9e7da57f7ee4f
    cause-digest: sha256:f0966cb4ea16768d00328f63cb96e0b78ef004d1cc80f26e0cf2705d26299810
    reason: "The context already defines managers and the Child role. The new rule uses both and changes neither."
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
    cause-digest: sha256:03dc3452187f02e9a667de37bdeeccf35b2685f52418d40f7b02eca33be4b1ec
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
    cause-digest: sha256:03dc3452187f02e9a667de37bdeeccf35b2685f52418d40f7b02eca33be4b1ec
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
    cause-digest: sha256:03dc3452187f02e9a667de37bdeeccf35b2685f52418d40f7b02eca33be4b1ec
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
    cause-digest: sha256:03dc3452187f02e9a667de37bdeeccf35b2685f52418d40f7b02eca33be4b1ec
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
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "List ownership, structure and projection do not depend on where the change was requested."
  - id: BR-LISTS-HOUSEHOLD-SCOPED
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:4b6ceded7b878e265d641f2ebf7a89d99c1d32e15cf0c25231c8591d1d76f199
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "List ownership, structure and projection do not depend on where the change was requested."
  - id: BR-LISTS-ITEM-IS-NOT-A-TASK
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:3d1bef6b9be254d8683460f8e32fdc7e3dfe406720927975e5ec5dbc646f1faa
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "List ownership, structure and projection do not depend on where the change was requested."
  - id: BR-PRODUCT-HOUSEHOLD-LANGUAGE
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:4cd49287d1f3497a9d6c1d3bbeed577f7bc501645133e490326fe48cacf6f7ef
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "List ownership, structure and projection do not depend on where the change was requested."
  - id: BR-TELEGRAM-DELIVERY
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:0daf37ca1fa32a9ea7badb69a37cff8eecd545f8b44ca2905cab338f583330ee
    cause-digest: sha256:dc340679e5542d405ae9b229798a62e18104319df346c6812b1becfdc3e1b531
    reason: "The rule already separates delivery, publication and household actions. It stays valid when members change something from the group."
  - id: BR-TELEGRAM-JOB-POLICY
    cause: BC-CHATS
    relationship: applies-to
    digest: sha256:35acd47ae7e4a3596641b7cf921f64d08b8dad928296ac3c54ce451bfe5f26f1
    cause-digest: sha256:dc340679e5542d405ae9b229798a62e18104319df346c6812b1becfdc3e1b531
    reason: "The rule already separates delivery, publication and household actions. It stays valid when members change something from the group."
  - id: CON-LISTS-ITEM-CAPABILITY-BOUNDARY
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:f0b4e3bfe38b1249e7261996f8b21420e271b1c5ee0d349e7a42264f23bdfe9e
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "Requests from the group or Chats add a name and quantity only. No assignee or status is introduced."
  - id: CON-PRODUCT-HOUSEHOLD-ASSETS-BOUNDARIES
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:cdc3766e60717f042d2a1c5b99f93b4e62ec710bfaa9fa7c4b7fe798d661a659
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "List ownership, structure and projection do not depend on where the change was requested."
  - id: CON-PRODUCT-SEPARATE-AXES
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:f0adb53673dfbfd7051791182578f9ee2f44e0a37b7699c16258854579342a13
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "List ownership, structure and projection do not depend on where the change was requested."
  - id: FR-AGENDA-ENTRY-TYPES-DISTINGUISHABLE
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: derived-from
    digest: sha256:153e467b9bce79cc6090ee57380de4fb8ddeb255069088d495aff8cb73080757
    cause-digest: sha256:f78dde4ce1b2758c6d786113e7b59d2df971ad8fbf2d36afa7d57009987b2a9b
    reason: "What Member scope contains and how it looks are unchanged. A manager viewing a child now sees the same content as the child."
  - id: FR-AGENDA-EXTERNAL-ENTRY-PRESENTATION
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: derived-from
    digest: sha256:ba4ab90479187bd041f38b0cd6513153f5eaea9d0560f49cf127e125696370b0
    cause-digest: sha256:f78dde4ce1b2758c6d786113e7b59d2df971ad8fbf2d36afa7d57009987b2a9b
    reason: "What Member scope contains and how it looks are unchanged. A manager viewing a child now sees the same content as the child."
  - id: FR-AGENDA-HOUSEHOLD-TIMELINE
    cause: BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY
    relationship: derived-from
    digest: sha256:59ee527f3c3b47e2d6e747ad3374de5794d21c2b28897ff86548ccc936638df3
    cause-digest: sha256:4be5f44527bd10fcc0f0888d0a6ef643f3287a3f0227b8e94caf12d9bd6609a3
    reason: "Household scope still excludes external entries, and Member scope still shows only those of the person viewed."
  - id: FR-AGENDA-MEMBER-AGENDA
    cause: BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY
    relationship: derived-from
    digest: sha256:328356fe526ea42592dbe73abaf794a0e32b7764d771baffe1ce7bfd2ac462db
    cause-digest: sha256:4be5f44527bd10fcc0f0888d0a6ef643f3287a3f0227b8e94caf12d9bd6609a3
    reason: "Household scope still excludes external entries, and Member scope still shows only those of the person viewed."
  - id: FR-AGENDA-MEMBER-AGENDA
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: derived-from
    digest: sha256:328356fe526ea42592dbe73abaf794a0e32b7764d771baffe1ce7bfd2ac462db
    cause-digest: sha256:f78dde4ce1b2758c6d786113e7b59d2df971ad8fbf2d36afa7d57009987b2a9b
    reason: "What Member scope contains and how it looks are unchanged. A manager viewing a child now sees the same content as the child."
  - id: FR-AGENDA-MEMBER-DAY-TIMELINE
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: derived-from
    digest: sha256:dba2518b34ec42da83ed0197b47cb2db345d57c2ba76b32d86e58ebc3724f564
    cause-digest: sha256:f78dde4ce1b2758c6d786113e7b59d2df971ad8fbf2d36afa7d57009987b2a9b
    reason: "What Member scope contains and how it looks are unchanged. A manager viewing a child now sees the same content as the child."
  - id: FR-AGENDA-WEEK-VIEW
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: derived-from
    digest: sha256:dfda5d1785c059561d2d320f299c6a2d9643d9c243aaad224f7daad10ba9533c
    cause-digest: sha256:f78dde4ce1b2758c6d786113e7b59d2df971ad8fbf2d36afa7d57009987b2a9b
    reason: "What Member scope contains and how it looks are unchanged. A manager viewing a child now sees the same content as the child."
  - id: FR-ASSISTANT-CONFIGURE-PROVIDERS
    cause: TERM-ASSISTANT-PROVIDER-TARGET
    relationship: uses-terms
    digest: sha256:cbc68a46b1c8cdec569c82e15ae1ae4de01a615795e09a8f543c24e2ad215d99
    cause-digest: sha256:e451a68c6cc7a820b44f778d51cae4247627c80ea31a0a3bc3e4b92af69829cd
    reason: "Only the purpose of a request was reworded. Selection, order, fallback and disclosure are unchanged."
  - id: FR-CALENDAR-MANAGER-CONNECTION-SUMMARY
    cause: BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS
    relationship: derived-from
    digest: sha256:da1369b92a49ecee17a11e5adeb7c9ba3cc14b89d1e87e989cc3ef0c906263ba
    cause-digest: sha256:85dca005c7927cd1a1eda499866fd2b50a414c5012e12f336c79aaddbc228cd5
    reason: "The connection summary still shows status only. Managers see the entries of a child in the Agenda of that child, not here."
  - id: FR-CALENDAR-SHOW-CONNECTION-STATUS
    cause: BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS
    relationship: derived-from
    digest: sha256:49e6cb0c06c0278bef22fced1c67a24cc388fdbe533f10582bc25acd308bf39e
    cause-digest: sha256:85dca005c7927cd1a1eda499866fd2b50a414c5012e12f336c79aaddbc228cd5
    reason: "The connection summary still shows status only. Managers see the entries of a child in the Agenda of that child, not here."
  - id: FR-LISTS-PLAN-LIST-CUE
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: derived-from
    digest: sha256:81912e77e4934b36cf350a287e610201ff95a73d7e1f8ae8ccb3e773e748e352
    cause-digest: sha256:f78dde4ce1b2758c6d786113e7b59d2df971ad8fbf2d36afa7d57009987b2a9b
    reason: "The cue between a Plan and its list does not depend on who is viewing."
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
  - id: JRN-CALENDAR-BRING-OUTLOOK-INTO-AGENDA
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: steps[].use-case
    digest: sha256:525b0a9415a662490181aa092811e0cad1f0c48fffd408f3d2505c8e70a4dc05
    cause-digest: sha256:f78dde4ce1b2758c6d786113e7b59d2df971ad8fbf2d36afa7d57009987b2a9b
    reason: "The journey is the same for the person whose calendar it is."
  - id: JRN-PRODUCT-WHAT-MATTERS-TODAY
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: steps[].use-case
    digest: sha256:f362293fcb9ea9d94e0e798ad0d8bfbcc4fd315f5bb4e703996753fa297d53f1
    cause-digest: sha256:f78dde4ce1b2758c6d786113e7b59d2df971ad8fbf2d36afa7d57009987b2a9b
    reason: "The journey is the same for the person whose calendar it is."
  - id: LC-EXTERNAL-CALENDAR-CONNECTION
    cause: BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS
    relationship: transitions[].governed-by
    digest: sha256:04f6d9502ca9d27cab5239ef3a179979ad42aa0a2b4cf67d11d87916f80ce7ec
    cause-digest: sha256:85dca005c7927cd1a1eda499866fd2b50a414c5012e12f336c79aaddbc228cd5
    reason: "Only the owner still connects and disconnects. No state or transition changes."
  - id: QR-AGENDA-MOBILE-PARITY
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: applies-to
    digest: sha256:7096274135e4808dfaec9a30523645cebc0e11bfad842b073078f08052633187
    cause-digest: sha256:f78dde4ce1b2758c6d786113e7b59d2df971ad8fbf2d36afa7d57009987b2a9b
    reason: "The views and their behaviour on a phone are unchanged."
  - id: QR-LISTS-REAL-TIME-SHARING
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:f6395989e6f67550ef00dca8128c89a18c06d7f918afd3c90d3300b5e2c64b9e
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "A change made from the group or Chats must reach open lists like any other. The requirement and its existing gap are unchanged."
  - id: SB-AGENDA-HOUSEHOLD-EXCLUDES-EXTERNAL
    cause: BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY
    relationship: illustrates
    digest: sha256:7783dc44b8b6ab700b8fb8b48ee763fe3e9b904ff78b9b37b7169da7ebad11a5
    cause-digest: sha256:4be5f44527bd10fcc0f0888d0a6ef643f3287a3f0227b8e94caf12d9bd6609a3
    reason: "External entries still never appear in Household scope, including those of a child."
  - id: SB-AGENDA-MEMBER-HOUSEHOLD-PLAN-WITHOUT-PARTICIPANTS
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: illustrates
    digest: sha256:d8d590d90b5ca72952ef0cb73e71e4fe022c50e4fe547cf21da0150a1eb8af53
    cause-digest: sha256:f78dde4ce1b2758c6d786113e7b59d2df971ad8fbf2d36afa7d57009987b2a9b
    reason: "The example stays true for the person whose Agenda it shows."
  - id: SB-AGENDA-MEMBER-INCLUDES-IMPORTED
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: illustrates
    digest: sha256:2e6e2071df4c87715883ec209e11c2f221c09046119a4bc5b393f3a1644c8370
    cause-digest: sha256:f78dde4ce1b2758c6d786113e7b59d2df971ad8fbf2d36afa7d57009987b2a9b
    reason: "The example stays true for the person whose Agenda it shows."
  - id: SB-AGENDA-MEMBER-LIST-ITEMS-READ-ONLY
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: illustrates
    digest: sha256:8231ad3d04776f037c212779854491d81a971d0eca1fd320e617a373d65c93df
    cause-digest: sha256:f78dde4ce1b2758c6d786113e7b59d2df971ad8fbf2d36afa7d57009987b2a9b
    reason: "The example stays true for the person whose Agenda it shows."
  - id: SB-CALENDAR-CATCH-UP-ON-AGENDA-OPEN
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: illustrates
    digest: sha256:ac3ec6421a6dcf9c4c0f0a07350c93e5be1f7dc0faa0400a1b3b33d9d9e48404
    cause-digest: sha256:f78dde4ce1b2758c6d786113e7b59d2df971ad8fbf2d36afa7d57009987b2a9b
    reason: "The example is about a person opening their own Agenda, which still triggers the catch-up. A manager opening the Agenda of a child does not."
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
    cause-digest: sha256:ad2d748f39c23832f9cafe96bde9ee8f33d25e18703823b5de55a34c2adf57d9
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
    cause-digest: sha256:da2885e687c5856a093df8b394c504619c307efcdf7231faad80d1d1ad7ccc79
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
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-CHECKED-ITEM
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:92b2028e2e875bd9b994751aa25de16c9928b4204734ca2cfe7a77e1ff1bd94b
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-ITEM-IMPORTANCE
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:e3bbf50c0811e62b653decd8f04508de22754a2f836fd939ffa7cd4fe1ac0de7
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-ITEM-REPEAT-RULE
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:c17e5b8a9590f4c589c30a6ced4799cd5dc4c15de14f93839ab3529e13e952b4
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-ITEM-TEMPORAL-FIELDS
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:15498c7a4246e94ae298569f73d3f6cfa6efdbc366631baae6fe03a5fc8b8578
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-LIST
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:3972250cf543d9e8e6ea53b2472fb03ba2328475f47ab3202b4e867781b0fd48
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-LIST-ITEM
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:c6112cdc3c6f6573d978a595cec94145f47269189357e3e50257d39667ca56ee
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-LIST-KIND
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:2f2700e38b8910125fd9b57d88c64cc3dac9bc863978f52bd2924010052b483e
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-PROJECTED-LIST-ITEM
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:1d7dee71c8e9ef330968975a9a7b48e15b547f1b823286d462ab6b5ed059078f
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-TELEGRAM-ATTRIBUTION
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:5ca0df98e99444ab98782d464d2326dd1af1e627240f8b7a72a1cc8f4351ee5e
    cause-digest: sha256:dc340679e5542d405ae9b229798a62e18104319df346c6812b1becfdc3e1b531
    reason: "Answers and publications keep this attribution. The reply to a change goes to the member who asked, and only that member can confirm or undo it."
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
    cause-digest: sha256:dc340679e5542d405ae9b229798a62e18104319df346c6812b1becfdc3e1b531
    reason: "The definition is unchanged and still belongs to the family conversation."
  - id: TERM-TELEGRAM-BOT-IDENTITY
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:04ec63cba2ff4a52b9856c217609d7196ef1a99758a64fc62bcd1ec466e7124f
    cause-digest: sha256:dc340679e5542d405ae9b229798a62e18104319df346c6812b1becfdc3e1b531
    reason: "The definition is unchanged and still belongs to the family conversation."
  - id: TERM-TELEGRAM-DELIVERY-OUTCOME
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:57a7ebd83f1d9fdea0c545d6a65413e4b22f5f312163c4570329a55ac0f2267a
    cause-digest: sha256:dc340679e5542d405ae9b229798a62e18104319df346c6812b1becfdc3e1b531
    reason: "The definition is unchanged and still belongs to the family conversation."
  - id: TERM-TELEGRAM-FAMILY-GROUP
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:ef2d427deb7beebc69409a292cb9ae9181cf49ba4a4ad3668d45cdd460ba2c94
    cause-digest: sha256:dc340679e5542d405ae9b229798a62e18104319df346c6812b1becfdc3e1b531
    reason: "The definition is unchanged and still belongs to the family conversation."
  - id: TERM-TELEGRAM-JOB-AUTHORIZATION
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:9925794b1be6696a5f5ac1cd2fe8c54182f1c4da36b0c5202bfa7e4b57d92611
    cause-digest: sha256:dc340679e5542d405ae9b229798a62e18104319df346c6812b1becfdc3e1b531
    reason: "The definition is unchanged and still belongs to the family conversation."
  - id: UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
    cause: BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY
    relationship: governed-by
    digest: sha256:06da1c10928a2e14a7b2ace4e421c5d68123aa381fe516d913f405bbf4a88893
    cause-digest: sha256:4be5f44527bd10fcc0f0888d0a6ef643f3287a3f0227b8e94caf12d9bd6609a3
    reason: "Household scope still excludes external entries, including those of a child."
  - id: UC-ASSISTANT-CONFIGURE-PROVIDERS
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:4368dc7f90d60dfc87ce6d3313e2865ec897854ece9e4cbc1f064356c53a4820
    cause-digest: sha256:dc340679e5542d405ae9b229798a62e18104319df346c6812b1becfdc3e1b531
    reason: "Managers still choose and order providers. BR-HOUSEHOLD-CONTENT-PROCESSING limits what may be sent to them."
  - id: UC-ASSISTANT-CONFIGURE-PROVIDERS
    cause: QR-ASSISTANT-PROVIDER-PRIVACY
    relationship: applies-to
    digest: sha256:4368dc7f90d60dfc87ce6d3313e2865ec897854ece9e4cbc1f064356c53a4820
    cause-digest: sha256:53c54e57872a7a64589fc061ad86f73f462ff8e234652657ed0b76d068c86b1d
    reason: "Provider configuration and disclosure are unchanged. The requirement now also covers questions from the family group."
  - id: UC-ASSISTANT-CONFIGURE-PROVIDERS
    cause: TERM-ASSISTANT-PROVIDER-TARGET
    relationship: uses-terms
    digest: sha256:4368dc7f90d60dfc87ce6d3313e2865ec897854ece9e4cbc1f064356c53a4820
    cause-digest: sha256:e451a68c6cc7a820b44f778d51cae4247627c80ea31a0a3bc3e4b92af69829cd
    reason: "Only the purpose of a request was reworded. Selection, order, fallback and disclosure are unchanged."
  - id: UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    cause: BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS
    relationship: governed-by
    digest: sha256:eaf278bf6b3a77c0dc9ff934b444ab82b5aa23dac9c882f3c16ed698f1f410ff
    cause-digest: sha256:85dca005c7927cd1a1eda499866fd2b50a414c5012e12f336c79aaddbc228cd5
    reason: "Each person still manages only their own connections. Reading the entries of a child happens in the Agenda."
  - id: UC-CALENDAR-CONNECT-OUTLOOK
    cause: BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS
    relationship: governed-by
    digest: sha256:2b5979801bddd1324f3c23b0958b000afe550e98e17a11ce792c2ea54235c034
    cause-digest: sha256:85dca005c7927cd1a1eda499866fd2b50a414c5012e12f336c79aaddbc228cd5
    reason: "Each person still manages only their own connections. Reading the entries of a child happens in the Agenda."
  - id: UC-CALENDAR-DISCONNECT-EXTERNAL-CALENDAR
    cause: BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS
    relationship: governed-by
    digest: sha256:3a3e5fa7533474185fbda7d556bb496ff71feb16302a5e219ff587eba5a386bc
    cause-digest: sha256:85dca005c7927cd1a1eda499866fd2b50a414c5012e12f336c79aaddbc228cd5
    reason: "Each person still manages only their own connections. Reading the entries of a child happens in the Agenda."
  - id: UC-CALENDAR-REVIEW-HOUSEHOLD-CONNECTION-STATUS
    cause: BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS
    relationship: governed-by
    digest: sha256:9fc803df49ea02a3ea910621573a8b7758008afdb6a8f6b4ca54c63f8783f7ce
    cause-digest: sha256:85dca005c7927cd1a1eda499866fd2b50a414c5012e12f336c79aaddbc228cd5
    reason: "Each person still manages only their own connections. Reading the entries of a child happens in the Agenda."
  - id: UC-CALENDAR-SYNC-EXTERNAL-CALENDAR
    cause: BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS
    relationship: governed-by
    digest: sha256:20397f50049cb36f540d4e65b7989c0f38be858535349e86daf4790319b37fe4
    cause-digest: sha256:85dca005c7927cd1a1eda499866fd2b50a414c5012e12f336c79aaddbc228cd5
    reason: "Each person still manages only their own connections. Reading the entries of a child happens in the Agenda."
  - id: UC-CALENDAR-VIEW-EXTERNAL-CALENDAR-CONNECTIONS
    cause: BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS
    relationship: governed-by
    digest: sha256:09ca70bdc65ecc976066fc489d5ff484ddd1869db1a39787832ede655e23c13b
    cause-digest: sha256:85dca005c7927cd1a1eda499866fd2b50a414c5012e12f336c79aaddbc228cd5
    reason: "Each person still manages only their own connections. Reading the entries of a child happens in the Agenda."
  - id: UC-LISTS-ADD-ITEM
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:225a14936af4adf944fc467e7ade4f6dd560a20d6937dac48be51c3afd26663a
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The web flow is unchanged. A member may also add products from the group or Chats, and Lists validates them in the same way."
  - id: UC-LISTS-ARCHIVE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:1b1904e7a6583bce2e708950e1b87060cdf5c7ac0ae7432036226211825a0cde
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The web flow is unchanged, and neither the family group nor Chats can do this."
  - id: UC-LISTS-BROWSE-LISTS
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:3edc8eb98802d84347ef8ae624a29dc866c5dcf0939db22a0067288b42f87f7b
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The web flow is unchanged. Reading shared lists in the group already follows FR-TELEGRAM-REPLY."
  - id: UC-LISTS-CLEAR-ITEM-SCHEDULE
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:05f0d58c57bd00c204408ac467a377cf46cb4cd0c45a8ac8c55b715000691046
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The web flow is unchanged, and neither the family group nor Chats can do this."
  - id: UC-LISTS-CREATE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:82df9acf755674420aae2f412b71663853188987c855c12931e78c38a4db8f4d
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The web flow is unchanged. A member may also create a named shared list from the group or Chats, and Lists validates it in the same way."
  - id: UC-LISTS-DELETE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:0c3a0dbbd19ff377fb4f71886f1ed876905cbf334a4906f34585c66da568ead0
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The web flow is unchanged, and neither the family group nor Chats can do this."
  - id: UC-LISTS-OPEN-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:8e1a65110f288baa5f7fb827197590037cb9e7255c9cb1d61ac0c85d656cfa10
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The web flow is unchanged. The group and Chats link to it after a change."
  - id: UC-LISTS-REMOVE-ITEM
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:2a51e7adc13cc1faedcd697f14bad87a91fbc9b9ec7eaf3056c0b7d3769c8a33
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The web flow is unchanged. A member may also remove products from the group or Chats, and Lists validates it in the same way."
  - id: UC-LISTS-REORDER-ITEMS
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:c2f711de4be452a677c289178af777c6ef0ad86bcf2470b02f6302c3beede29b
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The web flow is unchanged, and neither the family group nor Chats can do this."
  - id: UC-LISTS-RESTORE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:8d6749745dfdea956d173ff87481388095f41038b3308451ff609703da340667
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The web flow is unchanged, and neither the family group nor Chats can do this."
  - id: UC-LISTS-SCHEDULE-ITEM
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:675600256096facb5293fcbf96e179ba667cd76c400e91d3d7ddf8f1ac5dcff7
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The web flow is unchanged, and neither the family group nor Chats can do this."
  - id: UC-LISTS-SEE-ITEMS-IN-AGENDA
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:19f437a80c20b0934963cfd836845c4f7d45d3caa9e31b73984860dfd63cc900
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "Agenda answers in the group follow the same projection of shared items. Items are still edited only in Lists."
  - id: UC-LISTS-SET-ITEM-IMPORTANCE
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:e9ee3917dd20c6c3b2489bb69338cd8b42597b8011f48d62341f7cd4afd1c8e7
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The web flow is unchanged, and neither the family group nor Chats can do this."
  - id: UC-LISTS-TOGGLE-ITEM
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:591b03f8b2639723dea6a3788c966a07d62a753f8b135195463a686386cb656b
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The web toggle is unchanged. FR-TELEGRAM-HOUSEHOLD-ACTIONS defines the different behaviour in the group and Chats, where marking a product bought never switches it back."
  - id: UC-LISTS-UPDATE-ITEM
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:da03e156bcb1280aeb5b60d118c85ad437d579fb7b4e5d14331e229d7b51cdc9
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The web flow is unchanged, and neither the family group nor Chats can do this."
  - id: UC-LISTS-UPDATE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:beeba258dbe3f6ba50f32647f6b064962b1f00a98e110f816e1f4f75f702b52a
    cause-digest: sha256:34deb56491a68aeddc6f1103b6fa1be83c0e767e89f4f0d2661c7c09a5ad8caf
    reason: "The web flow is unchanged, and neither the family group nor Chats can do this."
  - id: UC-TELEGRAM-PAIR-GROUP
    cause: ACT-TELEGRAM-BOT
    relationship: supporting-actors
    digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
    cause-digest: sha256:3289f551927d612dc8a61037382ee7b55e0c3f8e5168600ba220212c75114199
    reason: "The bot still only carries messages here. Pairing stays a manager decision and publications still change nothing."
  - id: UC-TELEGRAM-PAIR-GROUP
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
    cause-digest: sha256:dc340679e5542d405ae9b229798a62e18104319df346c6812b1becfdc3e1b531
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
    cause-digest: sha256:50ab581496fc2835158e5cd8d20057290dc55c9d081d26684eb7a28e7675d5d4
    reason: "Pairing and publication keep the same data limits. The added text covers open offers, Undo and current-list hints only."
  - id: UC-TELEGRAM-PUBLISH
    cause: ACT-TELEGRAM-BOT
    relationship: supporting-actors
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:3289f551927d612dc8a61037382ee7b55e0c3f8e5168600ba220212c75114199
    reason: "The bot still only carries messages here. Pairing stays a manager decision and publications still change nothing."
  - id: UC-TELEGRAM-PUBLISH
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:dc340679e5542d405ae9b229798a62e18104319df346c6812b1becfdc3e1b531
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
    cause-digest: sha256:50ab581496fc2835158e5cd8d20057290dc55c9d081d26684eb7a28e7675d5d4
    reason: "Pairing and publication keep the same data limits. The added text covers open offers, Undo and current-list hints only."
  - id: UC-WEB-MANAGE-SETTINGS
    cause: BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS
    relationship: governed-by
    digest: sha256:7e168c902564d7bc6f54495ca764cc3cb6e7976fb327cba962a3176fad2ce07a
    cause-digest: sha256:85dca005c7927cd1a1eda499866fd2b50a414c5012e12f336c79aaddbc228cd5
    reason: "Each person still manages only their own connections. Reading the entries of a child happens in the Agenda."
---

## Problem

The owner chose one DomusMind platform in [#442](https://github.com/juangcarmona/domusmind/issues/442) and wants everyday requests finished where they are asked. The accepted definition says the opposite: about 20 artifacts require Inbox or describe it as the way to act. The owner does not see what Inbox is for, and nobody uses the web app for daily work yet.

The code on `main` has already moved. It accepts confirmed shopping changes and Plans from the family group. That is evidence of behaviour, not approval.

## Intended Product Outcome

A member writes in the family group, or in private to the agents in Chats, and the thing is done. Small shopping changes happen at once and can be undone. Changes with consequences are confirmed once. Agenda keeps its household and member scopes and its Day, Week and Month views. The group works again by itself after a power cut. Inbox disappears.

## Rationale

### Owner decisions, 23 December 2026

The owner answered these questions one at a time. Quoted answers are verbatim; dictation errors are kept, and "head" is Herd. Where the owner picked an offered option, the option is given.

| ID | Question | Answer | What it changed |
| --- | --- | --- | --- |
| D1 | When does a requested change need confirmation? | "Un híbrido entre A y B, quiza dependa de la tarea pedida, habría que ver si es trivial (añadir o quitar leche dfe una lsita de la compra es trivial, crear un usuario o cancelar un evento programado no es trivial... ES MUY EVIDENTE QUE NO TODO ES AU¨TOMATICO Y QUE NO TODO REQUIERE DOBLE CONFIRMACIÓN (y más si hay acciones que se piueden deshacer fáiclmente)". Then, for the cases in between: creating a list is immediate, and creating a Plan is confirmed | BR-FAMILY-ACTION-CONFIRMATION, three shopping examples |
| D2 | What remains of Inbox and Chats? | "A ver, ahora mismo nadie está usando la página web ni esta aplicación. No creo que haya nada ni en inbox ni en chats. Nunca he entendido para qué sirve inbox. (…) igual los chats son conversaciones con heads y con los agentes directamente (…) Igual lo que podemos traer es head aquí dentro de los chats. (…) Igual podríamos tener también conversaciones entre familias o notas para uno mismo. (…) Pero para eso ya existe WhatsApp." Then confirmed: Inbox disappears; Chats becomes private conversations with the agents under the same rules as Telegram, without messages between people or personal notes | Inbox deprecated; BC-CHATS and its artifacts rewritten |
| D3 | What if a new Plan overlaps a commitment? | Show it, and the member decides | SB-FAMILY-ACTION-OVERLAP |
| D4 | Where does someone ask something in private? | Answered by D2: in Chats | UC-CHAT-ASK-ASSISTANT. A private Telegram chat stays outside the product, as in the accepted text |
| D5 | May household content go to a hosted model? | Yes, to a provider that a manager chose and members can see, except documents | BR-HOUSEHOLD-CONTENT-PROCESSING |
| D6 | Keep the phased roadmap? | Retire it | CON-PRODUCT-PHASED-ROADMAP deprecated |
| D7 | May a child with a linked account request changes? | Yes, the same ones they can make in the web app | UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION, FR-TELEGRAM-HOUSEHOLD-ACTIONS |
| D17 | Who can read a child's private conversations with the agents? | Household managers, and the child knows from the start | BR-CHAT-MEMBER-ACCESS, SB-CHAT-MANAGER-READS-CHILD |
| D15 | Can a child keep anything from the parents? | "Los menores están supeditados a los padres. Esto es de familia. Ninguno de mis hijos me va a ocultar nada, ni con quién tiene planes, ni lo que piensa hacer. (…) Tampoco sus conversaciones." Then confirmed: Plans, private lists, external calendar, documents and conversations, and the child knows | BR-CHILD-INFORMATION-OPEN-TO-MANAGERS; the rules on private lists and external calendars gain that exception |

In the D2 answer the owner also gave a direction for architecture: "Head como tal ya no tiene sentido de forma aislada. Luego, head debería ser un módulo dentro de el backend de DomusMind. No sé si un microservicio aparte o otro módulo dentro del monolito." That is recorded for [#445](https://github.com/juangcarmona/domusmind/issues/445) as decision A3. It does not change this change's behaviour.

### Why the definition looks like this

- **Decisions stay explicit.** A clear request for a small reversible change is a decision. Everything else is shown and confirmed once. The owning area always checks the change.
- **One set of rules.** The group and Chats differ in who can read the conversation, not in how changes work.
- **Privacy is not weakened.** Ordinary conversation in the group is never processed, as the accepted rule says. A private conversation belongs to one member; managers can read only a child's.
- **The model says what, not how.** Aspire, repository layout, migration and delivery automation belong to #445, [#455](https://github.com/juangcarmona/domusmind/issues/455) and [#456](https://github.com/juangcarmona/domusmind/issues/456). See the [requirement map](impact-review.md#what-replaced-the-previous-draft).

The platform definition is split so that each part can be reviewed on its own. The parts are applied in this order:

| Order | Product Change | Covers |
| --- | --- | --- |
| 1 | This change | Platform scope, conversations and changes, end of Inbox, outage recovery |
| 2 | [Household documents and answers](../chg-household-documents-and-answers/change.md) | Originals, audience, processing, cited answers, saving from the group |
| 3 | [Agents and operations](../chg-platform-agents-and-operations/change.md) | Grants, memory, skills, integrations, schedules, nodes, recovery |

CON-PRODUCT-CURRENT-SCOPE names areas that changes 2 and 3 define. The constraint itself says that it grants them no behaviour. Until change 2 is accepted, files sent to the group stay outside the product, as today.

Superseded definitions are marked `deprecated` rather than removed, so OpenSpec and architecture citations keep resolving while their documents are updated.

## Affected Product Areas

Product scope, Chats, Inbox, Lists, Agenda and Telegram. The [source map](source-map.md) records what happened to each of the 27 proposals. The [impact review](impact-review.md) explains every affected accepted artifact. The [#443 inventory](../../../../engineering/platform-443-baseline.md) supplies the evidence about current behaviour.

## Open Questions

No question blocks the review of this change. These details are still open:

- **Undo:** how long it stays available. Proposal: 10 minutes.
- **Private conversations:** how long they are kept, whether a member can delete one, and whether managers keep access to earlier conversations when a child becomes an adult member. The accepted text keeps them without a limit and says nothing about deletion.
- **An adult changed to the Child role:** the draft keeps private what they had kept private before.
- **Confirmation needed:** earlier drafts attribute two more decisions to the owner on 22 December 2026: recovery after outages of any length without verifying the group again, and no web setup before the first change in the group.

**Proposed thresholds.** These are candidates for the owner to accept, change or postpone until there is a measurement. None is agreed.

| Measure | Baseline | Proposal | Basis |
| --- | --- | --- | --- |
| Agenda or list answer in the group, 95th percentile | Not measured in the group. The Agenda API takes 108 ms | 5 seconds | Leaves room for Telegram; no model is involved |
| Request that needs interpretation, 95th percentile | Not measured. An agent run takes 4.4 s on average | 15 seconds | About three times the average run |
| Wrong immediate changes in 50 reviewed Spanish requests | Not measured | At most 1, and always undoable | They are applied without asking, so understanding matters more |
| Wrong changes after confirmation, same set | Not measured | 0 | The member sees them first |
| Requests understood or clarified correctly in the same set | Not measured | 45 of 50 | Judgement; adjust after the first run |
| Time to confirm an offer or undo a change | 10 minutes for offers in the code | 10 minutes | Current behaviour, never approved |

## Before Applying

- A manager has checked what Inbox and the earlier Chats threads contain. Very little was found, and this change deletes nothing. The records are hidden from every interface and agent. Deleting them needs a separate decision.
- Members can create a dated timeline note and a Plan reminder without Inbox. The API supports both, but no screen that creates them was found.

These are conditions for applying the change, so the accepted text stays in force until they are met.

Applying the definition does not deliver it. Today the group asks for confirmation before every shopping change, there is no Undo, it cannot remove a product, it refuses overlapping Plans, and Chats uses its own assistant with `@dm` and stages Inbox proposals.

## Product Acceptance

- Adding, removing or marking products from the group or Chats takes one message, changes the list once, and can be undone. Until Undo exists for a change, it is confirmed.
- A Plan is created only after one confirmation, shows any overlap first, and appears in the household and member Agenda and in the Day, Week and Month views.
- Nobody else can confirm or undo a member's request, and Undo never overwrites another person's change.
- Another member, including a manager, cannot read an adult's private conversation, and nothing from any private conversation appears in the group.
- Managers can read a child's Plans, private lists, external calendar entries and conversations. The child is told, a brother or sister cannot read them, and they never appear in the group.
- With agents and models stopped, the group still answers about today and about shared lists.
- After a six-hour outage with the same members, the group works without setup. With a changed audience it stays paused.
- Inbox accepts nothing on any interface.
- OpenSpec, architecture and design documents that cite changed artifacts are updated in the pull request that applies this change.

## Out of Scope

- Requests for tasks, routines, meals, assets, Plan updates or cancellations, reminders, people or settings, or Plans for others. Each needs its own refinement under [#440](https://github.com/juangcarmona/domusmind/issues/440). BR-FAMILY-ACTION-CONFIRMATION already says that they will need confirmation.
- Messages between people, personal notes, private Telegram chats, voice, other messaging channels and calendar write-back.
- Finance, property management and the 49 roadmap ideas in the superseded CHG-ROADMAP.
- Approving or applying this change, importing repositories, deploying, deleting data or changing providers.
