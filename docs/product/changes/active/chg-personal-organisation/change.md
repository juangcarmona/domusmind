---
id: CHG-PERSONAL-ORGANISATION
type: product-change
title: Private Gmail review and a personal Agenda across accounts
status: draft
base-revision: 'f4e1f2b3425ffb9b1f3f36d8b11a5e526939e763'
operations:
  add:
    - UC-PERSONAL-GMAIL-REVIEW
    - UC-CALENDAR-CONNECT-GOOGLE
    - FR-PERSONAL-GMAIL-REVIEW
    - FR-CALENDAR-CONNECT-GOOGLE
    - SB-PERSONAL-GMAIL-MULTIPLE-ACCOUNTS
    - SB-PERSONAL-GMAIL-PRIVATE-ACCESS
    - SB-PERSONAL-GMAIL-SENDER-FREQUENCY
    - SB-PERSONAL-GMAIL-DEDICATED-CHAT
    - SB-AGENDA-GOOGLE-AND-OUTLOOK
  modify:
    - BC-CALENDAR
    - FR-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    - FR-WEB-CALENDAR-CONNECTIONS-SECTION
    - UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    - CON-CALENDAR-OUTLOOK-PULL-ONLY
    - CON-PRODUCT-CURRENT-SCOPE
    - BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
  remove: []
unaffected:
  - id: BR-AGENDA-ANSWER
    digest: sha256:7e9128888cbcd196f7d50716110d78ab7e083d38a2afa12d97f73ea88ecb8afb
    cause: BC-CALENDAR
    relationship: "applies-to"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The existing Agenda read or projection follows Calendar audience and disclosure rules, including the proposed choice for Google calendars."
  - id: BR-AREAS-ARCHIVED-LEAVES-WORK
    digest: sha256:a27c89d38a0bcdf511c4c7148eb56a4d9bbbc71b4798caa29748cf8a5e49ea66
    cause: BC-CALENDAR
    relationship: "applies-to"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The addition of a read-only calendar source does not make Area archival change household work."
  - id: BR-CALENDAR-EXTERNAL-ENTRIES-NEVER-BECOME-PLANS
    digest: sha256:f538589cc3d3dd54bfc8539b59e38f13f87b49547cf25e651e8ce2906810583e
    cause: BC-CALENDAR
    relationship: "applies-to"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "These provider-neutral rules already apply to imported Google entries."
  - id: BR-CALENDAR-EXTERNAL-ENTRIES-READ-ONLY
    digest: sha256:d130b6af857c8505fbba73b93c59e9059fe9c40f96f0f4ec3c5cab572f654f20
    cause: BC-CALENDAR
    relationship: "applies-to"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "These provider-neutral rules already apply to imported Google entries."
  - id: BR-CALENDAR-PLAN-BELONGS-TO-ONE-HOUSEHOLD
    digest: sha256:49a257891acf96132d3b06683a506f5d8bc0967daddbbbcb8e992dd9049d000f
    cause: BC-CALENDAR
    relationship: "applies-to"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Google is an additional read-only source. Core Plan rules remain independent of provider connections."
  - id: BR-CALENDAR-WHO-PLANS-FOR-WHOM
    digest: sha256:6947f51e95e1fbacb010e3c918fbaebca9047543d8866372441b1b618e4897db
    cause: BC-CALENDAR
    relationship: "applies-to"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Google is an additional read-only source. Core Plan rules remain independent of provider connections."
  - id: BR-DIRECT-READS-WITHOUT-AGENTS
    digest: sha256:916f9dbf2e903d77dec5ef2886272f04166bde59cd82ceb8c716b65e622fb3d7
    cause: BC-CALENDAR
    relationship: "applies-to"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The existing Agenda read or projection follows Calendar audience and disclosure rules, including the proposed choice for Google calendars."
  - id: BR-PRODUCT-HOUSEHOLD-LANGUAGE
    digest: sha256:4cd49287d1f3497a9d6c1d3bbeed577f7bc501645133e490326fe48cacf6f7ef
    cause: BC-CALENDAR
    relationship: "applies-to"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The Calendar vocabulary already covers this provider in terms of connections, feeds, and imported entries."
  - id: BR-REMINDER-DELIVERY
    digest: sha256:2501bef37723e57ffb0a0b010c0c45378463edb6dc7b4f6c72b43b481e9064d6
    cause: BC-CALENDAR
    relationship: "applies-to"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The Google connector does not create reminders or change their scheduling or delivery."
  - id: CON-PRODUCT-HOUSEHOLD-ASSETS-BOUNDARIES
    digest: sha256:cdc3766e60717f042d2a1c5b99f93b4e62ec710bfaa9fa7c4b7fe798d661a659
    cause: BC-CALENDAR
    relationship: "applies-to"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Google import introduces no change to the household assets or obligations boundary."
  - id: CON-PRODUCT-HOUSEHOLD-FIRST
    digest: sha256:40c8628e2f44fba175c52ed382f24022d58756b9784aeb6d53fc21b0348a2792
    cause: BC-CALENDAR
    relationship: "applies-to"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The Google connection continues to serve household coordination through Agenda with owner-controlled visibility."
  - id: CON-PRODUCT-NO-MAGIC-AUTOMATION
    digest: sha256:b2f70ae133049977a0b4fbca579a482a53648c8733522c106f17b031fd7d9471
    cause: BC-CALENDAR
    relationship: "applies-to"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Google import uses explicit consent and calendar selection and does not create household records."
  - id: CON-PRODUCT-SEPARATE-AXES
    digest: sha256:f0adb53673dfbfd7051791182578f9ee2f44e0a37b7699c16258854579342a13
    cause: BC-CALENDAR
    relationship: "applies-to"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Calendar sources add entries to the existing Agenda scopes and modes. The navigation and structure are provider-neutral."
  - id: UC-CALENDAR-CONNECT-OUTLOOK
    digest: sha256:cbcecc48209ed6e78e1220347a72e5b163158f016d775df9e27bd0d6071bd121
    cause: CON-CALENDAR-OUTLOOK-PULL-ONLY
    relationship: "applies-to"
    cause-digest: sha256:17e3880e60aaecd67315eefd09cc8fe714df1864fb9b45de8f6a68f39ec174a7
    reason: "Existing Outlook-specific choices and scenarios still describe the Outlook experience."
  - id: UC-CALENDAR-REFRESH-EXTERNAL-CALENDARS
    digest: sha256:dc2dec865dd54db65c10e3c2826c8f4e9bef08c7d722102d2c1869db0af6bab3
    cause: CON-CALENDAR-OUTLOOK-PULL-ONLY
    relationship: "applies-to"
    cause-digest: sha256:17e3880e60aaecd67315eefd09cc8fe714df1864fb9b45de8f6a68f39ec174a7
    reason: "The existing provider-neutral synchronization semantics, horizon and isolated failure behavior apply to Google calendars."
  - id: UC-CALENDAR-SYNC-EXTERNAL-CALENDAR
    digest: sha256:f746aca62b90d3d0aae89897c14887090dc6c05b5e944f4c03de96d17fa0c2f1
    cause: CON-CALENDAR-OUTLOOK-PULL-ONLY
    relationship: "applies-to"
    cause-digest: sha256:17e3880e60aaecd67315eefd09cc8fe714df1864fb9b45de8f6a68f39ec174a7
    reason: "The existing provider-neutral synchronization semantics, horizon and isolated failure behavior apply to Google calendars."
  - scope: product
    cause: CON-PRODUCT-CURRENT-SCOPE
    relationship: "applies-to"
    cause-digest: sha256:092339e3eb642e334d1235333ded06064b5b8a0facb10276149d0d06c6f1de90
    reason: "The scope adds explicit private mail review and Google import while each existing household capability and outside-scope boundary stays governed by its own product artifacts."
  - id: UC-AGENDA-CREATE-FROM-AGENDA
    digest: sha256:d8e18c21d14a7b50b62db989c3360720412e377f6b5d0379a700392cbd62aa6d
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Google is an additional read-only source. Core Plan rules remain independent of provider connections."
  - id: UC-AGENDA-INSPECT-ENTRY
    digest: sha256:1382edcab705450a9a4104df8558ec9c3cfcc2203ec956e10c122f6b9953d547
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Source labels, read-only detail, and permitted redaction remain the presentation rules after audience filtering."
  - id: UC-AGENDA-NAVIGATE
    digest: sha256:0e93eb4e2202c85e7efedbe0b55af802aa0970053e80179ff1683cf4b64a951d
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Calendar sources add entries to the existing Agenda scopes and modes. The navigation and structure are provider-neutral."
  - id: UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
    digest: sha256:48ba472a1b3007a05e546fc9409b20a6f48bc4c9da1ef0b62c69ccb243751f82
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The existing Agenda read or projection follows Calendar audience and disclosure rules, including the proposed choice for Google calendars."
  - id: UC-AGENDA-VIEW-MEMBER-AGENDA
    digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The existing Agenda read or projection follows Calendar audience and disclosure rules, including the proposed choice for Google calendars."
  - id: UC-CALENDAR-ADD-DATED-NOTE
    digest: sha256:dbceaecd62fe94efa6873dd1de2262346f7ef342a9b3349ce94a95d49a420b93
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Native dated notes keep their separate record and behavior."
  - id: UC-CALENDAR-CANCEL-PLAN
    digest: sha256:8a289622c9baf49e172796a21809e638e83d1772fb8bdd0090d2005dc33aca4c
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Google is an additional read-only source. Core Plan rules remain independent of provider connections."
  - id: UC-CALENDAR-CONNECT-OUTLOOK
    digest: sha256:cbcecc48209ed6e78e1220347a72e5b163158f016d775df9e27bd0d6071bd121
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Existing Outlook-specific choices and scenarios still describe the Outlook experience."
  - id: UC-CALENDAR-DISCONNECT-EXTERNAL-CALENDAR
    digest: sha256:3a3e5fa7533474185fbda7d556bb496ff71feb16302a5e219ff587eba5a386bc
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The existing operation already uses the selected external connection and Calendar authorization."
  - id: UC-CALENDAR-EDIT-PLAN-DETAILS
    digest: sha256:720ea4a65f794b9cc1b7700c96547f7ad8c88dbfa9dd90c61caa668b1fd619c4
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Google is an additional read-only source. Core Plan rules remain independent of provider connections."
  - id: UC-CALENDAR-MANAGE-PLAN-PARTICIPANTS
    digest: sha256:c43784ff07de595c417768030d8d857dbaff95ca32aa2125626048e27d082e22
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Google is an additional read-only source. Core Plan rules remain independent of provider connections."
  - id: UC-CALENDAR-MANAGE-PLAN-REMINDERS
    digest: sha256:a18c706609245afb9e80b31a9d7a4784cab0a0490daa724bdd4c9185328335b9
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The Google connector does not create reminders or change their scheduling or delivery."
  - id: UC-CALENDAR-MANAGE-SUBSCRIPTIONS
    digest: sha256:168807f8eae8f0db7c05701e52809b736b80e8e6278a6c9154bbb83cae719517
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The existing subscriptions apply their own authorized outbound scope."
  - id: UC-CALENDAR-READ-SUBSCRIPTION-FEED
    digest: sha256:fc4358be16ccbfa6e64d244d9268b545063c25b9c3225badcb4cf86f27f5daba
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The existing subscriptions apply their own authorized outbound scope."
  - id: UC-CALENDAR-REFRESH-EXTERNAL-CALENDARS
    digest: sha256:dc2dec865dd54db65c10e3c2826c8f4e9bef08c7d722102d2c1869db0af6bab3
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The existing provider-neutral synchronization semantics, horizon and isolated failure behavior apply to Google calendars."
  - id: UC-CALENDAR-RESCHEDULE-PLAN
    digest: sha256:777bf61d1c1cbaddb516b1ecd3d74db18e6f6b028017803cc4c25753624b1918
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Google is an additional read-only source. Core Plan rules remain independent of provider connections."
  - id: UC-CALENDAR-REVIEW-HOUSEHOLD-CONNECTION-STATUS
    digest: sha256:4d576c74aa6e503f069c0d2ad310b84cd7493c660e23e9b8aaa0bcfd56b0aa89
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Manager visibility is the existing status-only summary and does not expose a provider account or calendar audience."
  - id: UC-CALENDAR-SCHEDULE-PLAN
    digest: sha256:49424b92fd90f39819f0a4cb4637214cb34741972c3990484a2ee8bede16ba17
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Google is an additional read-only source. Core Plan rules remain independent of provider connections."
  - id: UC-CALENDAR-SYNC-EXTERNAL-CALENDAR
    digest: sha256:f746aca62b90d3d0aae89897c14887090dc6c05b5e944f4c03de96d17fa0c2f1
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The existing provider-neutral synchronization semantics, horizon and isolated failure behavior apply to Google calendars."
  - id: UC-CALENDAR-VIEW-EXTERNAL-CALENDAR-CONNECTIONS
    digest: sha256:221ca53d592fd471ed20cb7de71e34f68dbe3d69d4e8190e4f6f3f4bc715a293
    cause: BC-CALENDAR
    relationship: "bounded-context"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The existing operation already uses the selected external connection and Calendar authorization."
  - id: TERM-AGENDA
    digest: sha256:33774c64622b00c9f63f756eb629bc119e67acc557bbc446555a6111cf790976
    cause: BC-CALENDAR
    relationship: "defined-in"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Calendar sources add entries to the existing Agenda scopes and modes. The navigation and structure are provider-neutral."
  - id: TERM-AGENDA-MODE
    digest: sha256:c6b80ef7bcb2266ea8b3c50eb6c9954d594714d921a8102973bca252ca48e2ac
    cause: BC-CALENDAR
    relationship: "defined-in"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Calendar sources add entries to the existing Agenda scopes and modes. The navigation and structure are provider-neutral."
  - id: TERM-AGENDA-SCOPE
    digest: sha256:ceeec597aea248359259463b13030ebd9226083ab75cbc8db1103b1d119e77b7
    cause: BC-CALENDAR
    relationship: "defined-in"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Calendar sources add entries to the existing Agenda scopes and modes. The navigation and structure are provider-neutral."
  - id: TERM-CALENDAR-SUBSCRIPTION
    digest: sha256:cedc0b1c2b89b20e16f3332e222c5db3aedd6c2ad530cb30a74e665f0ef72c83
    cause: BC-CALENDAR
    relationship: "defined-in"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The existing subscriptions apply their own authorized outbound scope."
  - id: TERM-EXTERNAL-CALENDAR-CONNECTION
    digest: sha256:71fd7f91ddaeb838b698bee045adaad8e95f3790cd3637633ab0fb9ff4af6671
    cause: BC-CALENDAR
    relationship: "defined-in"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The Calendar vocabulary already covers this provider in terms of connections, feeds, and imported entries."
  - id: TERM-EXTERNAL-CALENDAR-ENTRY
    digest: sha256:1591f204cb6607d62de4a20fcd43b8d8ed490627b564bd7c571e356299fd85fa
    cause: BC-CALENDAR
    relationship: "defined-in"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The Calendar vocabulary already covers this provider in terms of connections, feeds, and imported entries."
  - id: TERM-EXTERNAL-CALENDAR-FEED
    digest: sha256:772d12e882f0dacbf4f924ec49feafbeb981292391ec93648456b5b9413a9792
    cause: BC-CALENDAR
    relationship: "defined-in"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The Calendar vocabulary already covers this provider in terms of connections, feeds, and imported entries."
  - id: TERM-EXTERNAL-CALENDAR-SYNC
    digest: sha256:a3d9b8e095f0b364908432a848de286a36b92d06f1188d33d37aa353fcb9cfb4
    cause: BC-CALENDAR
    relationship: "defined-in"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The existing provider-neutral synchronization semantics, horizon and isolated failure behavior apply to Google calendars."
  - id: TERM-HOUSEHOLD-TIMELINE
    digest: sha256:36a5f8f4457d08ce2acd207c69aaba66f247b8fa7b1084d8330850d8af3b0331
    cause: BC-CALENDAR
    relationship: "defined-in"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The existing Agenda read or projection follows Calendar audience and disclosure rules, including the proposed choice for Google calendars."
  - id: TERM-PLAN
    digest: sha256:a1ff0f3de21aac20325b367ed1898b3eb3688f97d6c3e0b60b798c724025b07b
    cause: BC-CALENDAR
    relationship: "defined-in"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Google is an additional read-only source. Core Plan rules remain independent of provider connections."
  - id: TERM-PLAN-PARTICIPANT
    digest: sha256:d26d0159e743bf71f303e354e9c99b328c0601388d7378c6e2fb1ea03d6126b4
    cause: BC-CALENDAR
    relationship: "defined-in"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "Google is an additional read-only source. Core Plan rules remain independent of provider connections."
  - id: TERM-REMINDER
    digest: sha256:b38b1c576bee0732b7aea54f6f1216c03fe33cc574b7b8919307fbd87b8972e1
    cause: BC-CALENDAR
    relationship: "defined-in"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The Google connector does not create reminders or change their scheduling or delivery."
  - id: TERM-SYNC-HORIZON
    digest: sha256:d5e8c5b396642312a552935a31f6134a752040f75fb821ceb329e545f6aac81f
    cause: BC-CALENDAR
    relationship: "defined-in"
    cause-digest: sha256:051227020eb4d45b90e91525bdde6a73353cbeaf246f872ed3fae2a8a9f07617
    reason: "The existing provider-neutral synchronization semantics, horizon and isolated failure behavior apply to Google calendars."
  - id: FR-AGENDA-EXTERNAL-ENTRY-PRESENTATION
    digest: sha256:007078bbe84f23b70f3937b7642d11f84ce881127f76b10651ff7ecd18c174d6
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: "derived-from"
    cause-digest: sha256:afeae4c7d0a4ed887eead7c490265933bd32b9d3ca3bbcb4c82b03c7f35dae01
    reason: "Source labels, read-only detail, and permitted redaction remain the presentation rules after audience filtering."
  - id: FR-AGENDA-HOUSEHOLD-TIMELINE
    digest: sha256:63d42626b1ae5adb59517418d3f3cf0f0d0092cf9a56602c1922256eafa2917b
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: "derived-from"
    cause-digest: sha256:afeae4c7d0a4ed887eead7c490265933bd32b9d3ca3bbcb4c82b03c7f35dae01
    reason: "The existing Agenda read or projection follows Calendar audience and disclosure rules, including the proposed choice for Google calendars."
  - id: FR-AGENDA-MEMBER-AGENDA
    digest: sha256:e38a286704259f281f9568b19b7e821dee83a4e2912049819d4fe9fc1fa1baac
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: "derived-from"
    cause-digest: sha256:afeae4c7d0a4ed887eead7c490265933bd32b9d3ca3bbcb4c82b03c7f35dae01
    reason: "The existing Agenda read or projection follows Calendar audience and disclosure rules, including the proposed choice for Google calendars."
  - id: UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
    digest: sha256:48ba472a1b3007a05e546fc9409b20a6f48bc4c9da1ef0b62c69ccb243751f82
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: "governed-by"
    cause-digest: sha256:afeae4c7d0a4ed887eead7c490265933bd32b9d3ca3bbcb4c82b03c7f35dae01
    reason: "The existing Agenda read or projection follows Calendar audience and disclosure rules, including the proposed choice for Google calendars."
  - id: UC-AGENDA-VIEW-MEMBER-AGENDA
    digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: "governed-by"
    cause-digest: sha256:afeae4c7d0a4ed887eead7c490265933bd32b9d3ca3bbcb4c82b03c7f35dae01
    reason: "The existing Agenda read or projection follows Calendar audience and disclosure rules, including the proposed choice for Google calendars."
  - id: UC-CALENDAR-CONNECT-OUTLOOK
    digest: sha256:cbcecc48209ed6e78e1220347a72e5b163158f016d775df9e27bd0d6071bd121
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: "governed-by"
    cause-digest: sha256:afeae4c7d0a4ed887eead7c490265933bd32b9d3ca3bbcb4c82b03c7f35dae01
    reason: "Existing Outlook-specific choices and scenarios still describe the Outlook experience."
  - id: SB-AGENDA-CALENDAR-DEFAULT-OVERRIDE
    digest: sha256:d489f23cc7e3334ad31f414f51c3f1c416534b051631b7e4f92978aa09106d62
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: "illustrates"
    cause-digest: sha256:afeae4c7d0a4ed887eead7c490265933bd32b9d3ca3bbcb4c82b03c7f35dae01
    reason: "The existing detail override remains effective within the allowed audience."
  - id: SB-AGENDA-EXTERNAL-SHOWN-AS-BUSY
    digest: sha256:480d9117f5ac6ec5bd77905cd36f2cb1df6acd4dcf0452aa34fecb7bbedc0faf
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: "illustrates"
    cause-digest: sha256:afeae4c7d0a4ed887eead7c490265933bd32b9d3ca3bbcb4c82b03c7f35dae01
    reason: "Source labels, read-only detail, and permitted redaction remain the presentation rules after audience filtering."
  - id: SB-AGENDA-HOUSEHOLD-SHARED-EXTERNAL
    digest: sha256:edf5cf022f776fe490d8569af6c94313a24bc2d0d71470de566addc232f369a6
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: "illustrates"
    cause-digest: sha256:afeae4c7d0a4ed887eead7c490265933bd32b9d3ca3bbcb4c82b03c7f35dae01
    reason: "The scenario still verifies eligible shared entries. The proposed Google scenario covers owner-only entries."
  - id: SB-AGENDA-OUTLOOK-PRIVATE-BUSY
    digest: sha256:f6dfcceb0fb72b340d8b88b2b188d4cac7e8a9da0ee03a031fd9b47eec4824a4
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: "illustrates"
    cause-digest: sha256:afeae4c7d0a4ed887eead7c490265933bd32b9d3ca3bbcb4c82b03c7f35dae01
    reason: "Existing Outlook-specific choices and scenarios still describe the Outlook experience."
  - id: SB-AGENDA-REDUCED-WORK-ENTRY
    digest: sha256:f8285714c683e8641cfb591a597be2d3127dd2beecc12b52ffc5a6ac32b1b0d5
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: "illustrates"
    cause-digest: sha256:afeae4c7d0a4ed887eead7c490265933bd32b9d3ca3bbcb4c82b03c7f35dae01
    reason: "Source labels, read-only detail, and permitted redaction remain the presentation rules after audience filtering."
  - id: SB-TELEGRAM-DAY-WITH-CALENDARS
    digest: sha256:a041f78434b5658e7caadade4efe0c804381975888e60236498d704eae574e98
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: "illustrates"
    cause-digest: sha256:afeae4c7d0a4ed887eead7c490265933bd32b9d3ca3bbcb4c82b03c7f35dae01
    reason: "This Telegram scenario continues to exercise the existing conversational disclosure rules."
  - id: SB-AGENDA-CALENDAR-DEFAULT-OVERRIDE
    digest: sha256:d489f23cc7e3334ad31f414f51c3f1c416534b051631b7e4f92978aa09106d62
    cause: UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    relationship: "illustrates"
    cause-digest: sha256:d1e688537fb0feec11003a261d1e57e433120735b141cd837ffab79ccc7e0cc2
    reason: "The existing detail override remains effective within the allowed audience."
  - id: SB-CALENDAR-CONFIGURE-SELECTION-AND-HORIZON
    digest: sha256:1d30d2d05e242313bb1b6df92582aabf7d14327baa86c663f490a8c13aa9ce43
    cause: UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    relationship: "illustrates"
    cause-digest: sha256:d1e688537fb0feec11003a261d1e57e433120735b141cd837ffab79ccc7e0cc2
    reason: "The existing selection, horizon and refresh settings retain their behavior. Audience is an additional choice for Google calendars."
  - id: SB-CALENDAR-DESELECT-FEED
    digest: sha256:90876b7145514f5b21efdc45116772200cb482f879c93de9394ccc68f7d610be
    cause: UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    relationship: "illustrates"
    cause-digest: sha256:d1e688537fb0feec11003a261d1e57e433120735b141cd837ffab79ccc7e0cc2
    reason: "The existing selection, horizon and refresh settings retain their behavior. Audience is an additional choice for Google calendars."
  - id: SB-CALENDAR-HORIZON-CHANGE-RELOADS
    digest: sha256:32a934be9368ab2a4f217b0efdb3b31f5a6c73abbdc43ef10da1da29a3cbf5d4
    cause: UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    relationship: "illustrates"
    cause-digest: sha256:d1e688537fb0feec11003a261d1e57e433120735b141cd837ffab79ccc7e0cc2
    reason: "The existing selection, horizon and refresh settings retain their behavior. Audience is an additional choice for Google calendars."
  - id: SB-CALENDAR-UNSUPPORTED-HORIZON
    digest: sha256:0ef2bf7bdb22fe129bb9ccdf5a9b808c2213742359b664c6499e472b5b3da8a9
    cause: UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    relationship: "illustrates"
    cause-digest: sha256:d1e688537fb0feec11003a261d1e57e433120735b141cd837ffab79ccc7e0cc2
    reason: "The existing selection, horizon and refresh settings retain their behavior. Audience is an additional choice for Google calendars."
  - id: SB-WEB-CHANGE-CONNECTION
    digest: sha256:bc05232613ada57c7326c499239874fcfa1bd7c1f41d185d1c5cd09ffd02b420
    cause: UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    relationship: "illustrates"
    cause-digest: sha256:d1e688537fb0feec11003a261d1e57e433120735b141cd837ffab79ccc7e0cc2
    reason: "The existing selection, horizon and refresh settings retain their behavior. Audience is an additional choice for Google calendars."
  - id: JRN-CALENDAR-BRING-OUTLOOK-INTO-AGENDA
    digest: sha256:2067d99f3549eccc7f26b236c1ef823e1b843339bd52fc540abd05d8a1c80b32
    cause: UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    relationship: "steps[].use-case"
    cause-digest: sha256:d1e688537fb0feec11003a261d1e57e433120735b141cd837ffab79ccc7e0cc2
    reason: "Existing Outlook-specific choices and scenarios still describe the Outlook experience."
---

## Problem

A member checks multiple mailboxes for messages requiring attention and multiple calendars to see what they have committed to. Agenda can import Outlook calendars. The accepted product has no Google Calendar import or private mailbox review.

## Intended Product Outcome

An adult member can create a dedicated private chat with their own agent in DomusMind web and in Telegram. Every message the member sends in that chat goes to the selected agent. The agent answers questions across the full message history of all enabled and authorized accounts. Gmail is the first provider. The member can search and summarize email, ask who writes and how often over a given period, and follow links to original messages or threads. The pilot processes mail using the configured local model. Their personal Agenda combines selected Google and Outlook calendars, with the source and availability of each connection visible. For each calendar the owner chooses whether to include it and whether the household may see it, subject to the existing calendar detail and privacy rules. Each Google account can grant mail and calendar access independently.

## Rationale

Reviewing mail and time commitments together reduces repeated checks and missed messages. Issues [#575](https://github.com/juangcarmona/domusmind/issues/575) and [#688](https://github.com/juangcarmona/domusmind/issues/688) capture the broader goal and this first slice.

## Affected Product Areas

Personal Agenda, external calendar connections, member settings, private conversations and agent authority.

## Open Questions

- Default for review: use the existing private chat retention rules for the user’s messages and the agent’s summaries with source links. Keep only the minimum content needed to answer, with no separate mailbox copy or stored raw excerpts. On disconnect, keep prior summaries and links under ordinary chat retention and stop new access. Does this default fit the retention and deletion rules for both surfaces?
- What freshness must Agenda promise for Google Calendar, and how should a partial result be presented?

## Product Acceptance

- In dedicated chats on web and Telegram the member can send successive messages without naming the agent again. The selected personal agent answers each message in that chat.
- From their personal chat the member can search by sender or content across three Gmail accounts and follow links to original threads. They can ask how often a sender wrote during a specified period and see the period, account coverage and any incomplete counts.
- The member asks “¿Qué compromisos he adquirido esta semana?”, “¿Hay algún email urgente esta semana?” and “¿Me contestó Gema con lo del seguro?”. The answers link to supporting messages or threads and distinguish uncertainty from an answer based on complete coverage.
- Managed child accounts cannot connect Google for this first release or request mailbox review.
- One failed or revoked mailbox is identified independently. Other authorized sources remain usable. A group or different member receives no mail or connection details.
- Selected calendars from three Google accounts and Outlook appear in the member's Agenda, with source attribution and stale or unavailable connections indicated.
- The member can disconnect each capability independently and no new provider access occurs for that capability.

## Out of Scope

The first slice excludes managed child accounts, reading or analysing attachments, external model processing, scheduled daily review, Outlook mail, mailbox writes, calendar write-back and creating or updating Agenda entries from email. The broader delivery remains in issue #575.
