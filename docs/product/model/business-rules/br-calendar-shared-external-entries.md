---
id: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
type: business-rule
title: Share connected calendars in the family Agenda
status: active
uses-terms:
  - TERM-EXTERNAL-CALENDAR-ENTRY
  - TERM-AGENDA-SCOPE
  - TERM-HOUSEHOLD-TIMELINE
---

## Rule

The Agenda is a shared family view. Newly connected Google and Outlook calendars use household sharing by default. A Google calendar owner can subsequently choose personal-only visibility. Reconfiguration MUST preserve an existing explicit audience choice. By default household members see each other's eligible imported external calendar entries with their usual details in both Household and Member scopes. Imported entries remain subject to BR-CALENDAR-EXTERNAL-ENTRY-VISIBILITY and are read-only under BR-CALENDAR-EXTERNAL-ENTRIES-READ-ONLY. A person seeing an entry does not gain access to the owner's provider account or authority to manage its connection.

The product needs to support a reduced-detail representation when an event should not expose its full details to an audience. For example, a work appointment can appear as “Work”. In that representation the original title, location, participants, notes and provider link MUST NOT be disclosed to the audience, including through the API. Each member chooses the default sharing detail for each of their connected calendars and may override it for an individual event, without changing the provider event. An Outlook event marked private, or an imported event whose provider privacy is not yet known, is represented as “Busy” and its time. Household managers see the same reduced representation as other household members, including for a child’s event. No original event details are disclosed in the Busy representation. Audiences beyond the shared Agenda remain separate product decisions.

For Outlook and Google, a member asking about their own day in Chats or in a verified one-to-one conversation with the bot receives eligible entries from all their connected accounts, including personal-only calendars. In a Telegram group, even an own-day question covers only calendars shared with the household. A request about another member or the household shows only shared calendars as busy time. Existing reduced-detail and provider-privacy rules still apply. Agents MUST report failed calendars from either provider within the same audience as the entries, even on an empty day. A group or another member MUST NOT learn that a personal-only calendar has stopped updating. Google entries and their refresh status MUST reach only the configured local model; a hosted run excludes them and explains that exclusion. This reads already imported entries and requires no new provider API or MCP. An Agenda view's disclosure does not extend to another conversation or scheduled publication.

Changes to a calendar default or event override apply on the next authorized Agenda read; an event override continues to take precedence over later default changes. Deselecting a calendar stops its entries from projecting but retains its local sharing choices for a later selection. A completed bounded provider snapshot stops projecting locally retained entries absent from that snapshot while preserving their stored records and choices. Failed or incomplete reloads must not do so.

If Outlook presents an event under a new identifier and DomusMind cannot reliably relate it to its previous entry, it is treated as a new event and uses the destination calendar's default sharing detail. The earlier individual override is not carried across. If that default is full detail, the original event details can become visible to the household. The product MUST explain this limitation beside the event override and recommend a reduced calendar default for sensitive events. Provider-private and unknown-privacy events still appear as Busy with their time.

## Rationale

The owner clarified on 28 December 2026 that the Agenda helps the family coordinate and should generally be shared, while some work appointments may need less detail.

## Examples

- A household member opens the shared week and sees another member's eligible connected-calendar entry with its usual details.
- An appointment requiring reduced detail is represented as “Work”; its actual title is not shown in that representation. The calendar owner can set the calendar default and an individual-event override.

## Exceptions

The calendar disclosure rule also applies to household managers viewing a child's entries; other child information follows BR-CHILD-INFORMATION-OPEN-TO-MANAGERS. Other disclosure choices remain open in CHG-SHARED-FAMILY-AGENDA.
