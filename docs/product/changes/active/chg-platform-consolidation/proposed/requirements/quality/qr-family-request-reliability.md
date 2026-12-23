---
id: QR-FAMILY-REQUEST-RELIABILITY
type: quality-requirement
title: "Everyday family requests are understood and answered promptly"
status: draft
quality-attribute: effectiveness
applies-to:
  - UC-TELEGRAM-ASK
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - UC-CHAT-ASK-ASSISTANT
verification:
  - scenario: "A reviewed set of everyday Spanish requests runs against the released product; each result is recorded as correct, clarified, refused or wrong."
  - scenario: "Response time is recorded separately for direct Agenda and list reads, for requests that need interpretation, and for the confirmation of a change."
uses-terms:
  - TERM-FAMILY-ACTION-OFFER
---

## Requirement

The product MUST understand everyday requests in the family's own language, including common spelling mistakes, and MUST ask when it is unsure. A wrong household change is worse than a clarification and is counted separately, even when it can be undone.

## Measurement

Record the share of correct, clarified, refused and wrong results on an owner-reviewed Spanish request set, and the median and 95th percentile time from message to answer. **Neither has been measured in the group, and no threshold is agreed.** The nearest baseline is the weekly Agenda API: 108 ms at the 95th percentile over 19 requests on 23 December 2026. CHG-PLATFORM-CONSOLIDATION proposes values for the owner to decide.
