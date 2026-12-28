---
id: BR-DOCUMENT-FILE-CHANGES-CONFIRMED
type: business-rule
title: "The bot changes files only when asked, and after a yes"
status: draft
applies-to:
  - BC-HOUSEHOLD-DOCUMENTS
uses-terms:
  - TERM-HOUSEHOLD-FILES
  - TERM-FAMILY-ACTION-OFFER
---

## Rule

- A member may ask the bot to move, rename or delete files. The bot shows what will change and waits for that member's confirmation (BR-FAMILY-ACTION-CONFIRMATION).
- The member MUST have permission to make that change in DomusMind. The bot adds no permission.
- If a move changes who can open a file, the bot says so before the confirmation.
- A deleted file goes to the bin. The bot MUST NOT empty the bin.
- Agents may propose putting files in order. They MUST NOT do it on their own.

## Rationale

Files are hard to replace. Tidying them is useful, and a silent mistake is not.

## Examples

- "Put the three invoices from today in Invoices/2026". The bot lists the three files and Juan says yes.
- Juanito asks to delete a contract that he can only read. The bot says that he cannot.

## Exceptions

None.
