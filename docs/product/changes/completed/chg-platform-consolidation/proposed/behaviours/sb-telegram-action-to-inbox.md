---
id: SB-TELEGRAM-ACTION-TO-INBOX
type: structured-behaviour
title: "A Telegram change request requires authenticated Inbox capture and approval"
status: deprecated
illustrates:
  - UC-TELEGRAM-ASK
  - BR-INBOX-REVIEW-AND-EXECUTION
given:
  - A bound authorized person is in the paired group with a current verified audience
when: The person explicitly mentions the paired bot and asks to add a household Plan
then:
  - The response directs the person to capture the request through authenticated Inbox
  - No Telegram message body is automatically copied into Inbox and no proposal is automatically staged
  - No Plan or other household record is changed
  - The normal Inbox proposal review and explicit approval remain necessary before the owning area can act
uses-terms:
  - TERM-INBOX-PROPOSAL
  - TERM-TELEGRAM-GROUP-ANSWER
---
## Intent

**Deprecated.** The member decides in the same chat. SB-FAMILY-SHOPPING-IMMEDIATE and SB-FAMILY-ACTION-OVERLAP show the replacement.

The first external read/publication slice does not add a hidden action executor or conversation archive.

## Boundaries

Existing web Chats can still stage supported proposals under its own rules. A Telegram acknowledgement or schedule grant is never approval of a household action.
