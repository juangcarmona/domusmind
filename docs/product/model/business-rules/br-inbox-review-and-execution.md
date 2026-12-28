---
id: BR-INBOX-REVIEW-AND-EXECUTION
type: business-rule
title: Inbox proposals require an explicit decision
status: deprecated
uses-terms:
  - TERM-INBOX-ITEM
  - TERM-INBOX-PROPOSAL
---

## Rule

**Deprecated.** Inbox is retired. Members ask in the family group or in Chats, and BR-FAMILY-ACTION-CONFIRMATION governs changes.

- Capturing or interpreting an Inbox item MUST NOT create or change a Plan, Task, List Item, or other household record.
- Each proposal MUST be reviewed and explicitly approved by an authorized household member before its corresponding area behavior is invoked.
- Rejected proposals MUST NOT invoke an area command. Unreviewed proposals MUST remain unapplied.
- Each proposal represents one action and is approved or rejected independently from other proposals for the same Inbox item.
- An approved proposal MUST still pass the owning area's authorization and validation rules, including List privacy and write permissions.
- The original note remains distinguishable from interpreted fields and from any record created by an approved proposal.
- An assistant action request from a private Chat MUST NOT be copied into the household Inbox.

- If an approved area action fails without applying its household change, the proposal MUST return to Pending, retain its details and show the failure reason. The member MUST be able to correct it and explicitly approve it again.
- Failed proposals MUST NOT retry automatically. A proposal that is already Applied MUST NOT execute its action again.

## Rationale

Members need faster capture while remaining responsible for decisions that change the shared household system (issue #17; CON-PRODUCT-NO-MAGIC-AUTOMATION).

## Examples

- A note suggests a Plan and a Task; neither exists until the member approves its proposal.
- The member rejects one proposal and approves another; only the approved action is passed to its owning area.
- An assistant stages a requested List Item in Inbox; Lists receives it only after the member approves it.

## Exceptions

None recorded.
