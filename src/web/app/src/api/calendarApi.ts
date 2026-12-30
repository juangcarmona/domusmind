import { request } from "./request";
import type {
  ScheduleEventRequest,
  ScheduleEventResponse,
  FamilyTimelineResponse,
  FamilyTimelineNoteItem,
  PlanReminder,
  ReminderTimes,
  RescheduleEventRequest,
} from "./types/calendarTypes";
import type { WeeklyGridResponse } from "../features/agenda-today/types";

export const calendarApi = {
  scheduleEvent: (body: ScheduleEventRequest) =>
    request<ScheduleEventResponse>("/api/events", { method: "POST", body: JSON.stringify(body) }),

  addTimelineNote: (familyId: string, date: string, text: string) =>
    request<FamilyTimelineNoteItem>("/api/events/timeline-notes", {
      method: "POST", body: JSON.stringify({ familyId, date, text }),
    }),

  getEvents: (familyId: string, from?: string, to?: string, signal?: AbortSignal) => {
    const params = new URLSearchParams({ familyId });
    if (from) params.set("from", from);
    if (to) params.set("to", to);
    return request<FamilyTimelineResponse>(`/api/events?${params}`, { signal });
  },

  rescheduleEvent: (id: string, body: RescheduleEventRequest) =>
    request<unknown>(`/api/events/${id}/reschedule`, { method: "POST", body: JSON.stringify(body) }),

  cancelEvent: (id: string) =>
    request<unknown>(`/api/events/${id}/cancel`, { method: "POST" }),

  addEventParticipant: (id: string, memberId: string) =>
    request<unknown>(`/api/events/${id}/participants`, { method: "POST", body: JSON.stringify({ memberId }) }),

  removeEventParticipant: (id: string, memberId: string) =>
    request<unknown>(`/api/events/${id}/participants/${memberId}`, { method: "DELETE" }),

  getReminderTimes: (familyId: string, date: string, time: string | undefined, minutesBefore: string, signal?: AbortSignal) => {
    const params = new URLSearchParams({ familyId, date, minutesBefore });
    if (time) params.set("time", time);
    return request<ReminderTimes>(`/api/events/reminder-times?${params}`, { signal });
  },

  addReminder: (id: string, reminder: PlanReminder) =>
    request<unknown>(`/api/events/${id}/reminders`, { method: "POST", body: JSON.stringify(reminder) }),

  setReminder: (id: string, reminder: PlanReminder) =>
    request<unknown>(`/api/events/${id}/reminders/${reminder.minutesBefore}`, {
      method: "PUT", body: JSON.stringify({ atItsOwnTime: reminder.atItsOwnTime }),
    }),

  removeReminder: (id: string, minutesBefore: number) =>
    request<unknown>(`/api/events/${id}/reminders/${minutesBefore}`, { method: "DELETE" }),

  getWeeklyGrid: (familyId: string, weekStart?: string, personalMemberId?: string) => {
    const params = new URLSearchParams();
    if (weekStart) params.set("weekStart", weekStart);
    if (personalMemberId) params.set("personalMemberId", personalMemberId);
    return request<WeeklyGridResponse>(`/api/families/${familyId}/weekly-grid${params.size ? `?${params}` : ""}`);
  },
};
