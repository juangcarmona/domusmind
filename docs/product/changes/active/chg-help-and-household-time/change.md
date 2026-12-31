---
id: CHG-HELP-AND-HOUSEHOLD-TIME
type: product-change
title: Describe the help of the bot and the hour of connected entries
status: approved
base-revision: '56374f43'
operations:
  add:
    - SB-TELEGRAM-HELP-EXAMPLES
    - SB-AGENDA-CONNECTED-ENTRY-HOUSEHOLD-TIME
  modify:
    - SB-FAMILY-ACTION-OVERLAP
    - UC-TELEGRAM-ASK
    - TERM-EXTERNAL-CALENDAR-ENTRY
  remove: []
unaffected:
  - id: QR-ASSISTANT-PROVIDER-PRIVACY
    cause: UC-TELEGRAM-ASK
    relationship: applies-to
    digest: sha256:e5af6ef8d8e25413ac0c33b55148bd260e722b82deefb5953b2c6027a3668e1d
    cause-digest: sha256:d735e36ebda59a1cd79dd19ec11c236746b6ed1c56c208047b858b7d7902f44b
    reason: "The use case gains an alternative flow for /help. Its other flows and conditions stay."
  - id: QR-FAMILY-REQUEST-RELIABILITY
    cause: UC-TELEGRAM-ASK
    relationship: applies-to
    digest: sha256:8ba67fa29bb0708cd466f62f5a097462e3a1620566fcaf424f8f989eacbc6ab4
    cause-digest: sha256:d735e36ebda59a1cd79dd19ec11c236746b6ed1c56c208047b858b7d7902f44b
    reason: "The use case gains an alternative flow for /help. Its other flows and conditions stay."
  - id: QR-TELEGRAM-PRIVACY
    cause: UC-TELEGRAM-ASK
    relationship: applies-to
    digest: sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba
    cause-digest: sha256:d735e36ebda59a1cd79dd19ec11c236746b6ed1c56c208047b858b7d7902f44b
    reason: "The use case gains an alternative flow for /help. Its other flows and conditions stay."
  - id: FR-TELEGRAM-REPLY
    cause: UC-TELEGRAM-ASK
    relationship: derived-from
    digest: sha256:a59f04e78897e4067fff351849bdd61f9d3cc99969957d72ef613d5e60624799
    cause-digest: sha256:d735e36ebda59a1cd79dd19ec11c236746b6ed1c56c208047b858b7d7902f44b
    reason: "The use case gains an alternative flow for /help. Its other flows and conditions stay."
  - id: FR-TELEGRAM-RESUME-AFTER-OUTAGE
    cause: UC-TELEGRAM-ASK
    relationship: derived-from
    digest: sha256:76628546d6bd284cc189ec2edb5462f762b4852c3c973ec10d19b2fefc7096f6
    cause-digest: sha256:d735e36ebda59a1cd79dd19ec11c236746b6ed1c56c208047b858b7d7902f44b
    reason: "The use case gains an alternative flow for /help. Its other flows and conditions stay."
  - id: SB-AGENT-LOOKS-BACK
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:c512a364afa29de4c00bae8498db91d88352ac0b841a1b5bc5435d16f3170f93
    cause-digest: sha256:d735e36ebda59a1cd79dd19ec11c236746b6ed1c56c208047b858b7d7902f44b
    reason: "The use case gains an alternative flow for /help. Its other flows and conditions stay."
  - id: SB-TELEGRAM-ASSISTANT-PERMISSION-STAYS
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:2e58739092ad6bcacd7fa7e3ca4eaf65185dcbf9bcf072e1d366111157550878
    cause-digest: sha256:d735e36ebda59a1cd79dd19ec11c236746b6ed1c56c208047b858b7d7902f44b
    reason: "The use case gains an alternative flow for /help. Its other flows and conditions stay."
  - id: SB-TELEGRAM-CHANGED-AUDIENCE-STAYS-PAUSED
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:7e2af18072243362657dab7b8046e6ee8153cf5f8ab4cd97bf5c45f40a61d056
    cause-digest: sha256:d735e36ebda59a1cd79dd19ec11c236746b6ed1c56c208047b858b7d7902f44b
    reason: "The use case gains an alternative flow for /help. Its other flows and conditions stay."
  - id: SB-TELEGRAM-DAY-WITH-CALENDARS
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:a041f78434b5658e7caadade4efe0c804381975888e60236498d704eae574e98
    cause-digest: sha256:d735e36ebda59a1cd79dd19ec11c236746b6ed1c56c208047b858b7d7902f44b
    reason: "The use case gains an alternative flow for /help. Its other flows and conditions stay."
  - id: SB-TELEGRAM-GROUP-READ
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:0af9f082160a532a6f9c009584f1c877b08cb84d97d823ec6eb5e4c2bd628b4a
    cause-digest: sha256:d735e36ebda59a1cd79dd19ec11c236746b6ed1c56c208047b858b7d7902f44b
    reason: "The use case gains an alternative flow for /help. Its other flows and conditions stay."
  - id: SB-TELEGRAM-MODEL-DOWN-SHOWS-CONTROLS
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:ddc69ae9b0c1bac1936e16927283618d2edb4625f530f7575edb3f4bd2047b09
    cause-digest: sha256:d735e36ebda59a1cd79dd19ec11c236746b6ed1c56c208047b858b7d7902f44b
    reason: "The use case gains an alternative flow for /help. Its other flows and conditions stay."
  - id: SB-TELEGRAM-ORDINARY-MESSAGE
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:9d1541cecda8115f30022ac911281e6b00b12c4cee8422fed4248dca937ad20c
    cause-digest: sha256:d735e36ebda59a1cd79dd19ec11c236746b6ed1c56c208047b858b7d7902f44b
    reason: "The use case gains an alternative flow for /help. Its other flows and conditions stay."
  - id: SB-TELEGRAM-RESUMES-AFTER-OUTAGE
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:0c951878c24ff49fc5731bb315e1f1be32c531cf0911fa1997ed3a7677fcc853
    cause-digest: sha256:d735e36ebda59a1cd79dd19ec11c236746b6ed1c56c208047b858b7d7902f44b
    reason: "The use case gains an alternative flow for /help. Its other flows and conditions stay."
  - id: JRN-FAMILY-SHOP-FROM-THE-GROUP
    cause: UC-TELEGRAM-ASK
    relationship: steps[].use-case
    digest: sha256:a91b2146c9285db65918b221477d36fc2e8f4a7942e83d47e1539c87c305ae60
    cause-digest: sha256:d735e36ebda59a1cd79dd19ec11c236746b6ed1c56c208047b858b7d7902f44b
    reason: "The use case gains an alternative flow for /help. Its other flows and conditions stay."
  - id: JRN-RECOVER-AFTER-POWER-CUT
    cause: UC-TELEGRAM-ASK
    relationship: steps[].use-case
    digest: sha256:d5e67632193bfb91d2e7eb78082733dee869b407289382d5e57f4d0a0ffe2f7e
    cause-digest: sha256:d735e36ebda59a1cd79dd19ec11c236746b6ed1c56c208047b858b7d7902f44b
    reason: "The use case gains an alternative flow for /help. Its other flows and conditions stay."
  - id: BR-AGENDA-ENTRY-PRIORITY-ORDER
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:01ee179e2c1be8bd924a388eda85bc3ef705c8cad586dd06e93d1858a2e25090
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: BR-CALENDAR-DISCONNECT-IS-LOCAL
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:4b321feb9a5f47fbcc724b1e6d70a152b70dc67343f5a0d518470aaeb67f19d8
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: BR-CALENDAR-EXTERNAL-ENTRIES-NEVER-BECOME-PLANS
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:f538589cc3d3dd54bfc8539b59e38f13f87b49547cf25e651e8ce2906810583e
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: BR-CALENDAR-EXTERNAL-ENTRIES-READ-ONLY
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:d130b6af857c8505fbba73b93c59e9059fe9c40f96f0f4ec3c5cab572f654f20
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: BR-CALENDAR-EXTERNAL-ENTRY-VISIBILITY
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:f5ff9e1bf15f609303b4f41707eb08eae2c98e859ccff3d7a30f470c7562f4ef
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: BR-CALENDAR-PRIVACY-METADATA-BACKFILL
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:8d6dcb68459176e84cfd6896be54149e5457454a64a56d893b5ab17f0a9575ca
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:6cf4a9050fc9ee397daa3d2669b9bc04a9cb4b98e1b65b285c8d9a696efbc089
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: BR-WEB-SETTINGS-STAYS-CONFIGURATION
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:359161ae6d2ae57e66e5f0e4d264593cac97a51760fdf377c0018076b62037f7
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: CON-PRODUCT-CURRENT-SCOPE
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:712cd316aac1fd24611302e73d6ea6188ac716501d36a7ecad9072f8bfc9d0c4
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: FR-AGENDA-ENTRY-TYPES-DISTINGUISHABLE
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:34fcb8400955765eb87f379cb37c5d9eb9f2d3173e4835b7b9d365de7bbd2f06
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: FR-AGENDA-EXTERNAL-ENTRY-PRESENTATION
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:007078bbe84f23b70f3937b7642d11f84ce881127f76b10651ff7ecd18c174d6
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: FR-AGENDA-INSPECT-ENTRY
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:7ceb40a9ad20a73f0e2360115bb75194c92925ac953784b97fb37184f26354c0
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: FR-AGENDA-MEMBER-AGENDA
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:e38a286704259f281f9568b19b7e821dee83a4e2912049819d4fe9fc1fa1baac
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: FR-CALENDAR-DISCONNECT-EXTERNAL-CALENDAR
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:a765e9f46bd2d5de55ff5c2e50daa4ac2eaef58df4ce44f8868cda2c9c2b4f76
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: FR-CALENDAR-SYNC-EXTERNAL-CALENDAR
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:f16504c1d6cf6675d7c6c69c42341df2bbd3bbf0bb34fafbdf436295cfe0d04b
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: FR-WEB-CONFIRM-DISCONNECT
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:1cbeb290a7623298a0504c813901a94e5f7e4d678de0dd33b13e9b659f85d640
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: SB-AGENDA-CALENDAR-DEFAULT-OVERRIDE
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:d489f23cc7e3334ad31f414f51c3f1c416534b051631b7e4f92978aa09106d62
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: SB-AGENDA-EXTERNAL-SHOWN-AS-BUSY
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:480d9117f5ac6ec5bd77905cd36f2cb1df6acd4dcf0452aa34fecb7bbedc0faf
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: SB-AGENDA-HOUSEHOLD-SHARED-EXTERNAL
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:edf5cf022f776fe490d8569af6c94313a24bc2d0d71470de566addc232f369a6
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: SB-AGENDA-IMPORTED-ENTRY-SAYS-ITS-SOURCE
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:f44dafa907b152e1bceec29549c2b8d9219cc31502cdb45b3c09d9ea6b973a08
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: SB-AGENDA-MEMBER-INCLUDES-IMPORTED
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:d931b63fe9991cc51625409b252c881ba5eb6336922881ca915b8aaa642bcd02
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: SB-AGENDA-OUTLOOK-PRIVATE-BUSY
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:f6dfcceb0fb72b340d8b88b2b188d4cac7e8a9da0ee03a031fd9b47eec4824a4
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: SB-AGENDA-REDUCED-WORK-ENTRY
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:f8285714c683e8641cfb591a597be2d3127dd2beecc12b52ffc5a6ac32b1b0d5
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: SB-CALENDAR-DISCONNECT
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:08ccad7fc87478aee53ebac67db39444dd69f4badb02aff22d6b89e14f8b8e06
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: SB-CALENDAR-PRIVACY-BACKFILL
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:9a7a826021c7cc0245fe16d43469482b590ecfbf15eaf61d13accce8a39bcd92
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: SB-TELEGRAM-DAY-WITH-CALENDARS
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:a041f78434b5658e7caadade4efe0c804381975888e60236498d704eae574e98
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: SB-WEB-CONFIRM-DISCONNECT
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:538194d0e6a28b3756af7560f8ed6ed72894fba8c75be6989ea7d0f38cfded60
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: SB-WEB-REQUEST-DISCONNECT
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:e0850b11d01addfc8ff54d1986ecd5fba67f721608a5f0bd909c1b5ebe63a00b
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: TERM-AGENDA
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:33774c64622b00c9f63f756eb629bc119e67acc557bbc446555a6111cf790976
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: TERM-EXTERNAL-CALENDAR-CONNECTION
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:71fd7f91ddaeb838b698bee045adaad8e95f3790cd3637633ab0fb9ff4af6671
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: TERM-EXTERNAL-CALENDAR-SYNC
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:a3d9b8e095f0b364908432a848de286a36b92d06f1188d33d37aa353fcb9cfb4
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: TERM-HOUSEHOLD-TIMELINE
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:36a5f8f4457d08ce2acd207c69aaba66f247b8fa7b1084d8330850d8af3b0331
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: TERM-SYNC-HORIZON
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:d5e8c5b396642312a552935a31f6134a752040f75fb821ceb329e545f6aac81f
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: UC-AGENDA-INSPECT-ENTRY
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:1382edcab705450a9a4104df8558ec9c3cfcc2203ec956e10c122f6b9953d547
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: UC-AGENDA-VIEW-MEMBER-AGENDA
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: UC-CALENDAR-DISCONNECT-EXTERNAL-CALENDAR
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:3a3e5fa7533474185fbda7d556bb496ff71feb16302a5e219ff587eba5a386bc
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: UC-CALENDAR-SYNC-EXTERNAL-CALENDAR
    cause: TERM-EXTERNAL-CALENDAR-ENTRY
    relationship: uses-terms
    digest: sha256:f746aca62b90d3d0aae89897c14887090dc6c05b5e944f4c03de96d17fa0c2f1
    cause-digest: sha256:0533552574ab97a6c8bf5473ce9b482a9bf644300224b8bfd0bde079d78a4097
    reason: "The meaning stays. The usage says in which time zone the entry is shown."
  - id: FR-TELEGRAM-HOUSEHOLD-ACTIONS
    cause: SB-FAMILY-ACTION-OVERLAP
    relationship: verification[].scenario-ref
    digest: sha256:0309ce7bcc8e77918ca0b5b799eb6ea730468c6331251842f480c65d03eef0b2
    cause-digest: sha256:a18357efdd31fab161b686d037703e3a9ce977a1631bde36cc9a4dc3b01c5ef0
    reason: "Only a sentence about the earlier code goes away. The example stays."
---

## Problem

The product does three things that the model does not say, or says wrongly. The bot answers /help in the family group. Connected calendar entries appear at the time of the household. A Plan that overlaps another is created when the member confirms it, but its example says that the code refuses it.

## Intended Product Outcome

The model describes these three behaviours as they work. Nothing changes for the family.

## Rationale

The owner approved the three corrections on 31 December 2026. A behaviour that the model does not describe has no test that protects it as intended.

## Affected Product Areas

Telegram, Agenda and Calendar.

## Open Questions

None.

## Product Acceptance

- The help of the bot and the hour of a connected entry each have an example with a test that cites it.
- The example of the overlap no longer says that the code refuses the Plan.

## Out of Scope

New words in the help, and what happens in a household that has not confirmed its time zone.
