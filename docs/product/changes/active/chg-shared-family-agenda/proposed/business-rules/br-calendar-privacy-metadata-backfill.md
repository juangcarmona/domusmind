---
id: BR-CALENDAR-PRIVACY-METADATA-BACKFILL
type: business-rule
title: Recover missing provider privacy metadata without losing calendar data
status: active
uses-terms:
  - TERM-EXTERNAL-CALENDAR-FEED
  - TERM-EXTERNAL-CALENDAR-ENTRY
  - TERM-EXTERNAL-CALENDAR-SYNC
---

## Rule

When eligible stored entries lack provider privacy metadata, the product MUST make their selected calendar eligible for a bounded privacy-metadata recovery load even if its ordinary synchronization is otherwise fresh. Scheduled retries MUST follow the connection's existing refresh interval; a member may also request synchronization. The product MUST retain existing entries and the owner's sharing choices until successful reconciliation, MUST NOT write to the provider, and MUST report synchronization failures honestly.

## Rationale

An incremental provider sync can omit unchanged events, so the existing cursor alone cannot establish their privacy metadata. Recovery must not lose the family picture or repeatedly issue unbounded requests.

## Examples

- A selected Outlook calendar was synced recently but has entries imported before privacy metadata was stored. It is eligible for a bounded recovery load on the next scheduled evaluation or a member's manual sync.
- If that load fails, the existing entries and sharing choices remain retained; the applicable visibility policy still governs what each viewer sees.

## Exceptions

How entries are represented while provider privacy is unknown remains an open decision in CHG-SHARED-FAMILY-AGENDA. Calendars whose scheduled refresh is disabled are not silently enabled.
