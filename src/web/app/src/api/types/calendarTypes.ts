export interface ParticipantProjection {
  memberId: string;
  displayName: string;
}

export interface EnrichedTimelineEntry {
  createdByMemberId?: string | null;
  entryId: string;
  entryType: "CalendarEvent" | "Task" | "Routine";
  title: string;
  effectiveDate: string | null;
  status: string;
  priority: "High" | "Medium" | "Low";
  group: "Overdue" | "Today" | "Tomorrow" | "ThisWeek" | "Later" | "Undated";
  isOverdue: boolean;
  isUnassigned: boolean;
  /** The time of day (HH:mm) of a task that has one. */
  effectiveTime?: string | null;
  /** The description of a task that has one. */
  description?: string | null;
  assigneeId: string | null;
  participants: ParticipantProjection[] | null;
  color: string;
  areaId?: string | null;
}

export interface TimelineGroup {
  groupKey: string;
  entries: EnrichedTimelineEntry[];
}

export interface EnrichedTimelineResponse {
  groups: TimelineGroup[];
  totalEntries: number;
}

export interface PlanReminder {
  minutesBefore: number;
  /** An adult chose to send it at its own time, also in quiet hours. */
  atItsOwnTime: boolean;
}

/** When a reminder falls and when it is sent, in the time of the household (yyyy-MM-ddTHH:mm). */
export interface ReminderTime {
  minutesBefore: number;
  fallsAt: string;
  inQuietHours: boolean;
  sentAt: string;
}

export interface ReminderTimes {
  quietHoursStart: string;
  quietHoursEnd: string;
  reminders: ReminderTime[];
}

export interface ScheduleEventRequest {
  title: string;
  familyId: string;
  date: string;
  time?: string;
  endDate?: string;
  endTime?: string;
  description?: string;
  color?: string;
  participantMemberIds?: string[];
  areaId?: string | null;
  reminders?: PlanReminder[];
}

export interface ScheduleEventResponse {
  calendarEventId: string;
  familyId: string;
  title: string;
  date: string;
  time: string | null;
  endDate: string | null;
  endTime: string | null;
  status: string;
  color: string;
  areaId: string | null;
  createdAtUtc: string;
}

export interface FamilyTimelineEventItem {
  calendarEventId: string;
  title: string;
  startTime: string;
  endTime: string | null;
  status: string;
  color: string;
  areaId: string | null;
  description?: string | null;
  /** False for a child, on a Plan that they did not create for themselves. */
  canChange?: boolean;
  reminders?: PlanReminder[];
  participantMemberIds: string[];
  participants: ParticipantProjection[];
  date?: string;
  time?: string | null;
  endDate?: string | null;
  endTimeValue?: string | null;
}

export interface FamilyTimelineResponse {
  events: FamilyTimelineEventItem[];
  notes: FamilyTimelineNoteItem[];
}

export interface FamilyTimelineNoteItem {
  timelineNoteId: string;
  text: string;
  date: string;
  createdAtUtc: string;
}

export interface RescheduleEventRequest {
  date: string;
  time?: string;
  endDate?: string;
  endTime?: string;
  title?: string;
  /** Left out, the Plan keeps its description. An empty text removes it. */
  description?: string;
  color?: string;
}

export interface RoutineReminder {
  minutesBefore?: number | null;
  at?: string | null;
  previousDay?: boolean;
  atItsOwnTime?: boolean;
  ownTimeDate?: string | null;
}

export interface RoutineReminderTime {
  inQuietHours: boolean;
  fallsAt: string;
  sentAt: string;
  daysBefore: number;
  canChooseOwnTime: boolean;
}

export interface RoutineListItem {
  createdByMemberId?: string | null;
  routineId: string;
  familyId: string;
  name: string;
  scope: string;
  color: string;
  frequency: string;
  daysOfWeek: number[];
  daysOfMonth: number[];
  lastDayOfMonth?: boolean;
  endDate?: string | null;
  reminder?: RoutineReminder | null;
  monthOfYear: number | null;
  time: string | null;
  endTime: string | null;
  targetMemberIds: string[];
  status: string;
  /** The day on which a paused routine is active again by itself. */
  pausedUntil?: string | null;
  householdToday?: string;
  skippedDays?: string[];
  quietHoursExceptionStart?: string | null;
  quietHoursExceptionDates?: string[];
  areaId: string | null;
  createdAtUtc: string;
}

export interface RoutineListResponse {
  routines: RoutineListItem[];
}

export interface CreateRoutineRequest {
  name: string;
  familyId: string;
  scope: string;
  color: string;
  frequency: string;
  daysOfWeek: number[];
  daysOfMonth: number[];
  lastDayOfMonth?: boolean;
  endDate?: string | null;
  reminder?: RoutineReminder | null;
  monthOfYear?: number | null;
  time?: string | null;
  endTime?: string | null;
  targetMemberIds: string[];
  areaId?: string | null;
}

export interface UpdateRoutineRequest {
  name: string;
  scope: string;
  color: string;
  frequency: string;
  daysOfWeek: number[];
  daysOfMonth: number[];
  lastDayOfMonth?: boolean;
  endDate?: string | null;
  reminder?: RoutineReminder | null;
  monthOfYear?: number | null;
  time?: string | null;
  endTime?: string | null;
  targetMemberIds: string[];
  areaId?: string | null;
}
