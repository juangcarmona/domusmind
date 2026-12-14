---
id: BC-CHATS
type: bounded-context
title: Chats
status: active
---
## Responsibility

Chats owns household-member conversations and explicitly requested assistant responses in web threads, plus a bounded Telegram family-group channel for eligible invocations and separately authorized read-only publications. The assistant can answer authorized questions and stage supported action requests as Inbox proposals; it cannot invoke household domain commands.

## Language

Chats distinguishes a conversation thread, a member message, an assistant response and a proposed action. A thread has a household and participants; a web assistant response is generated only after a member invokes `@dm`. Telegram has its own integration identity, explicit bot mention, group-visible answer, job authorization and delivery outcome; it creates no web Chat history.

## Boundaries

- Threads and their messages belong to one household.
- Chats owns conversation history, not the household information discussed in a message.
- The web assistant answers only from information available to the invoking member.
- Supported action requests can become unreviewed Inbox proposals; household records change only after explicit Inbox approval.
- An action request in a private thread is not copied into the household Inbox. The member is directed to capture it there.
- Chats does not replace general-purpose messaging services. Its sole external-message exception is eligible transient text invocations in one manager-paired private Telegram family group per household. Ordinary conversation is discarded before storage, household reads or inference.
- Every Telegram human recipient must be individually bound through authenticated household access and currently authorized in that household. The bot is a separate integration identity, never an invented Member. Sender access, integration read scope and whole-audience disclosure authority are checked separately; uncertain roster or changed destination pauses replies and publications.
- Actual mentions anywhere in an original message may trigger an answer. Separately enabled, scoped jobs may publish without a contemporaneous mention; they never mutate household records. Telegram action requests direct people to authenticated Inbox capture and approval without automatic copying or proposal staging.
- Telegram retains no DomusMind conversation history. Transient content, minimal delivery metadata and security audits follow QR-TELEGRAM-PRIVACY; timing and delivery follow BR-TELEGRAM-JOB-POLICY and BR-TELEGRAM-DELIVERY.

## External Relationships

- Household and Members supplies household membership and identity.
- Other household contexts provide information the assistant may read, subject to the invoking member's access.
- Inbox owns captured action requests and proposals; it never applies them without the member's explicit decision.
- The configured Assistant Provider Target route supplies language and structured-proposal capabilities and receives only context the invoking member may access.
