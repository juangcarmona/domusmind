---
id: BR-INBOX-REVIEW-AND-EXECUTION
type: business-rule
title: "Retained Inbox proposals never act"
status: active
uses-terms:
  - TERM-INBOX-ITEM
  - TERM-INBOX-PROPOSAL
---

## Rule

- The archive MUST NOT accept a new note, interpretation, refinement, approval or rejection. New changes requested in conversation follow BR-FAMILY-ACTION-CONFIRMATION.
- A retained proposal MUST show whether it is pending, applied or rejected. A pending or rejected proposal MUST NOT execute. An applied proposal MUST NOT execute its action again.
- The original note remains distinguishable from interpreted fields and from any record that an approved proposal created.
- Only members with household access can read a retained note or proposal. Opening its result follows the owning area's rules, including List privacy.
- Content from a private conversation MUST NOT be copied into the archive.

## Rationale

The archive explains earlier decisions. It must not become a second way to act beside the family conversation.

## Examples

- A proposal for a Plan was never decided. The archive shows it as pending and offers no way to approve it.
- An applied proposal links to the List Item it created. Opening it again adds nothing.

## Exceptions

None.
