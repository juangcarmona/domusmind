---
id: BC-CHATS
type: bounded-context
title: "Family conversation (Chats)"
status: active
---

## Responsibility

Chats owns the family conversation with DomusMind in the paired Telegram group: requests, offers to change something, answers and authorized publications. It also owns the archive of earlier web conversations.

## Language

A **request** starts with a real mention of the paired bot. A **family action offer** is one exact change shown to the member who asked for it. The **family action policy** is a manager's consent to named kinds of change. The **current list** is the shopping list a member last used; it is a hint and grants nothing.

Telegram has its own integration identity, explicit bot mention, group-visible answer, job authorization and delivery outcome. A web thread has a household and participants; retained assistant responses keep their provider attribution.

## Boundaries

- Chats owns the offer and the member's decision. The area that owns the record validates, applies and keeps the change.
- The only external conversation is one manager-paired private Telegram family group per household. Ordinary conversation is discarded before storage, household reads or inference.
- Every human recipient must be individually bound through authenticated household access and currently authorized in that household. The bot is a separate integration identity, never an invented Member. Sender access, integration read scope and whole-audience disclosure are checked separately. An uncertain roster or changed destination pauses replies, actions and publications.
- A person confirms only their own request. Publications never change household records.
- Telegram retains no DomusMind conversation history. Transient content, offers, current-list hints, delivery metadata and security audits follow QR-TELEGRAM-PRIVACY; timing and delivery follow BR-TELEGRAM-JOB-POLICY and BR-TELEGRAM-DELIVERY.
- Web threads and their messages belong to one household and stay readable by their participants. The archive accepts no new messages or assistant requests.
- Chats does not replace general-purpose messaging services.

## External Relationships

- Household and Members supplies household membership and identity.
- Lists and Calendar apply the changes members confirm, under their own rules.
- Other household contexts provide information the group may read, subject to the member's access and the whole audience.
- Specialist agents interpret requests and compose answers from the information Chats admits. They hold no household authority.
- The configured Assistant Provider Target route supplies language capabilities and receives only authorized context.
