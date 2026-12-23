---
id: BR-DOCUMENT-WHO-MAY-ASK
type: business-rule
title: "A document answers only to the people who can open its file"
status: draft
applies-to:
  - BC-HOUSEHOLD-DOCUMENTS
uses-terms:
  - TERM-DOCUMENT
  - TERM-KNOWN-FOLDER
---

## Rule

- A member may learn something from a document only if they can open its file in Nextcloud at that moment. Sharing is changed only in Nextcloud, and DomusMind follows it.
- In a conversation with several people, a document can be used only if **every** person there may learn from it. Otherwise the answer does not reveal that the document exists.
- Files in a member's personal folders answer only to that member in private, unless they share them.
- Household managers may also learn from a child's files, and the child is told (BR-CHILD-INFORMATION-OPEN-TO-MANAGERS). They do not need the child's permission or the child to share the file. This is the only exception to the first rule, and it also applies in a conversation where only managers are present.
- If DomusMind cannot confirm who can open a file, it does not use it.

## Rationale

Two places to decide who sees a file would sooner or later disagree. The owner chose one.

## Examples

- Juan shares a folder only with Ana. They ask about it in their own conversation. In the family group the bot says that it found nothing.
- Juan stops sharing a contract with Juanito. The next question from Juanito finds nothing in it.

## Exceptions

None.
