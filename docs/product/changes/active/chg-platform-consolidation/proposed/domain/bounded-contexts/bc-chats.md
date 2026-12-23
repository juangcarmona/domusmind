---
id: BC-CHATS
type: bounded-context
title: "Conversations with DomusMind (Chats)"
status: active
---

## Responsibility

Chats owns conversations with DomusMind and its agents. The family conversation takes place in the paired Telegram group. Private conversations take place in the web app. Both use the same rules for answers and changes, unless an accepted rule limits something to one of them. Chats also owns authorized publications to the group.

## Language

In the group, a **request** starts with a real mention of the paired bot. In a private conversation, every message is addressed to the agents. A small reversible change is applied at once with **Undo**; any other change becomes a **family action offer** that the member confirms. The **family action policy** is a manager's consent to named kinds of change in the group. The **current list** is the shopping list a member last used; it is a hint and grants nothing.

Telegram has its own integration identity, explicit bot mention, group-visible answer, job authorization and delivery outcome.

## Boundaries

- Chats owns the request, the offer and the member's decision. The area that owns the record validates, applies and keeps the change.
- A private conversation belongs to one member. The agents use only what that member may access. Its content never reaches the group or another conversation. Nobody else can read it, except that household managers can read a child's conversations and the child is told.
- The only external conversation is one manager-paired private Telegram family group per household. Ordinary conversation there is discarded before storage, household reads or inference.
- Every human recipient in the group must be individually bound through authenticated household access and currently authorized in that household. The bot is a separate integration identity, never an invented Member. Sender access, integration read scope and whole-audience disclosure are checked separately. An uncertain roster or changed destination pauses replies, actions and publications.
- A person decides only their own request. Publications never change household records.
- Telegram retains no DomusMind conversation history. Transient content, offers, current-list hints, delivery metadata and security audits follow QR-TELEGRAM-PRIVACY; timing and delivery follow BR-TELEGRAM-JOB-POLICY and BR-TELEGRAM-DELIVERY.
- Chats is not messaging between people or personal note-taking.

## External Relationships

- Household and Members supplies household membership and identity.
- Lists and Calendar apply the changes members ask for, under their own rules.
- Other household contexts provide information, subject to the member's access and, in the group, to the whole audience.
- Specialist agents interpret requests and compose answers from the information Chats admits. They hold no household authority.
- The configured Assistant Provider Target route supplies language capabilities and receives only authorized context.
