---
id: CHG-AGENDA-ANSWERS
type: product-change
title: "Complete and helpful answers about the Agenda"
status: applied
base-revision: d7ec6d5680156547d365e8f0f923e78455f589b5
operations:
  add:
    - BR-AGENDA-ANSWER
    - SB-AGENDA-ANSWER-LOOKS-AHEAD
    - SB-AGENDA-EXTERNAL-SHOWN-AS-BUSY
  modify:
    - BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY
    - BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
    - BR-TELEGRAM-CLOSED-AUDIENCE
    - BR-TELEGRAM-CONVERSATIONS
    - FR-TELEGRAM-REPLY
    - JRN-ASK-THE-AGENTS-IN-PRIVATE
    - SB-CHAT-PRIVATE-STAYS-PRIVATE
    - SB-TELEGRAM-GROUP-READ
    - UC-TELEGRAM-ASK
    - UC-TELEGRAM-CONFIGURE-JOB
  remove: []
unaffected:
  - id: BC-CALENDAR
    cause: BR-AGENDA-ANSWER
    relationship: applies-to
    digest: sha256:a365941e30ed9ca7e5a897db9bfbf057484fb0f87caa0c7a2dc4fdb1275c771f
    cause-digest: sha256:7e9128888cbcd196f7d50716110d78ab7e083d38a2afa12d97f73ea88ecb8afb
    reason: "Calendar still owns the entries and is only read."
  - id: BC-CHATS
    cause: BR-AGENDA-ANSWER
    relationship: applies-to
    digest: sha256:ced7850c9ed41092e605a7efdd01e1bcc7b099f499abc19aac48ba4e8833926b
    cause-digest: sha256:7e9128888cbcd196f7d50716110d78ab7e083d38a2afa12d97f73ea88ecb8afb
    reason: "Chats already owns answers. The rules now say what an Agenda answer contains and when a member lets others read their own calendar."
  - id: BC-FAMILY
    cause: BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
    relationship: applies-to
    digest: sha256:1b48c9a4b2eba0dfb34314f7afbe1b5801e4f8c41e0ab5a586a9e7da57f7ee4f
    cause-digest: sha256:f0b0e30f7fb63e204a96bdca7991c15aa95e75554badd197503c4e654777ca0e
    reason: "Managers read the same as before. The added sentence only says how the family group sees a child's external calendar."
  - id: BC-CHATS
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: applies-to
    digest: sha256:ced7850c9ed41092e605a7efdd01e1bcc7b099f499abc19aac48ba4e8833926b
    cause-digest: sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56
    reason: "The checks on who is present do not change. The new exception covers only what a member asks about their own day."
  - id: BC-CHATS
    cause: BR-TELEGRAM-CONVERSATIONS
    relationship: applies-to
    digest: sha256:ced7850c9ed41092e605a7efdd01e1bcc7b099f499abc19aac48ba4e8833926b
    cause-digest: sha256:7801a866fa21c8fd98479c09746675700536a3c7dc76dd7dee071e4555b62cbf
    reason: "Conversations stay separate. The added sentence only names what a member shares by asking about their own day there."
  - id: QR-ASSISTANT-PROVIDER-PRIVACY
    cause: UC-TELEGRAM-ASK
    relationship: applies-to
    digest: sha256:53c54e57872a7a64589fc061ad86f73f462ff8e234652657ed0b76d068c86b1d
    cause-digest: sha256:02ad0b8308ee6417bebdfc7414587e6cc84f58dff754e0b831525abb0216105a
    reason: "Only the way an Agenda question is answered changes. Who may ask, what is kept and how it is sent stay the same."
  - id: QR-FAMILY-REQUEST-RELIABILITY
    cause: UC-TELEGRAM-ASK
    relationship: applies-to
    digest: sha256:8ba67fa29bb0708cd466f62f5a097462e3a1620566fcaf424f8f989eacbc6ab4
    cause-digest: sha256:02ad0b8308ee6417bebdfc7414587e6cc84f58dff754e0b831525abb0216105a
    reason: "Only the way an Agenda question is answered changes. Who may ask, what is kept and how it is sent stay the same."
  - id: QR-TELEGRAM-PRIVACY
    cause: UC-TELEGRAM-ASK
    relationship: applies-to
    digest: sha256:d7255dbf9bc7be54e4a30cebb935eb7c0b8176afefb905d00d9dc55c7e20e944
    cause-digest: sha256:02ad0b8308ee6417bebdfc7414587e6cc84f58dff754e0b831525abb0216105a
    reason: "Only the way an Agenda question is answered changes. Who may ask, what is kept and how it is sent stay the same."
  - id: QR-TELEGRAM-PRIVACY
    cause: UC-TELEGRAM-CONFIGURE-JOB
    relationship: applies-to
    digest: sha256:d7255dbf9bc7be54e4a30cebb935eb7c0b8176afefb905d00d9dc55c7e20e944
    cause-digest: sha256:ae7a7a6a0a869c234d6271513061d652bb01584304e5f3867727f864a6a36ef5
    reason: "Only the wording about personal calendars is separated from the day reply. The scheduled summary keeps its content and its controls."
  - id: FR-AGENDA-HOUSEHOLD-TIMELINE
    cause: BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY
    relationship: derived-from
    digest: sha256:59ee527f3c3b47e2d6e747ad3374de5794d21c2b28897ff86548ccc936638df3
    cause-digest: sha256:f45237508127685379abacc2303644e2f780e194195de9d2e83b3d7b4b509c67
    reason: "The web rule keeps its wording and meaning. Only answers from the bot and the agents change."
  - id: FR-AGENDA-MEMBER-AGENDA
    cause: BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY
    relationship: derived-from
    digest: sha256:328356fe526ea42592dbe73abaf794a0e32b7764d771baffe1ce7bfd2ac462db
    cause-digest: sha256:f45237508127685379abacc2303644e2f780e194195de9d2e83b3d7b4b509c67
    reason: "The web rule keeps its wording and meaning. Only answers from the bot and the agents change."
  - id: FR-TELEGRAM-PAIRING
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: derived-from
    digest: sha256:05f59ee070641d886da38399e14adb41e5b108ab5788f9725e63207b8e552a56
    cause-digest: sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56
    reason: "The checks on who is present do not change. The new exception covers only what a member asks about their own day."
  - id: FR-TELEGRAM-RESUME-AFTER-OUTAGE
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: derived-from
    digest: sha256:76628546d6bd284cc189ec2edb5462f762b4852c3c973ec10d19b2fefc7096f6
    cause-digest: sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56
    reason: "The checks on who is present do not change. The new exception covers only what a member asks about their own day."
  - id: FR-TELEGRAM-CONVERSATIONS
    cause: BR-TELEGRAM-CONVERSATIONS
    relationship: derived-from
    digest: sha256:951711429dea5e19ae334836c24c0bace8a36a4e985f309a2d194e1dfc021f05
    cause-digest: sha256:7801a866fa21c8fd98479c09746675700536a3c7dc76dd7dee071e4555b62cbf
    reason: "Conversations stay separate. The added sentence only names what a member shares by asking about their own day there."
  - id: FR-TELEGRAM-RESUME-AFTER-OUTAGE
    cause: UC-TELEGRAM-ASK
    relationship: derived-from
    digest: sha256:76628546d6bd284cc189ec2edb5462f762b4852c3c973ec10d19b2fefc7096f6
    cause-digest: sha256:02ad0b8308ee6417bebdfc7414587e6cc84f58dff754e0b831525abb0216105a
    reason: "Only the way an Agenda question is answered changes. Who may ask, what is kept and how it is sent stay the same."
  - id: FR-TELEGRAM-PUBLICATION
    cause: UC-TELEGRAM-CONFIGURE-JOB
    relationship: derived-from
    digest: sha256:d89273880eade987c12a5f2c08bde042de09c5c1b6a08ab9bf89f199a79af353
    cause-digest: sha256:ae7a7a6a0a869c234d6271513061d652bb01584304e5f3867727f864a6a36ef5
    reason: "Only the wording about personal calendars is separated from the day reply. The scheduled summary keeps its content and its controls."
  - id: UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
    cause: BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY
    relationship: governed-by
    digest: sha256:06da1c10928a2e14a7b2ace4e421c5d68123aa381fe516d913f405bbf4a88893
    cause-digest: sha256:f45237508127685379abacc2303644e2f780e194195de9d2e83b3d7b4b509c67
    reason: "The web rule keeps its wording and meaning. Only answers from the bot and the agents change."
  - id: UC-AGENDA-VIEW-MEMBER-AGENDA
    cause: BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY
    relationship: governed-by
    digest: sha256:f78dde4ce1b2758c6d786113e7b59d2df971ad8fbf2d36afa7d57009987b2a9b
    cause-digest: sha256:f45237508127685379abacc2303644e2f780e194195de9d2e83b3d7b4b509c67
    reason: "The web rule keeps its wording and meaning. Only answers from the bot and the agents change."
  - id: UC-AGENDA-VIEW-MEMBER-AGENDA
    cause: BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
    relationship: governed-by
    digest: sha256:f78dde4ce1b2758c6d786113e7b59d2df971ad8fbf2d36afa7d57009987b2a9b
    cause-digest: sha256:f0b0e30f7fb63e204a96bdca7991c15aa95e75554badd197503c4e654777ca0e
    reason: "Managers read the same as before. The added sentence only says how the family group sees a child's external calendar."
  - id: UC-LISTS-MAKE-LIST-PRIVATE
    cause: BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
    relationship: governed-by
    digest: sha256:ac71fb9e5bdf4e64c753b3e4e4b59cc3fd39741a71b36e75f58e944c6581c4f3
    cause-digest: sha256:f0b0e30f7fb63e204a96bdca7991c15aa95e75554badd197503c4e654777ca0e
    reason: "Managers read the same as before. The added sentence only says how the family group sees a child's external calendar."
  - id: UC-TELEGRAM-GIVE-NOTICE
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:73319e74bc7ed297d3c7dd38065cb7e9e1a034818ffedc6379f0b6172fe206b8
    cause-digest: sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56
    reason: "The checks on who is present do not change. The new exception covers only what a member asks about their own day."
  - id: UC-TELEGRAM-PAIR-GROUP
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:f29eb45573b5c0fd83c006284d482defe98ecb32a6ad6e1002155e441d7adced
    cause-digest: sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56
    reason: "The checks on who is present do not change. The new exception covers only what a member asks about their own day."
  - id: UC-TELEGRAM-PUBLISH
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:8937347148a9c1316e58b96c86786597e2e40d17c59ee162b0ff4b0de86f1926
    cause-digest: sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56
    reason: "The checks on who is present do not change. The new exception covers only what a member asks about their own day."
  - id: UC-TELEGRAM-REMIND
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:25f1dd0876dd8332bce86fec71d1e41292b3f0b403d81afc57b1d5ce267dcd78
    cause-digest: sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56
    reason: "The checks on who is present do not change. The new exception covers only what a member asks about their own day."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: governed-by
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56
    reason: "The checks on who is present do not change. The new exception covers only what a member asks about their own day."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: BR-TELEGRAM-CONVERSATIONS
    relationship: governed-by
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:7801a866fa21c8fd98479c09746675700536a3c7dc76dd7dee071e4555b62cbf
    reason: "Conversations stay separate. The added sentence only names what a member shares by asking about their own day there."
  - id: UC-TELEGRAM-START-CONVERSATION
    cause: BR-TELEGRAM-CONVERSATIONS
    relationship: governed-by
    digest: sha256:0b25e16abbd9815b29eb0dc17951787f3158fab8284420872be13861cf9ef040
    cause-digest: sha256:7801a866fa21c8fd98479c09746675700536a3c7dc76dd7dee071e4555b62cbf
    reason: "Conversations stay separate. The added sentence only names what a member shares by asking about their own day there."
  - id: SB-AGENDA-HOUSEHOLD-EXCLUDES-EXTERNAL
    cause: BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY
    relationship: illustrates
    digest: sha256:7783dc44b8b6ab700b8fb8b48ee763fe3e9b904ff78b9b37b7169da7ebad11a5
    cause-digest: sha256:f45237508127685379abacc2303644e2f780e194195de9d2e83b3d7b4b509c67
    reason: "The web rule keeps its wording and meaning. Only answers from the bot and the agents change."
  - id: SB-TELEGRAM-CHANGED-AUDIENCE-STAYS-PAUSED
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: illustrates
    digest: sha256:7e2af18072243362657dab7b8046e6ee8153cf5f8ab4cd97bf5c45f40a61d056
    cause-digest: sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56
    reason: "The checks on who is present do not change. The new exception covers only what a member asks about their own day."
  - id: SB-TELEGRAM-OUTSIDER-PAUSE
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: illustrates
    digest: sha256:eec2c3d5f5eb9f2d1ff06e37075d24128733fd55a73a7abbf21c0b01e53eaf17
    cause-digest: sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56
    reason: "The checks on who is present do not change. The new exception covers only what a member asks about their own day."
  - id: SB-TELEGRAM-RESUMES-AFTER-OUTAGE
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: illustrates
    digest: sha256:0c951878c24ff49fc5731bb315e1f1be32c531cf0911fa1997ed3a7677fcc853
    cause-digest: sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56
    reason: "The checks on who is present do not change. The new exception covers only what a member asks about their own day."
  - id: SB-CONVERSATION-STAYS-APART
    cause: BR-TELEGRAM-CONVERSATIONS
    relationship: illustrates
    digest: sha256:2a3c1cede449c53f7e60b83b1eb11d2423395fbb47c5daf627d8df772f45b0f1
    cause-digest: sha256:7801a866fa21c8fd98479c09746675700536a3c7dc76dd7dee071e4555b62cbf
    reason: "Conversations stay separate. The added sentence only names what a member shares by asking about their own day there."
  - id: SB-AGENT-LOOKS-BACK
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:c512a364afa29de4c00bae8498db91d88352ac0b841a1b5bc5435d16f3170f93
    cause-digest: sha256:02ad0b8308ee6417bebdfc7414587e6cc84f58dff754e0b831525abb0216105a
    reason: "Only the way an Agenda question is answered changes. Who may ask, what is kept and how it is sent stay the same."
  - id: SB-TELEGRAM-ACTION-TO-INBOX
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:0e597f4ff74f248446f30da58e00fedb23b5ee573c6b1ccf6e367b2464a148b8
    cause-digest: sha256:02ad0b8308ee6417bebdfc7414587e6cc84f58dff754e0b831525abb0216105a
    reason: "Only the way an Agenda question is answered changes. Who may ask, what is kept and how it is sent stay the same."
  - id: SB-TELEGRAM-CHANGED-AUDIENCE-STAYS-PAUSED
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:7e2af18072243362657dab7b8046e6ee8153cf5f8ab4cd97bf5c45f40a61d056
    cause-digest: sha256:02ad0b8308ee6417bebdfc7414587e6cc84f58dff754e0b831525abb0216105a
    reason: "Only the way an Agenda question is answered changes. Who may ask, what is kept and how it is sent stay the same."
  - id: SB-TELEGRAM-ORDINARY-MESSAGE
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:9d1541cecda8115f30022ac911281e6b00b12c4cee8422fed4248dca937ad20c
    cause-digest: sha256:02ad0b8308ee6417bebdfc7414587e6cc84f58dff754e0b831525abb0216105a
    reason: "Only the way an Agenda question is answered changes. Who may ask, what is kept and how it is sent stay the same."
  - id: SB-TELEGRAM-RESUMES-AFTER-OUTAGE
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:0c951878c24ff49fc5731bb315e1f1be32c531cf0911fa1997ed3a7677fcc853
    cause-digest: sha256:02ad0b8308ee6417bebdfc7414587e6cc84f58dff754e0b831525abb0216105a
    reason: "Only the way an Agenda question is answered changes. Who may ask, what is kept and how it is sent stay the same."
  - id: JRN-FAMILY-SHOP-FROM-THE-GROUP
    cause: UC-TELEGRAM-ASK
    relationship: steps[].use-case
    digest: sha256:a91b2146c9285db65918b221477d36fc2e8f4a7942e83d47e1539c87c305ae60
    cause-digest: sha256:02ad0b8308ee6417bebdfc7414587e6cc84f58dff754e0b831525abb0216105a
    reason: "Only the way an Agenda question is answered changes. Who may ask, what is kept and how it is sent stay the same."
  - id: LC-FAMILY-ACTION-OFFER
    cause: BR-TELEGRAM-CLOSED-AUDIENCE
    relationship: transitions[].governed-by
    digest: sha256:68db3c3d98f1630d491762b711b99bf2c3dd45b9c4d93af7b56c0b3531a2eebd
    cause-digest: sha256:5daf9ea101abd58d1321441d89296d1d05a7122f90a7158c7ce1e79a806c4f56
    reason: "The checks on who is present do not change. The new exception covers only what a member asks about their own day."
  - id: FR-CHAT-ASK-ASSISTANT
    cause: SB-CHAT-PRIVATE-STAYS-PRIVATE
    relationship: verification[].scenario-ref
    digest: sha256:c0a94014f048d978247e6d8b41231f4aab93eebb57ef772533ea342a637c1a27
    cause-digest: sha256:455e22f402ff06d21ebb878dc734bb49759c030e4d4bdd55266da3b47f693318
    reason: "The private conversation still stays private. The example now allows busy time in the group."
---

## Problem

The bot answers about the day with a fixed list. It says nothing about tomorrow morning or the weekend, and it leaves out the calendars that hold much of an adult's day. The accepted definition forbids including them.

## Intended Product Outcome

A member who asks about the day gets everything that is on, told in the way that helps most, with what matters in the next days. Their own calendars are part of their day, and the family knows when they are busy.

## Rationale

A family asks "what is on today" to organise itself, not to read a table. The answer is useful when nothing is missing and when it warns in time.

## Owner Decisions

Taken on 23 December 2026.

| Decision | Answer |
| --- | --- |
| D26: order and form of an Agenda answer | No fixed order. By time, by person or as an account of the day, as the agent sees fit. The data must be complete |
| D26: a question without a day | Today, plus a recommendation when something in the next two or three days, or at the weekend, matters |
| D27: a member's own calendars | "Qué tengo hoy" includes all their connected Outlook calendars, one or many, also in the family group |
| D27: somebody else's calendars, or a question about the whole household | Only that the person is busy, and when |

These replace two earlier rules: personal calendars never reached the family group, and the day reply had the same scope as the scheduled summary.

## Affected Product Areas

- **Chats:** how questions about the Agenda are answered, in Telegram and in Chats.
- **Calendar:** who learns what from an imported calendar entry.

## Open Questions

- **Scheduled daily summary:** this draft keeps personal calendars out of it, as today. The owner may want busy times there too.
- **A member who does not want their busy times shown:** the draft has no setting for it. A calendar that is not selected for import never appears.
- **Entries marked free, tentative or private in Outlook:** the import does not keep these marks, so all of them would count as busy. Keeping the free mark needs more work.
- **Titles in the look ahead:** when a member asks about their own day in the group, the draft shows titles for that day only. Their own later entries are mentioned without a title.
- **Notice to the family:** whether members are told before their busy times start to appear. The draft does not require it.

## Product Acceptance

- In twenty questions over days with known content, no entry is missing, wrong or invented.
- With the agents stopped, the same day arrives complete as a plain list.
- Juan asks about his day and sees both of his calendars. Anyone asks about the household, Juan included, and sees only when he is busy.
- The look ahead never appears as if it were today.
- A calendar that could not be read is named in the answer.

## Out of Scope

The web Agenda views, the calendar connection, private lists, the scheduled daily summary and who may read a child's information.

## Before Applying

The owner approved this change on 23 December 2026 with its open questions as they are. The delivered product does neither yet: it leaves personal calendars out and shows one fixed list.
