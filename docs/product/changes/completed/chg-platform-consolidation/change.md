---
id: CHG-PLATFORM-CONSOLIDATION
type: product-change
title: "One family platform, with everyday requests finished in the family group"
status: applied
base-revision: 120f779911d938e8dad292ef1e68b3168349ee78
operations:
  add:
    - BR-AGENT-INITIATIVE
    - BR-CALENDAR-WHO-PLANS-FOR-WHOM
    - BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
    - BR-DIRECT-READS-WITHOUT-AGENTS
    - BR-FAMILY-ACTION-CONFIRMATION
    - BR-HOUSEHOLD-CONTENT-PROCESSING
    - BR-INTERPRETATION-HAS-NO-AUTHORITY
    - BR-QUIET-HOURS
    - BR-RECENT-MESSAGES
    - BR-REMINDER-DELIVERY
    - BR-TELEGRAM-CONVERSATIONS
    - FR-QUIET-HOURS
    - FR-TELEGRAM-CONVERSATIONS
    - FR-TELEGRAM-HOUSEHOLD-ACTIONS
    - FR-TELEGRAM-NOTICES
    - FR-TELEGRAM-REMINDERS
    - FR-TELEGRAM-RESUME-AFTER-OUTAGE
    - JRN-ASK-THE-AGENTS-IN-PRIVATE
    - JRN-FAMILY-PLAN-FROM-THE-GROUP
    - JRN-FAMILY-SHOP-FROM-THE-GROUP
    - LC-FAMILY-ACTION-OFFER
    - QR-FAMILY-REQUEST-RELIABILITY
    - SB-AGENT-LOOKS-BACK
    - SB-CHAT-MANAGER-READS-CHILD
    - SB-CHAT-PRIVATE-STAYS-PRIVATE
    - SB-CHILD-CANNOT-CANCEL-PARENTS-PLAN
    - SB-CONVERSATION-STAYS-APART
    - SB-FAMILY-ACTION-EXPIRED
    - SB-FAMILY-ACTION-OTHER-MEMBER
    - SB-FAMILY-ACTION-OVERLAP
    - SB-FAMILY-ACTION-REPEATED
    - SB-FAMILY-SHOPPING-IMMEDIATE
    - SB-FAMILY-SHOPPING-UNDO
    - SB-FAMILY-SHOPPING-UNDO-CHANGED
    - SB-NOTICE-PROPOSES
    - SB-PLAN-FOR-SOMEONE-ELSE
    - SB-QUIET-HOURS-EXCEPTION
    - SB-REMINDER-PUBLISHED
    - SB-TELEGRAM-CHANGED-AUDIENCE-STAYS-PAUSED
    - SB-TELEGRAM-RESUMES-AFTER-OUTAGE
    - TERM-CURRENT-LIST
    - TERM-FAMILY-ACTION-OFFER
    - TERM-FAMILY-ACTION-POLICY
    - TERM-QUIET-HOURS
    - TERM-RECENT-MESSAGES
    - TERM-TELEGRAM-CONVERSATION
    - UC-TELEGRAM-GIVE-NOTICE
    - UC-TELEGRAM-REMIND
    - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    - UC-TELEGRAM-START-CONVERSATION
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
    - BR-TELEGRAM-DELIVERY
    - BR-TELEGRAM-JOB-POLICY
    - CON-PRODUCT-CURRENT-SCOPE
    - CON-PRODUCT-HOUSEHOLD-FIRST
    - CON-PRODUCT-NO-MAGIC-AUTOMATION
    - CON-PRODUCT-NON-GOALS
    - CON-PRODUCT-PHASED-ROADMAP
    - FR-CALENDAR-CANCEL-PLAN
    - FR-CALENDAR-EDIT-PLAN-DETAILS
    - FR-CALENDAR-MANAGE-PLAN-PARTICIPANTS
    - FR-CALENDAR-MANAGE-PLAN-REMINDERS
    - FR-CALENDAR-RESCHEDULE-PLAN
    - FR-CALENDAR-SCHEDULE-PLAN
    - FR-CHAT-ASK-ASSISTANT
    - FR-CHAT-MANAGE-THREADS
    - FR-FAMILY-HOUSEHOLD-SETTINGS
    - FR-INBOX-CAPTURE
    - FR-INBOX-INTERPRET
    - FR-INBOX-REVIEW
    - FR-LISTS-PRIVATE-LIST
    - FR-TELEGRAM-PUBLICATION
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
    - SB-TELEGRAM-GROUP-READ
    - SB-TELEGRAM-ORDINARY-MESSAGE
    - TERM-ASSISTANT-PROVIDER-TARGET
    - TERM-ASSISTANT-RESPONSE
    - TERM-CHAT-MESSAGE
    - TERM-CHAT-THREAD
    - TERM-HOUSEHOLD-SETTINGS
    - TERM-INBOX-ITEM
    - TERM-INBOX-PROPOSAL
    - TERM-REMINDER
    - TERM-TELEGRAM-ATTRIBUTION
    - TERM-TELEGRAM-EXPLICIT-MENTION
    - TERM-TELEGRAM-GROUP-ANSWER
    - UC-AGENDA-VIEW-MEMBER-AGENDA
    - UC-CALENDAR-CANCEL-PLAN
    - UC-CALENDAR-EDIT-PLAN-DETAILS
    - UC-CALENDAR-MANAGE-PLAN-PARTICIPANTS
    - UC-CALENDAR-MANAGE-PLAN-REMINDERS
    - UC-CALENDAR-RESCHEDULE-PLAN
    - UC-CALENDAR-SCHEDULE-PLAN
    - UC-CHAT-ASK-ASSISTANT
    - UC-CHAT-USE-CONVERSATIONS
    - UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS
    - UC-INBOX-CAPTURE-AND-REVIEW
    - UC-LISTS-MAKE-LIST-PRIVATE
    - UC-TELEGRAM-ASK
    - UC-TELEGRAM-CONFIGURE-JOB
  remove: []
unaffected:
  - scope: product
    cause: CON-PRODUCT-CURRENT-SCOPE
    relationship: applies-to
    cause-digest: sha256:ba305b5a01c70682b99bc20a2abbbf5d09d690412ba697cff33c7a17147e4f2f
    reason: "The constraint applies to the whole product. Every accepted artifact that mentions Inbox, Chats, Telegram, documents, the assistant or roadmap phases was read; impact-review.md lists the outcome."
  - scope: product
    cause: CON-PRODUCT-NON-GOALS
    relationship: applies-to
    cause-digest: sha256:3c520d0ae0bd4a17d31eb5a7d5816918fd986193cb9c30fd238043e17a30b969
    reason: "The constraint applies to the whole product. Only the description of the conversation channel changes; every listed non-goal remains."
  - scope: product
    cause: CON-PRODUCT-PHASED-ROADMAP
    relationship: applies-to
    cause-digest: sha256:631aef50a933db5b096f88609b6029da3e2ff1f32c606d96b7a31c0ce9f5039b
    reason: "No artifact depends on the phases. Remaining V1.1, V2 and V3 mentions in other artifacts are provenance notes and authorize nothing."
  - id: BC-CALENDAR
    cause: BR-CALENDAR-WHO-PLANS-FOR-WHOM
    relationship: applies-to
    digest: sha256:a365941e30ed9ca7e5a897db9bfbf057484fb0f87caa0c7a2dc4fdb1275c771f
    cause-digest: sha256:c753415f3267c9096703bf9adaeb63ea2d2850cb627bae757c56240fdab6a798
    reason: "Calendar still owns and validates Plans. The rule adds who may ask for each change."
  - id: BC-CALENDAR
    cause: BR-DIRECT-READS-WITHOUT-AGENTS
    relationship: applies-to
    digest: sha256:a365941e30ed9ca7e5a897db9bfbf057484fb0f87caa0c7a2dc4fdb1275c771f
    cause-digest: sha256:a124370a89f73ff092d68fceb5482c7b289b968b47470dbaf138b7062122e726
    reason: "Calendar already answers Agenda reads itself. The rule keeps that independence and changes no Calendar responsibility."
  - id: BC-CALENDAR
    cause: BR-REMINDER-DELIVERY
    relationship: applies-to
    digest: sha256:a365941e30ed9ca7e5a897db9bfbf057484fb0f87caa0c7a2dc4fdb1275c771f
    cause-digest: sha256:1f04b76fb843860ae0446e570e75dfc5466dcd0ba10375364df63d9047dd36f0
    reason: "Calendar still says when a reminder is due and does not deliver it. Chats now does."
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
    cause-digest: sha256:ae6f17510b023c14db4fdf042f1ada2d2e573ab398e85260e0b0d8f0f7728d5b
    reason: "A member may ask for a Plan for themselves in the group or in Chats and confirms it once. Calendar still validates and owns it, and imported entries never become Plans."
  - id: BC-FAMILY
    cause: BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
    relationship: applies-to
    digest: sha256:1b48c9a4b2eba0dfb34314f7afbe1b5801e4f8c41e0ab5a586a9e7da57f7ee4f
    cause-digest: sha256:9d7c2cbd5472004e0eccfec9211e244b4e26c904fe4435a4cd5c5c91c4011ef8
    reason: "The context already defines managers and the Child role. The new rule uses both and changes neither."
  - id: BC-FAMILY
    cause: BR-QUIET-HOURS
    relationship: applies-to
    digest: sha256:1b48c9a4b2eba0dfb34314f7afbe1b5801e4f8c41e0ab5a586a9e7da57f7ee4f
    cause-digest: sha256:d0aa17e3f518b521db1cbb6dd399f564b46c0aef59f6cebf9cccb9a083ca473a
    reason: "The context already owns the household settings. Quiet hours are one more of them."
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
    cause-digest: sha256:ae6f17510b023c14db4fdf042f1ada2d2e573ab398e85260e0b0d8f0f7728d5b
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
    cause-digest: sha256:ae6f17510b023c14db4fdf042f1ada2d2e573ab398e85260e0b0d8f0f7728d5b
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
    cause-digest: sha256:ae6f17510b023c14db4fdf042f1ada2d2e573ab398e85260e0b0d8f0f7728d5b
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
    cause-digest: sha256:ae6f17510b023c14db4fdf042f1ada2d2e573ab398e85260e0b0d8f0f7728d5b
    reason: "Records in this area still need a person to decide, and automatic creation from other areas stays excluded in the same words."
  - id: BR-AGENDA-WEEK-STARTS-ON-HOUSEHOLD-FIRST-DAY
    cause: TERM-HOUSEHOLD-SETTINGS
    relationship: uses-terms
    digest: sha256:07bbb5ad779c66a8f0349ef52a91c6631c76d0496a8e55ee752c72f68cbed000
    cause-digest: sha256:e22fd75ef0e1d38e001f3209fe562369c28051ead01fe211dcf862f870ba9231
    reason: "Quiet hours are added to the settings. This artifact uses the others, which do not change."
  - id: BR-ASSISTANT-PROVIDER-FALLBACK
    cause: TERM-ASSISTANT-PROVIDER-TARGET
    relationship: uses-terms
    digest: sha256:2c98370c1a0aaaff6a236833daf18682088f617825e15cc6f789cf8718597ba9
    cause-digest: sha256:e451a68c6cc7a820b44f778d51cae4247627c80ea31a0a3bc3e4b92af69829cd
    reason: "Only the purpose of a request was reworded. Selection, order, fallback and disclosure are unchanged."
  - id: BR-CALENDAR-REMINDER-BEFORE-START
    cause: TERM-REMINDER
    relationship: uses-terms
    digest: sha256:f2d7b2ea5566604e52fc9639e3d7a31efe73cfe682fd21926e8fe19c4e0eed4b
    cause-digest: sha256:b38b1c576bee0732b7aea54f6f1216c03fe33cc574b7b8919307fbd87b8972e1
    reason: "What a reminder is and how it is set do not change. Only its delivery is now defined."
  - id: BR-CALENDAR-REMINDER-OFFSET-UNIQUE
    cause: TERM-REMINDER
    relationship: uses-terms
    digest: sha256:c01cb2c91642c63975eb58fc956c40913bfad385ffea1c0b69b97f8ddd118a1e
    cause-digest: sha256:b38b1c576bee0732b7aea54f6f1216c03fe33cc574b7b8919307fbd87b8972e1
    reason: "What a reminder is and how it is set do not change. Only its delivery is now defined."
  - id: BR-FAMILY-MANAGERS-ADMINISTER
    cause: TERM-HOUSEHOLD-SETTINGS
    relationship: uses-terms
    digest: sha256:30c81e45dccad3cf83e793889e39e979c6e0d753ecf7fed1f41fd9c06f6cd0df
    cause-digest: sha256:e22fd75ef0e1d38e001f3209fe562369c28051ead01fe211dcf862f870ba9231
    reason: "Managers still change every setting. An exception for one occasion does not change the setting."
  - id: BR-LISTS-AGENDA-PROJECTION
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:043eef067ee7db97dd23b7dc3dc2e7c9b7c52b4c9f5aefc6e3d2066abd179350
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "List ownership, structure and projection do not depend on where the change was requested."
  - id: BR-LISTS-HOUSEHOLD-SCOPED
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:4b6ceded7b878e265d641f2ebf7a89d99c1d32e15cf0c25231c8591d1d76f199
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "List ownership, structure and projection do not depend on where the change was requested."
  - id: BR-LISTS-ITEM-IS-NOT-A-TASK
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:3d1bef6b9be254d8683460f8e32fdc7e3dfe406720927975e5ec5dbc646f1faa
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "List ownership, structure and projection do not depend on where the change was requested."
  - id: BR-MEALS-WEEK-DEFINITION
    cause: TERM-HOUSEHOLD-SETTINGS
    relationship: uses-terms
    digest: sha256:96e848fe098b66954584cfe940defa059796b6349c8f7ef84f13792838a783e2
    cause-digest: sha256:e22fd75ef0e1d38e001f3209fe562369c28051ead01fe211dcf862f870ba9231
    reason: "Quiet hours are added to the settings. This artifact uses the others, which do not change."
  - id: BR-PRODUCT-HOUSEHOLD-LANGUAGE
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:4cd49287d1f3497a9d6c1d3bbeed577f7bc501645133e490326fe48cacf6f7ef
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "List ownership, structure and projection do not depend on where the change was requested."
  - id: CON-LISTS-ITEM-CAPABILITY-BOUNDARY
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:f0b4e3bfe38b1249e7261996f8b21420e271b1c5ee0d349e7a42264f23bdfe9e
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "Requests from the group or Chats add a name and quantity only. No assignee or status is introduced."
  - id: CON-PRODUCT-HOUSEHOLD-ASSETS-BOUNDARIES
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:cdc3766e60717f042d2a1c5b99f93b4e62ec710bfaa9fa7c4b7fe798d661a659
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "List ownership, structure and projection do not depend on where the change was requested."
  - id: CON-PRODUCT-SEPARATE-AXES
    cause: BC-LISTS
    relationship: applies-to
    digest: sha256:f0adb53673dfbfd7051791182578f9ee2f44e0a37b7699c16258854579342a13
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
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
    cause-digest: sha256:1896e22e47e89942cdc5b473b01deb9bce3d631d95ce3aacf02b887dcaecec4a
    reason: "The requirement keeps its checks. Technical recovery may only confirm the same audience."
  - id: FR-WEB-SETTINGS-SURFACE
    cause: TERM-HOUSEHOLD-SETTINGS
    relationship: uses-terms
    digest: sha256:ded16890d8ee378ace6a8f2e67f815920b569ec20eef0904e177614a0eecb44d
    cause-digest: sha256:e22fd75ef0e1d38e001f3209fe562369c28051ead01fe211dcf862f870ba9231
    reason: "Quiet hours fit in the existing Household section."
  - id: FR-WEB-SETTINGS-SURFACE
    cause: UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS
    relationship: derived-from
    digest: sha256:ded16890d8ee378ace6a8f2e67f815920b569ec20eef0904e177614a0eecb44d
    cause-digest: sha256:8af9ac975b5c476fbccc4b91d87f5f5631749f6f10d237031c23b61c6bd23266
    reason: "Quiet hours fit in the existing Household section."
  - id: JRN-CALENDAR-BRING-OUTLOOK-INTO-AGENDA
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: steps[].use-case
    digest: sha256:525b0a9415a662490181aa092811e0cad1f0c48fffd408f3d2505c8e70a4dc05
    cause-digest: sha256:f78dde4ce1b2758c6d786113e7b59d2df971ad8fbf2d36afa7d57009987b2a9b
    reason: "The journey is the same for the person whose calendar it is."
  - id: JRN-PRODUCT-ONBOARD-HOUSEHOLD
    cause: UC-CALENDAR-SCHEDULE-PLAN
    relationship: steps[].use-case
    digest: sha256:f21d920d853e8f4ef84be73c179bc7bb861424fc0df11e49181e4c70461a1da0
    cause-digest: sha256:49424b92fd90f39819f0a4cb4637214cb34741972c3990484a2ee8bede16ba17
    reason: "The person who sets up the household is an adult, so nothing changes in the journey."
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
  - id: LC-PLAN
    cause: UC-CALENDAR-CANCEL-PLAN
    relationship: transitions[].realized-by
    digest: sha256:72e5a3e4ad583d8faad55297332c8fc0fcfe7a9b5455d92d183573340ae8f586
    cause-digest: sha256:8a289622c9baf49e172796a21809e638e83d1772fb8bdd0090d2005dc33aca4c
    reason: "States and transitions do not change. Only who may cancel is narrower."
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
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "A change made from the group or Chats must reach open lists like any other. The requirement and its existing gap are unchanged."
  - id: QR-PRODUCT-CAPTURE-EASIER-THAN-REMEMBERING
    cause: UC-CALENDAR-SCHEDULE-PLAN
    relationship: applies-to
    digest: sha256:8481194f2c3fb06e4c6d24ab85b116e0f6f08200e1ece492593e2eb554a4e8ac
    cause-digest: sha256:49424b92fd90f39819f0a4cb4637214cb34741972c3990484a2ee8bede16ba17
    reason: "No field or step is added to capture."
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
  - id: SB-CALENDAR-ADD-DUPLICATE-PARTICIPANT
    cause: UC-CALENDAR-MANAGE-PLAN-PARTICIPANTS
    relationship: illustrates
    digest: sha256:8ad0a40cc4e8ad521329be5954b5696702164334e147e779cd5752fd763853b8
    cause-digest: sha256:c43784ff07de595c417768030d8d857dbaff95ca32aa2125626048e27d082e22
    reason: "The example holds for an adult."
  - id: SB-CALENDAR-ADD-DUPLICATE-REMINDER
    cause: TERM-REMINDER
    relationship: uses-terms
    digest: sha256:1e83384c59bdbda6e89b7fb867f28adddd29c565ccb56a86c5a19cac60dca966
    cause-digest: sha256:b38b1c576bee0732b7aea54f6f1216c03fe33cc574b7b8919307fbd87b8972e1
    reason: "What a reminder is and how it is set do not change. Only its delivery is now defined."
  - id: SB-CALENDAR-ADD-DUPLICATE-REMINDER
    cause: UC-CALENDAR-MANAGE-PLAN-REMINDERS
    relationship: illustrates
    digest: sha256:1e83384c59bdbda6e89b7fb867f28adddd29c565ccb56a86c5a19cac60dca966
    cause-digest: sha256:a18c706609245afb9e80b31a9d7a4784cab0a0490daa724bdd4c9185328335b9
    reason: "The example is about adding or removing a reminder, which does not change."
  - id: SB-CALENDAR-ADD-PARTICIPANT
    cause: UC-CALENDAR-MANAGE-PLAN-PARTICIPANTS
    relationship: illustrates
    digest: sha256:a668d057a0cb15861bdc29a2db948b80df094f9f7bbc8010400f3915b0c345c8
    cause-digest: sha256:c43784ff07de595c417768030d8d857dbaff95ca32aa2125626048e27d082e22
    reason: "The example holds for an adult."
  - id: SB-CALENDAR-ADD-PARTICIPANT-CANCELLED-PLAN
    cause: UC-CALENDAR-MANAGE-PLAN-PARTICIPANTS
    relationship: illustrates
    digest: sha256:4e66bc1d19ad6bac18675f3040358a5ec3f40f98b2ea8e6722c8d577246fd668
    cause-digest: sha256:c43784ff07de595c417768030d8d857dbaff95ca32aa2125626048e27d082e22
    reason: "The example holds for an adult."
  - id: SB-CALENDAR-ADD-REMINDER
    cause: TERM-REMINDER
    relationship: uses-terms
    digest: sha256:7187bfa5569469aa3d110d79fe757c79208bf6e767fd32ebf87f451e0049acec
    cause-digest: sha256:b38b1c576bee0732b7aea54f6f1216c03fe33cc574b7b8919307fbd87b8972e1
    reason: "What a reminder is and how it is set do not change. Only its delivery is now defined."
  - id: SB-CALENDAR-ADD-REMINDER
    cause: UC-CALENDAR-MANAGE-PLAN-REMINDERS
    relationship: illustrates
    digest: sha256:7187bfa5569469aa3d110d79fe757c79208bf6e767fd32ebf87f451e0049acec
    cause-digest: sha256:a18c706609245afb9e80b31a9d7a4784cab0a0490daa724bdd4c9185328335b9
    reason: "The example is about adding or removing a reminder, which does not change."
  - id: SB-CALENDAR-CANCEL-CANCELLED-PLAN
    cause: UC-CALENDAR-CANCEL-PLAN
    relationship: illustrates
    digest: sha256:cfff3ff5d8a8c573a7aac5c289fb4862225f35f4c6fafa2c848502b3102d843d
    cause-digest: sha256:8a289622c9baf49e172796a21809e638e83d1772fb8bdd0090d2005dc33aca4c
    reason: "The example holds for an adult, and for a child who created the plan for themselves."
  - id: SB-CALENDAR-CANCEL-PLAN
    cause: UC-CALENDAR-CANCEL-PLAN
    relationship: illustrates
    digest: sha256:0f3fcb8c9fb6afd6778ae7e62177eb35fe720a75e558228cfc880f6fd76a2bf3
    cause-digest: sha256:8a289622c9baf49e172796a21809e638e83d1772fb8bdd0090d2005dc33aca4c
    reason: "The example holds for an adult, and for a child who created the plan for themselves."
  - id: SB-CALENDAR-CATCH-UP-ON-AGENDA-OPEN
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: illustrates
    digest: sha256:ac3ec6421a6dcf9c4c0f0a07350c93e5be1f7dc0faa0400a1b3b33d9d9e48404
    cause-digest: sha256:f78dde4ce1b2758c6d786113e7b59d2df971ad8fbf2d36afa7d57009987b2a9b
    reason: "The example is about a person opening their own Agenda, which still triggers the catch-up. A manager opening the Agenda of a child does not."
  - id: SB-CALENDAR-CHANGE-REMINDER-CANCELLED-PLAN
    cause: TERM-REMINDER
    relationship: uses-terms
    digest: sha256:3b9d7c2f3a373f14dd6da506e39a66eaec8d42465de25c38d8cfd13b0c7ea15d
    cause-digest: sha256:b38b1c576bee0732b7aea54f6f1216c03fe33cc574b7b8919307fbd87b8972e1
    reason: "What a reminder is and how it is set do not change. Only its delivery is now defined."
  - id: SB-CALENDAR-CHANGE-REMINDER-CANCELLED-PLAN
    cause: UC-CALENDAR-MANAGE-PLAN-REMINDERS
    relationship: illustrates
    digest: sha256:3b9d7c2f3a373f14dd6da506e39a66eaec8d42465de25c38d8cfd13b0c7ea15d
    cause-digest: sha256:a18c706609245afb9e80b31a9d7a4784cab0a0490daa724bdd4c9185328335b9
    reason: "The example is about adding or removing a reminder, which does not change."
  - id: SB-CALENDAR-REMOVE-MISSING-REMINDER
    cause: TERM-REMINDER
    relationship: uses-terms
    digest: sha256:a4861167aedb5073221e926ebf2b5460b002219d1f7cec4e44192724e3e5a056
    cause-digest: sha256:b38b1c576bee0732b7aea54f6f1216c03fe33cc574b7b8919307fbd87b8972e1
    reason: "What a reminder is and how it is set do not change. Only its delivery is now defined."
  - id: SB-CALENDAR-REMOVE-MISSING-REMINDER
    cause: UC-CALENDAR-MANAGE-PLAN-REMINDERS
    relationship: illustrates
    digest: sha256:a4861167aedb5073221e926ebf2b5460b002219d1f7cec4e44192724e3e5a056
    cause-digest: sha256:a18c706609245afb9e80b31a9d7a4784cab0a0490daa724bdd4c9185328335b9
    reason: "The example is about adding or removing a reminder, which does not change."
  - id: SB-CALENDAR-REMOVE-NON-PARTICIPANT
    cause: UC-CALENDAR-MANAGE-PLAN-PARTICIPANTS
    relationship: illustrates
    digest: sha256:da3e7d4e873e5e51abbdbfc4453a8a702c33826b63c3ed4502644796d5c9de55
    cause-digest: sha256:c43784ff07de595c417768030d8d857dbaff95ca32aa2125626048e27d082e22
    reason: "The example holds for an adult."
  - id: SB-CALENDAR-REMOVE-PARTICIPANT
    cause: UC-CALENDAR-MANAGE-PLAN-PARTICIPANTS
    relationship: illustrates
    digest: sha256:7a3168aefbee3875be165bdbb01625cc71bd2fd55366fe0053186eb9b50ebdfd
    cause-digest: sha256:c43784ff07de595c417768030d8d857dbaff95ca32aa2125626048e27d082e22
    reason: "The example holds for an adult."
  - id: SB-CALENDAR-REMOVE-REMINDER
    cause: TERM-REMINDER
    relationship: uses-terms
    digest: sha256:b0d2e277e6afe0aba8d16fe3fa1a3f1fd663735984ba36053d2c0e7f122d0bf1
    cause-digest: sha256:b38b1c576bee0732b7aea54f6f1216c03fe33cc574b7b8919307fbd87b8972e1
    reason: "What a reminder is and how it is set do not change. Only its delivery is now defined."
  - id: SB-CALENDAR-REMOVE-REMINDER
    cause: UC-CALENDAR-MANAGE-PLAN-REMINDERS
    relationship: illustrates
    digest: sha256:b0d2e277e6afe0aba8d16fe3fa1a3f1fd663735984ba36053d2c0e7f122d0bf1
    cause-digest: sha256:a18c706609245afb9e80b31a9d7a4784cab0a0490daa724bdd4c9185328335b9
    reason: "The example is about adding or removing a reminder, which does not change."
  - id: SB-CALENDAR-RESCHEDULE-CANCELLED-PLAN
    cause: UC-CALENDAR-RESCHEDULE-PLAN
    relationship: illustrates
    digest: sha256:c4da368bf019f8373db923f9f98330546b5dc28614732e33172f4b06113e7b77
    cause-digest: sha256:777bf61d1c1cbaddb516b1ecd3d74db18e6f6b028017803cc4c25753624b1918
    reason: "The example holds for an adult, and for a child who created the plan for themselves."
  - id: SB-CALENDAR-RESCHEDULE-INVALID-TIMES
    cause: UC-CALENDAR-RESCHEDULE-PLAN
    relationship: illustrates
    digest: sha256:ae47b032ef0620b656f3e32d49454eddc80e607650c017c97aee51fe1e5106c9
    cause-digest: sha256:777bf61d1c1cbaddb516b1ecd3d74db18e6f6b028017803cc4c25753624b1918
    reason: "The example holds for an adult, and for a child who created the plan for themselves."
  - id: SB-CALENDAR-RESCHEDULE-PLAN
    cause: UC-CALENDAR-RESCHEDULE-PLAN
    relationship: illustrates
    digest: sha256:dcf03361cf3257f87fe790a12a4fe120da8dcf9f1a0f4e3ae9db2f9ad124cedf
    cause-digest: sha256:777bf61d1c1cbaddb516b1ecd3d74db18e6f6b028017803cc4c25753624b1918
    reason: "The example holds for an adult, and for a child who created the plan for themselves."
  - id: SB-CALENDAR-SCHEDULE-ALL-DAY-PLAN
    cause: UC-CALENDAR-SCHEDULE-PLAN
    relationship: illustrates
    digest: sha256:1cee6b7ebccd3f4ed7cc6470f0b8a33913bb19d62f0d0e2db427be66331d46b2
    cause-digest: sha256:49424b92fd90f39819f0a4cb4637214cb34741972c3990484a2ee8bede16ba17
    reason: "The example holds for an adult, and for a child when the plan is only theirs."
  - id: SB-CALENDAR-SCHEDULE-PLAN-END-BEFORE-START
    cause: UC-CALENDAR-SCHEDULE-PLAN
    relationship: illustrates
    digest: sha256:aa28c4c106a13ac18df98b31ffbad0634055660ff1d8a7820b22db1a2fef8b20
    cause-digest: sha256:49424b92fd90f39819f0a4cb4637214cb34741972c3990484a2ee8bede16ba17
    reason: "The example holds for an adult, and for a child when the plan is only theirs."
  - id: SB-CALENDAR-SCHEDULE-PLAN-MINIMUM
    cause: UC-CALENDAR-SCHEDULE-PLAN
    relationship: illustrates
    digest: sha256:6eca8e70d013bcaacfa9b6c4c7193fb1ce6c9edc78655c0fe5a856f7306c0a45
    cause-digest: sha256:49424b92fd90f39819f0a4cb4637214cb34741972c3990484a2ee8bede16ba17
    reason: "The example holds for an adult, and for a child when the plan is only theirs."
  - id: SB-CALENDAR-SCHEDULE-PLAN-UNKNOWN-PARTICIPANT
    cause: UC-CALENDAR-SCHEDULE-PLAN
    relationship: illustrates
    digest: sha256:d0285426afc652cf64e1784ea223f40cf3a2e9144e4e0c1b05bbfba892d8fe0f
    cause-digest: sha256:49424b92fd90f39819f0a4cb4637214cb34741972c3990484a2ee8bede16ba17
    reason: "The example holds for an adult, and for a child when the plan is only theirs."
  - id: SB-TELEGRAM-DAILY-AGENDA
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: illustrates
    digest: sha256:f985f8adff463c6801b5881dfc527552f58ee4bbd300d0ee74762576608ff96c
    cause-digest: sha256:e93ca4a2fdc45adbbad57771c377e908c340bf39d13437b645f0d13c31f8a4be
    reason: "The example stays true with the default quiet hours, now a household setting."
  - id: SB-TELEGRAM-OUTSIDER-PAUSE
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: illustrates
    digest: sha256:eec2c3d5f5eb9f2d1ff06e37075d24128733fd55a73a7abbf21c0b01e53eaf17
    cause-digest: sha256:1896e22e47e89942cdc5b473b01deb9bce3d631d95ce3aacf02b887dcaecec4a
    reason: "The example still holds: a verified audience receives the answer and an outsider pauses it."
  - id: SB-TELEGRAM-UNCERTAIN-DELIVERY
    cause: BR-TELEGRAM-DELIVERY
    relationship: illustrates
    digest: sha256:84c3ca12b313cfc67e23dd63e33d522081ed978912eddd554545bfa2fd8fb183
    cause-digest: sha256:cb8badd2dc86a2bd46c3ae3b7a51bf861f7cac7264fce8824f9edf5fa1934c9d
    reason: "An uncertain result is still never sent again."
  - id: TERM-ARCHIVED-LIST
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:3283e585a3a3a503e6af9b70f17f75c99dcc79f5e3a0b7ad58cbaa29bf5ed860
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-CHECKED-ITEM
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:92b2028e2e875bd9b994751aa25de16c9928b4204734ca2cfe7a77e1ff1bd94b
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-ITEM-IMPORTANCE
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:e3bbf50c0811e62b653decd8f04508de22754a2f836fd939ffa7cd4fe1ac0de7
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-ITEM-REPEAT-RULE
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:c17e5b8a9590f4c589c30a6ced4799cd5dc4c15de14f93839ab3529e13e952b4
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-ITEM-TEMPORAL-FIELDS
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:15498c7a4246e94ae298569f73d3f6cfa6efdbc366631baae6fe03a5fc8b8578
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-LIST
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:3972250cf543d9e8e6ea53b2472fb03ba2328475f47ab3202b4e867781b0fd48
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-LIST-ITEM
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:c6112cdc3c6f6573d978a595cec94145f47269189357e3e50257d39667ca56ee
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-LIST-KIND
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:2f2700e38b8910125fd9b57d88c64cc3dac9bc863978f52bd2924010052b483e
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-PLAN
    cause: TERM-REMINDER
    relationship: uses-terms
    digest: sha256:a1ff0f3de21aac20325b367ed1898b3eb3688f97d6c3e0b60b798c724025b07b
    cause-digest: sha256:b38b1c576bee0732b7aea54f6f1216c03fe33cc574b7b8919307fbd87b8972e1
    reason: "What a reminder is and how it is set do not change. Only its delivery is now defined."
  - id: TERM-PROJECTED-LIST-ITEM
    cause: BC-LISTS
    relationship: defined-in
    digest: sha256:1d7dee71c8e9ef330968975a9a7b48e15b547f1b823286d462ab6b5ed059078f
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The term keeps its meaning whichever surface requested the change."
  - id: TERM-TELEGRAM-AUTOMATED-PUBLICATION
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:0b80907e3a229f1e38c1d87c59fc2ddb5be44922fe9ac7cce2c5189959e9dfdb
    cause-digest: sha256:ced7850c9ed41092e605a7efdd01e1bcc7b099f499abc19aac48ba4e8833926b
    reason: "The definition is unchanged and still belongs to the family conversation."
  - id: TERM-TELEGRAM-AUTOMATED-PUBLICATION
    cause: TERM-TELEGRAM-ATTRIBUTION
    relationship: uses-terms
    digest: sha256:0b80907e3a229f1e38c1d87c59fc2ddb5be44922fe9ac7cce2c5189959e9dfdb
    cause-digest: sha256:68311e562d5ea751724bc467917837778d94cee298372a2320c9d635b742e21a
    reason: "Publications and delivery keep their attribution. Naming the agent in answers adds to it."
  - id: TERM-TELEGRAM-BOT-IDENTITY
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:04ec63cba2ff4a52b9856c217609d7196ef1a99758a64fc62bcd1ec466e7124f
    cause-digest: sha256:ced7850c9ed41092e605a7efdd01e1bcc7b099f499abc19aac48ba4e8833926b
    reason: "The definition is unchanged and still belongs to the family conversation."
  - id: TERM-TELEGRAM-DELIVERY-OUTCOME
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:57a7ebd83f1d9fdea0c545d6a65413e4b22f5f312163c4570329a55ac0f2267a
    cause-digest: sha256:ced7850c9ed41092e605a7efdd01e1bcc7b099f499abc19aac48ba4e8833926b
    reason: "The definition is unchanged and still belongs to the family conversation."
  - id: TERM-TELEGRAM-FAMILY-GROUP
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:ef2d427deb7beebc69409a292cb9ae9181cf49ba4a4ad3668d45cdd460ba2c94
    cause-digest: sha256:ced7850c9ed41092e605a7efdd01e1bcc7b099f499abc19aac48ba4e8833926b
    reason: "The definition is unchanged and still belongs to the family conversation."
  - id: TERM-TELEGRAM-JOB-AUTHORIZATION
    cause: BC-CHATS
    relationship: defined-in
    digest: sha256:9925794b1be6696a5f5ac1cd2fe8c54182f1c4da36b0c5202bfa7e4b57d92611
    cause-digest: sha256:ced7850c9ed41092e605a7efdd01e1bcc7b099f499abc19aac48ba4e8833926b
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
    cause-digest: sha256:ced7850c9ed41092e605a7efdd01e1bcc7b099f499abc19aac48ba4e8833926b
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
  - id: UC-AUTHORIZE-SHEPHERD-CHILD-AGENDA
    cause: TERM-HOUSEHOLD-SETTINGS
    relationship: uses-terms
    digest: sha256:b3328f3db7fb4fb1393ac2ba5cb61e72635775a6755c2f7bcbea5bcc970b2e1f
    cause-digest: sha256:e22fd75ef0e1d38e001f3209fe562369c28051ead01fe211dcf862f870ba9231
    reason: "Quiet hours are added to the settings. This artifact uses the others, which do not change."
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
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The web flow is unchanged. A member may also add products from the group or Chats, and Lists validates them in the same way."
  - id: UC-LISTS-ARCHIVE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:1b1904e7a6583bce2e708950e1b87060cdf5c7ac0ae7432036226211825a0cde
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The web flow is unchanged, and neither the family group nor Chats can do this."
  - id: UC-LISTS-BROWSE-LISTS
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:3edc8eb98802d84347ef8ae624a29dc866c5dcf0939db22a0067288b42f87f7b
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The web flow is unchanged. Reading shared lists in the group already follows FR-TELEGRAM-REPLY."
  - id: UC-LISTS-CLEAR-ITEM-SCHEDULE
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:05f0d58c57bd00c204408ac467a377cf46cb4cd0c45a8ac8c55b715000691046
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The web flow is unchanged, and neither the family group nor Chats can do this."
  - id: UC-LISTS-CREATE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:82df9acf755674420aae2f412b71663853188987c855c12931e78c38a4db8f4d
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The web flow is unchanged. A member may also create a named shared list from the group or Chats, and Lists validates it in the same way."
  - id: UC-LISTS-DELETE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:0c3a0dbbd19ff377fb4f71886f1ed876905cbf334a4906f34585c66da568ead0
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The web flow is unchanged, and neither the family group nor Chats can do this."
  - id: UC-LISTS-OPEN-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:8e1a65110f288baa5f7fb827197590037cb9e7255c9cb1d61ac0c85d656cfa10
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The web flow is unchanged. The group and Chats link to it after a change."
  - id: UC-LISTS-REMOVE-ITEM
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:2a51e7adc13cc1faedcd697f14bad87a91fbc9b9ec7eaf3056c0b7d3769c8a33
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The web flow is unchanged. A member may also remove products from the group or Chats, and Lists validates it in the same way."
  - id: UC-LISTS-REORDER-ITEMS
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:c2f711de4be452a677c289178af777c6ef0ad86bcf2470b02f6302c3beede29b
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The web flow is unchanged, and neither the family group nor Chats can do this."
  - id: UC-LISTS-RESTORE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:8d6749745dfdea956d173ff87481388095f41038b3308451ff609703da340667
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The web flow is unchanged, and neither the family group nor Chats can do this."
  - id: UC-LISTS-SCHEDULE-ITEM
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:675600256096facb5293fcbf96e179ba667cd76c400e91d3d7ddf8f1ac5dcff7
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The web flow is unchanged, and neither the family group nor Chats can do this."
  - id: UC-LISTS-SEE-ITEMS-IN-AGENDA
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:19f437a80c20b0934963cfd836845c4f7d45d3caa9e31b73984860dfd63cc900
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "Agenda answers in the group follow the same projection of shared items. Items are still edited only in Lists."
  - id: UC-LISTS-SET-ITEM-IMPORTANCE
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:e9ee3917dd20c6c3b2489bb69338cd8b42597b8011f48d62341f7cd4afd1c8e7
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The web flow is unchanged, and neither the family group nor Chats can do this."
  - id: UC-LISTS-TOGGLE-ITEM
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:591b03f8b2639723dea6a3788c966a07d62a753f8b135195463a686386cb656b
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The web toggle is unchanged. FR-TELEGRAM-HOUSEHOLD-ACTIONS defines the different behaviour in the group and Chats, where marking a product bought never switches it back."
  - id: UC-LISTS-UPDATE-ITEM
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:da03e156bcb1280aeb5b60d118c85ad437d579fb7b4e5d14331e229d7b51cdc9
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The web flow is unchanged, and neither the family group nor Chats can do this."
  - id: UC-LISTS-UPDATE-LIST
    cause: BC-LISTS
    relationship: bounded-context
    digest: sha256:beeba258dbe3f6ba50f32647f6b064962b1f00a98e110f816e1f4f75f702b52a
    cause-digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    reason: "The web flow is unchanged, and neither the family group nor Chats can do this."
  - id: UC-TELEGRAM-PAIR-GROUP
    cause: ACT-TELEGRAM-BOT
    relationship: supporting-actors
    digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
    cause-digest: sha256:149f05b2d8048c405c095e583c15a877a4cafe33f6908f9d1fcaa4d20c2244e3
    reason: "The bot still only carries messages here. Pairing stays a manager decision and publications still change nothing."
  - id: UC-TELEGRAM-PAIR-GROUP
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
    cause-digest: sha256:ced7850c9ed41092e605a7efdd01e1bcc7b099f499abc19aac48ba4e8833926b
    reason: "The use case stays in the family conversation context and its flow is unchanged."
  - id: UC-TELEGRAM-PAIR-GROUP
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
    cause-digest: sha256:1896e22e47e89942cdc5b473b01deb9bce3d631d95ce3aacf02b887dcaecec4a
    reason: "First pairing, a changed roster and a changed destination still need the manager. Handled publications are not replayed after recovery."
  - id: UC-TELEGRAM-PAIR-GROUP
    cause: QR-TELEGRAM-PRIVACY
    relationship: applies-to
    digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
    cause-digest: sha256:d7255dbf9bc7be54e4a30cebb935eb7c0b8176afefb905d00d9dc55c7e20e944
    reason: "The use case keeps its steps. What DomusMind keeps is wider now, and storing starts only after the bot has told the group."
  - id: UC-TELEGRAM-PUBLISH
    cause: ACT-TELEGRAM-BOT
    relationship: supporting-actors
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:149f05b2d8048c405c095e583c15a877a4cafe33f6908f9d1fcaa4d20c2244e3
    reason: "The bot still only carries messages here. Pairing stays a manager decision and publications still change nothing."
  - id: UC-TELEGRAM-PUBLISH
    cause: BC-CHATS
    relationship: bounded-context
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:ced7850c9ed41092e605a7efdd01e1bcc7b099f499abc19aac48ba4e8833926b
    reason: "The use case stays in the family conversation context and its flow is unchanged."
  - id: UC-TELEGRAM-PUBLISH
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:1896e22e47e89942cdc5b473b01deb9bce3d631d95ce3aacf02b887dcaecec4a
    reason: "First pairing, a changed roster and a changed destination still need the manager. Handled publications are not replayed after recovery."
  - id: UC-TELEGRAM-PUBLISH
    cause: BR-TELEGRAM-DELIVERY
    relationship: governed-by
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:cb8badd2dc86a2bd46c3ae3b7a51bf861f7cac7264fce8824f9edf5fa1934c9d
    reason: "The exceptions do not apply to this use case."
  - id: UC-TELEGRAM-PUBLISH
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: governed-by
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:e93ca4a2fdc45adbbad57771c377e908c340bf39d13437b645f0d13c31f8a4be
    reason: "The publication still checks quiet hours. They now come from the household setting."
  - id: UC-TELEGRAM-PUBLISH
    cause: QR-TELEGRAM-PRIVACY
    relationship: applies-to
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:d7255dbf9bc7be54e4a30cebb935eb7c0b8176afefb905d00d9dc55c7e20e944
    reason: "The use case keeps its steps. What DomusMind keeps is wider now, and storing starts only after the bot has told the group."
  - id: UC-TELEGRAM-PUBLISH
    cause: TERM-TELEGRAM-ATTRIBUTION
    relationship: uses-terms
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:68311e562d5ea751724bc467917837778d94cee298372a2320c9d635b742e21a
    reason: "Publications and delivery keep their attribution. Naming the agent in answers adds to it."
  - id: UC-WEB-MANAGE-SETTINGS
    cause: BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS
    relationship: governed-by
    digest: sha256:7e168c902564d7bc6f54495ca764cc3cb6e7976fb327cba962a3176fad2ce07a
    cause-digest: sha256:85dca005c7927cd1a1eda499866fd2b50a414c5012e12f336c79aaddbc228cd5
    reason: "Each person still manages only their own connections. Reading the entries of a child happens in the Agenda."
  - id: UC-WEB-MANAGE-SETTINGS
    cause: TERM-HOUSEHOLD-SETTINGS
    relationship: uses-terms
    digest: sha256:7e168c902564d7bc6f54495ca764cc3cb6e7976fb327cba962a3176fad2ce07a
    cause-digest: sha256:e22fd75ef0e1d38e001f3209fe562369c28051ead01fe211dcf862f870ba9231
    reason: "Quiet hours fit in the existing Household section."
---

## Problem

The owner chose one DomusMind platform in [#442](https://github.com/juangcarmona/domusmind/issues/442) and wants everyday requests finished where they are asked. The accepted definition says the opposite: about 20 artifacts require Inbox or describe it as the way to act. The owner does not see what Inbox is for, and nobody uses the web app for daily work yet.

The code on `main` has already moved. It accepts confirmed shopping changes and Plans from the family group. That is evidence of behaviour, not approval.

## Intended Product Outcome

A member writes in the family group, in another Telegram conversation or in Chats, and the thing is done. Adults plan for each other and for the children. Reminders reach the family, and agents speak up when something matters. Small shopping changes happen at once and can be undone. Changes with consequences are confirmed once. Agenda keeps its household and member scopes and its Day, Week and Month views. The group works again by itself after a power cut. Inbox disappears.

## Rationale

### Owner decisions, 23 December 2026

The owner answered these questions one at a time. Quoted answers are verbatim; dictation errors are kept, and "head" is Herd. Where the owner picked an offered option, the option is given.

| ID | Question | Answer | What it changed |
| --- | --- | --- | --- |
| D1 | When does a requested change need confirmation? | "Un híbrido entre A y B, quiza dependa de la tarea pedida, habría que ver si es trivial (añadir o quitar leche dfe una lsita de la compra es trivial, crear un usuario o cancelar un evento programado no es trivial... ES MUY EVIDENTE QUE NO TODO ES AU¨TOMATICO Y QUE NO TODO REQUIERE DOBLE CONFIRMACIÓN (y más si hay acciones que se piueden deshacer fáiclmente)". Then, for the cases in between: creating a list is immediate, and creating a Plan is confirmed | BR-FAMILY-ACTION-CONFIRMATION, three shopping examples |
| D2 | What remains of Inbox and Chats? | "A ver, ahora mismo nadie está usando la página web ni esta aplicación. No creo que haya nada ni en inbox ni en chats. Nunca he entendido para qué sirve inbox. (…) igual los chats son conversaciones con heads y con los agentes directamente (…) Igual lo que podemos traer es head aquí dentro de los chats. (…) Igual podríamos tener también conversaciones entre familias o notas para uno mismo. (…) Pero para eso ya existe WhatsApp." Then confirmed: Inbox disappears; Chats becomes private conversations with the agents under the same rules as Telegram, without messages between people or personal notes | Inbox deprecated; BC-CHATS and its artifacts rewritten |
| D3 | What if a new Plan overlaps a commitment? | Show it, and the member decides | SB-FAMILY-ACTION-OVERLAP |
| D4 | Where does someone ask something in private? | First answered by D2: in Chats. Replaced by D18 | UC-CHAT-ASK-ASSISTANT |
| D5 | May household content go to a hosted model? | Yes, to a provider that a manager chose and members can see, except documents | BR-HOUSEHOLD-CONTENT-PROCESSING |
| D6 | Keep the phased roadmap? | Retire it | CON-PRODUCT-PHASED-ROADMAP deprecated |
| D7 | May a child with a linked account request changes? | Yes, the same ones they can make in the web app | UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION, FR-TELEGRAM-HOUSEHOLD-ACTIONS |
| D17 | Who can read a child's private conversations with the agents? | Household managers, and the child knows from the start | BR-CHAT-MEMBER-ACCESS, SB-CHAT-MANAGER-READS-CHILD |
| D15 | Can a child keep anything from the parents? | "Los menores están supeditados a los padres. Esto es de familia. Ninguno de mis hijos me va a ocultar nada, ni con quién tiene planes, ni lo que piensa hacer. (…) Tampoco sus conversaciones." Then confirmed: Plans, private lists, external calendar, documents and conversations, and the child knows | BR-CHILD-INFORMATION-OPEN-TO-MANAGERS; the rules on private lists and external calendars gain that exception |

A second round covered what no document had asked:

| ID | Question | Answer | What it changed |
| --- | --- | --- | --- |
| D18 | Can there be other conversations with the bot? | "Yo puedo decidir crear una conversación, ¿vale? En Telegram, meter dentro de esa conversación a uno o a varios de mis bots y trabajar con ellas. Esto debería persistirse y debería tener un flujo igual que el del grupo familiar (…) pero solo para esa conversación. Y en una conversación podríamos tener solo los padres o dos hermanos." This replaces D4 and the clarification to D9 | BR-TELEGRAM-CONVERSATIONS, FR-TELEGRAM-CONVERSATIONS |
| D19 | What does DomusMind read of what is not addressed to it? | "solo lo dirigido al bot, pero que podría estar interesante que el bot pudiera coger y recuperar los mensajes (…) para ganar contexto." Then: "Yo mantendría los últimos 100 mensajes, sin límite de tiempo. Y eso sería lo máximo que un agente podría ver." | BR-RECENT-MESSAGES, QR-TELEGRAM-PRIVACY |
| D20 | One bot or one for each agent? | One bot, which says which agent answered | TERM-TELEGRAM-ATTRIBUTION, FR-TELEGRAM-REPLY |
| D21 | Can someone plan for others, and change or cancel from the chat? | "quiero poder crear planes para otros, si no, no tiene sentido." Changing or cancelling "Requiere confirmación, sí, pero es un botón." Then: adults for anyone, children only for themselves | BR-CALENDAR-WHO-PLANS-FOR-WHOM, FR-TELEGRAM-HOUSEHOLD-ACTIONS |
| D22 | May agents speak first? | "Sí, claro. Claro, deberían." Then: they notify and propose, and a person decides | BR-AGENT-INITIATIVE, FR-TELEGRAM-NOTICES |
| D23 | How do reminders reach the family? | The bot publishes them, for now always in the family group. Quiet hours, 22:00 to 08:00 by default, become a setting that an agent can change or make an exception to when asked | BR-REMINDER-DELIVERY, BR-QUIET-HOURS |
| D24 | How long is a conversation kept? | Until an adult in it deletes it. Children cannot | BR-CHAT-MEMBER-ACCESS |
| D25 | What has to work first, and what about existing data? | The owner is the only user so far and wants to use many things soon. "No necesito rollback hacia atrás (…) la instalación local que tenemos es la única instalación conocida (…) si se tiene que ir toda la mierda y hacer un reseteo, no pasa nada." A reset is acceptable, though not preferred. Then confirmed: first, in the family group, what is on today, Plans for anyone, shopping and reminders | Delivery and migration: [refinement agreement](../../../../engineering/platform-442-refinement.md#next-increment) |

In the D2 answer the owner also gave a direction for architecture: "Head como tal ya no tiene sentido de forma aislada. Luego, head debería ser un módulo dentro de el backend de DomusMind. No sé si un microservicio aparte o otro módulo dentro del monolito." That is recorded for [#445](https://github.com/juangcarmona/domusmind/issues/445) as decision A3. It does not change this change's behaviour.

### Why the definition looks like this

- **Decisions stay explicit.** A clear request for a small reversible change is a decision. Everything else is shown and confirmed once. The owning area always checks the change.
- **One set of rules.** Conversations differ in who is in them, not in how changes work.
- **Privacy changes, and the product says so.** Until now DomusMind discarded every message not addressed to it. It will keep the last 100 of each Telegram conversation, including the family group (D19). An agent may open them only to answer a request made there, and nothing else uses them. What members ask the bot is kept as history (D24).
- **Agents speak, people decide.** An agent can start a message, but a change still needs someone's button (D22).
- **The model says what, not how.** Aspire, repository layout, migration and delivery automation belong to #445, [#455](https://github.com/juangcarmona/domusmind/issues/455) and [#456](https://github.com/juangcarmona/domusmind/issues/456). See the [requirement map](impact-review.md#what-replaced-the-previous-draft).

The platform definition is split so that each part can be reviewed on its own. The parts are applied in this order:

| Order | Product Change | Covers |
| --- | --- | --- |
| 1 | This change | Platform scope, conversations and changes, end of Inbox, outage recovery |
| 2 | [Household documents and answers](../../active/chg-household-documents-and-answers/change.md) | Originals, audience, processing, cited answers, saving from the group |
| 3 | [Agents and operations](../../active/chg-platform-agents-and-operations/change.md) | Grants, memory, skills, integrations, schedules, nodes, recovery |

CON-PRODUCT-CURRENT-SCOPE names areas that changes 2 and 3 define. The constraint itself says that it grants them no behaviour. Until change 2 is accepted, files sent to the group stay outside the product, as today.

Superseded definitions are marked `deprecated` rather than removed, so OpenSpec and architecture citations keep resolving while their documents are updated.

## Affected Product Areas

Product scope, Chats, Inbox, Lists, Agenda and Telegram. The [source map](source-map.md) records what happened to each of the 27 proposals. The [impact review](impact-review.md) explains every affected accepted artifact. The [#443 inventory](../../../../engineering/platform-443-baseline.md) supplies the evidence about current behaviour.

## Open Questions

No question blocks the review of this change. These details are still open:

- **Undo:** how long it stays available. Proposal: 10 minutes.
- **Someone who joins a conversation later:** they can read in Chats only what was said since they joined. Telegram may show them more.
- **A child who becomes an adult member:** whether managers keep access to the child's earlier conversations.
- **Notices:** which kinds agents give, and how many a day. Proposal: at most three.
- **Changes made elsewhere:** a Plan created in a private conversation is visible in the household Agenda, its reminder goes to the family group, and the group is told if it affects someone who was not in the conversation. The bot says so before confirming. A surprise cannot be planned this way yet.
- **Reminders at other times:** the draft sends a late reminder after an outage if the Plan has not started, and sends one that quiet hours later cover just before they start.
- **Reminders on list items** still reach nobody. D23 was about Plans.
- **What a hosted model may receive:** recent messages can go to it with a request, as D5 allows for ordinary requests.
- **An adult changed to the Child role:** the draft keeps private what they had kept private before.
- **Confirmed on 23 December 2026:** recovery after outages of any length without verifying the group again, when the same people are in it; and no web setup before the first change in the group.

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

- A manager has checked what Inbox and the earlier Chats threads contain. Very little was found. The owner accepts a reset (D25), but this change deletes nothing by itself, and any deletion is confirmed when it is about to happen.
- Members can create a dated timeline note without Inbox. The API supports it, but no screen that creates one was found. Plan reminders are covered by FR-TELEGRAM-REMINDERS.

**Owner decision, 23 December 2026.** The owner approved the change and lifted both conditions, because applying the definition removes nothing from the running product. The content of Inbox and the earlier Chats threads was not checked first. Both points now apply before Inbox is removed in [#439](https://github.com/juangcarmona/domusmind/issues/439). The approval does not cover the open questions or the proposed thresholds above.

Applying the definition does not deliver it. Today only the family group works. It asks for confirmation before every shopping change, has no Undo, cannot remove a product, creates Plans only for the person who asks, cannot change or cancel them, and refuses overlaps. Reminders reach nobody, agents do not speak first, quiet hours belong to each publication, and Chats uses its own assistant with `@dm` and stages Inbox proposals.

## Product Acceptance

- Adding, removing or marking products from the group or Chats takes one message, changes the list once, and can be undone. Until Undo exists for a change, it is confirmed.
- An adult creates, moves and cancels a Plan for any member with one button each. A child can do so only for themselves. The Plan shows any overlap first and appears in the household and member Agenda and in the Day, Week and Month views.
- A reminder is published once in the family group, follows its Plan and respects quiet hours and their exceptions.
- An agent gives a notice that nobody asked for, and nothing changes until a person accepts it.
- In a conversation between the parents, the bot answers what only they may read, and nothing of it appears elsewhere.
- An agent understands "apúntalo" from the recent messages. The 101st message replaces the oldest, and without a request no model reads any.
- Nobody else can confirm or undo a member's request, and Undo never overwrites another person's change.
- Another member, including a manager, cannot read an adult's private conversation, and nothing from any private conversation appears in the group.
- Managers can read a child's Plans, private lists, external calendar entries and conversations. The child is told, a brother or sister cannot read them, and they never appear in the group.
- With agents and models stopped, the group still answers about today and about shared lists.
- After a six-hour outage with the same members, the group works without setup. With a changed audience it stays paused.
- Inbox accepts nothing on any interface.
- OpenSpec, architecture and design documents that cite changed artifacts are updated in the pull request that applies this change.

## Out of Scope

- Requests for tasks, routines, meals, assets, people or settings other than quiet hours. Each needs its own refinement under [#440](https://github.com/juangcarmona/domusmind/issues/440). BR-FAMILY-ACTION-CONFIRMATION already says that they will need confirmation.
- Messages between people, personal notes, voice, other messaging channels and calendar write-back.
- Agents that act without being asked, and reminders outside the family group.
- Finance, property management and the 49 roadmap ideas in the superseded CHG-ROADMAP.
- Approving or applying this change, importing repositories, deploying, deleting data or changing providers.
