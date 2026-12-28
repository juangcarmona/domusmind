---
id: BR-DOCUMENT-SAVE-FROM-GROUP
type: business-rule
title: "A file sent to a conversation is saved only when a member decides"
status: draft
applies-to:
  - BC-HOUSEHOLD-DOCUMENTS
uses-terms:
  - TERM-HOUSEHOLD-FILES
  - TERM-TELEGRAM-CONVERSATION
---

## Rule

- When a linked member sends or forwards a file, the bot may ask them whether to save it. Until they decide, in the caption or by answering, the file MUST NOT be downloaded, saved or read.
- The bot does not ask about photos. A photo is saved only when a member asks for it, for example "save this" in the caption or "save this last photo" afterwards. Then the bot saves the photo they reply to, or the last one sent in that conversation, and says which. To do this DomusMind remembers only which message had the last photo, not the photo.
- A saved file becomes a normal file in the configured family storage. The bot chooses the folder and says which.
- By default the file is for the people in that conversation. The bot uses a known folder that is shared with them and with nobody else, or a known private folder of the sender when they ask for that. If there is none, it asks the sender where to put it.
- The identity and access of whoever decides are checked before the file is requested and again before it is saved.
- Repeating the message or the answer saves one file. A file with the same name is not overwritten.
- The reply in a group does not reveal the name or content of a file that was saved in private.

## Rationale

People also share things in the group that nobody needs to keep. Saving should take one answer, without choosing folders.

## Examples

- Ana sends the boiler invoice and writes "save this". The bot answers "Saved in Home/Invoices".
- Juan forwards a payslip by mistake and ignores the question. Nothing is saved.
- Juanito sends a photo of a school letter. Ana writes "@bot save this last photo". The bot saves it and says where.

## Exceptions

Only the sender decides about a file. For a photo, any member of the conversation may ask, because everybody there has already seen it.
