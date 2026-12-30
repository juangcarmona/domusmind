export default {
  "googleCalendarPartial": "Agenda may be incomplete while Google Calendar is out of date for {{account}}.",
  "calendarLastRefresh": "Last successful refresh: {{time}}.",
  "calendarConnections": "Calendar connections",
  "outlookExpired": "Outlook needs you to connect again. Until then, its events are not updated.",
  "outlookReconnect": "Connect again",
  "addFor": "Add for {{name}}, {{date}}",
  "pausedRoutines": "Paused routines ({{count}})",
  "timelineNotes": {
    "title": "Timeline notes",
    "add": "Add note",
    "text": "Note",
    "save": "Save note",
    "cancel": "Cancel",
    "saveFailed": "Could not save the note.",
    "loadFailed": "Could not load notes.",
    "retry": "Retry"
  },
  "nav": {
    "back": "Back",
    "prevDay": "Previous day",
    "nextDay": "Next day",
    "prevWeek": "Previous week",
    "nextWeek": "Next week",
    "prevMonth": "Previous month",
    "nextMonth": "Next month",
    "today": "Today"
  },
  "views": {
    "day": "Day",
    "week": "Week",
    "month": "Month"
  },
  "day": {
    "backlog": "Backlog",
    "timeline": "Timeline",
    "nothingScheduled": "--- Nothing scheduled ---",
    "noBacklogItems": "No unscheduled items",
    "completedSection": "Completed",
    "allDay": "All day",
    "overdue": "Overdue",
    "unscheduled": "Unscheduled",
    "summary": {
      "overdue": "{{count}} overdue",
      "untimed": "{{count}} unscheduled",
      "timed": "{{count}} timed",
      "done": "{{count}} done"
    },
    "timed": "Scheduled",
    "drillIn": "Open day view"
  },
  "week": {
    "title": "Week",
    "empty": "Nothing this week",
    "dayStrip": "Week days"
  },
  "month": {
    "title": "Month",
    "empty": "Nothing this month"
  },
  "loading": "Loading…",
  "error": "Failed to load agenda.",
  "item": {
    "openLinkedList": "Open {{name}}, {{count}} left",
    "edit": "Edit",
    "openInLists": "Open in Lists",
    "openInProvider": "Open in Outlook",
    "externalCalendar": "External Calendar",
    "importedReadOnly": "Imported · read only",
    "readOnly": "Read-only",
    "typeRoutine": "Routine",
    "typeTask": "Task",
    "typePlan": "Plan",
    "typeListItem": "List Item",
    "participants": "Participants",
    "status": "Status",
    "checked": "Checked",
    "unchecked": "Unchecked",
    "listName": "List",
    "itemArea": "Area",
    "targetMember": "For member",
    "timeSummary": "Time",
    "note": "Note",
    "calendar": "Calendar",
    "location": "Location",
    "dueDate": "Due",
    "noDueDate": "No due date",
    "recurrence": "Recurrence",
    "scope": "Scope",
    "externalHydrationError": "Could not load entry.",
    "listItemHydrationError": "List item could not be loaded.",
    "listItemNotFound": "Entry not found.",
    "entryNotFound": "Entry not found.",
    "entryLoadFailed": "Failed to load entry.",
    "externalEntryLoading": "Loading entry details…",
    "externalEntryUnavailable": "Entry not found.",
    "externalEntryLoadFailed": "Failed to load entry."
  },
  "inspector": {
    "idleHint": "Select an item to see its details.",
    "loadIssue": "Selection unavailable"
  },
  "shared": {
    "label": "Shared"
  },
  "memberNotFound": "Member not found.",
  "addEntry": "Add entry",
  "dateCard": {
    "today": "Today"
  },
  "sharing": {
    "loadError": "Could not load event visibility.",
    "detail": "Family visibility",
    "inherit": "Calendar default",
    "full": "Full details",
    "label": "Show a label and time",
    "labelText": "Label, for example Work",
    "providerPrivate": "Outlook-private events and events awaiting a privacy check show only Busy and their time.",
    "identityWarning": "If Outlook recreates or moves an event, its individual choice may be lost and the new calendar default applies. If that default shows full details, the original details may become visible. For sensitive events, use a reduced calendar default.",
    "saveError": "Could not save visibility. Please try again.",
    "saving": "Saving…",
    "save": "Save visibility"
  },
  "household": "Household"
} as const;
