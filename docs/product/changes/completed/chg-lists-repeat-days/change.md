---
id: CHG-LISTS-REPEAT-DAYS
type: product-change
title: Say on which days a repeated list item appears
status: applied
base-revision: 'ecf86960'
operations:
  add:
    - BR-LISTS-REPEAT-DAYS
    - SB-LISTS-REPEAT-MONTHLY
    - SB-LISTS-REPEAT-WITHOUT-DUE-DATE
    - SB-LISTS-REPEAT-SHORT-MONTH
    - SB-LISTS-REPEAT-YEARLY
  modify:
    - FR-LISTS-SET-ITEM-TIMING
    - UC-LISTS-SCHEDULE-ITEM
  remove: []
unaffected:
  - id: SB-LISTS-CLEAR-DUE-DATE-KEEPS-REPEAT
    cause: UC-LISTS-SCHEDULE-ITEM
    relationship: illustrates
    digest: sha256:2e7957683b02f0baf99f18ea48ad91eb4ae571fb3d7d7e695b698d8fb844db08
    cause-digest: sha256:5b2e3601d86578a482750ded8406f3b40f0df108251b785d75972f89a27028a9
    reason: "The example uses a weekly repeat, whose days do not change."
  - id: SB-LISTS-SET-DUE-DATE
    cause: UC-LISTS-SCHEDULE-ITEM
    relationship: illustrates
    digest: sha256:9004b57d0b5c5577d6a1378a626ab2ae38e81e5e89c5c42fda4e65e2b52e404e
    cause-digest: sha256:5b2e3601d86578a482750ded8406f3b40f0df108251b785d75972f89a27028a9
    reason: "The example has no repeat."
  - id: SB-LISTS-SET-REMINDER-ONLY
    cause: UC-LISTS-SCHEDULE-ITEM
    relationship: illustrates
    digest: sha256:db40c73557269f3b216d94170715d769cbfc6bb2a1cfccc4679a65a496d825ab
    cause-digest: sha256:5b2e3601d86578a482750ded8406f3b40f0df108251b785d75972f89a27028a9
    reason: "The example has no repeat."
  - id: SB-LISTS-SET-REPEAT-ONLY
    cause: UC-LISTS-SCHEDULE-ITEM
    relationship: illustrates
    digest: sha256:8d1cb8d55715a6d35a4d46352756355e8b5382ed26bcdb4e4b1c9ddde9d9fd74
    cause-digest: sha256:5b2e3601d86578a482750ded8406f3b40f0df108251b785d75972f89a27028a9
    reason: "A repeat alone is still enough to appear. The new rule says from which day and on which days."
---

## Problem

The definition lets a list item repeat every month or every year without a due date, and does not say on which day it falls. It does not say either what happens when a month is too short. In the running product such an item appears in the weekly Agenda every day (#616).

## Intended Product Outcome

A repeat starts on the due date, or on the day on which it was set. The item appears on that day of each month or on that date of each year, and on the last day of a month that is too short.

## Rationale

The owner approved both answers on 29 December 2026: the day on which the repeat was set, and the last day of the month, as Household Assets does (BR-ASSET-RECURRENCE-DUE-STATE). A yearly item of 29 February follows from the second one.

The rest of the rule makes explicit what the model already said: a due date anchors the first occurrence, and each condition is enough for the item to appear.

## Affected Product Areas

Lists, the Agenda, and the answers of the agents and of Telegram about the Agenda.

## Open Questions

None.

## Product Acceptance

- "Pay the rent", due on 10 March and repeated every month, appears on 10 April and not on 9 or 11 April.
- A monthly item of the 31st appears on 28 February and on 31 March.
- The week, the month, the agenda of a member and an answer of the bot agree.

## Out of Scope

- New kinds of repeat, such as every two weeks.
- An end date for a repeat.
