---
id: BC-INBOX
type: bounded-context
title: Inbox
status: active
provenance:
  source: "GitHub issue #17; proposed scope for CHG-INBOX-ASSISTED-CAPTURE"
  confidence: high
  recovered-from: documentation
---

## Responsibility

Inbox owns the retained archive of captured household notes, the proposals made from them and the decisions members recorded.

## Language

- An **Inbox item** is a household note that was captured for interpretation and review.
- A **Proposal** is one suggested action derived from an Inbox item. It remains separate from any Plan, Task or List Item it created or updated.

## Boundaries

- Inbox keeps the original text, the proposal, its recorded decision and the link to its result. It does not own Plans, Tasks, reminders, timeline notes or List Items.
- The archive accepts no new note, interpretation or approval. A proposal still pending when the archive closes stays pending and cannot execute.
- New requests use the family conversation or the owning area. They do not pass through Inbox.

## External Relationships

- Family supplies household membership and authorization.
- Calendar, Tasks and Lists own the records that earlier approved proposals created.
