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

- A member may learn something from a document only if the current DomusMind permissions allow them to open it and the original file is available.
- In a conversation with several people, a document can be used only if **every** person there may learn from it. Otherwise the answer does not reveal that the document exists.
- Files in a member's personal folders answer only to that member in private, unless they share them.
- Household managers may also learn from a child's files, and the child is told (BR-CHILD-INFORMATION-OPEN-TO-MANAGERS). They do not need the child's permission or the child to share the file. This also applies in a conversation where only managers are present.
- A notice in the family group may give the subject and the date of a paper in a family folder that only some members can open (BR-DOCUMENT-DATES-PROPOSED). It gives nothing else from the paper. Questions about it still follow the rules above.
- The managers' access to a child's files and this notice are the only two exceptions to the first two rules.
- If DomusMind cannot confirm who can open a file, it does not use it.

## Rationale

Two places to decide who sees a file would sooner or later disagree. The owner chose one.

## Examples

- Juan shares a folder only with Ana. They ask about it in their own conversation. In the family group the bot says that it found nothing.
- Juan stops sharing a contract with Juanito. The next question from Juanito finds nothing in it.
- The car insurance is in a family folder that only Juan and Ana can open. Owl tells the family group that it expires on 3 March. When Juanito asks in the group how much it costs, the bot says that it found nothing.

## Exceptions

None.
