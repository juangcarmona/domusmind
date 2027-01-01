import { request } from "./request";
import type {
  HouseholdAreasResponse,
  CreateResponsibilityDomainRequest,
  CreateResponsibilityDomainResponse,
  AssignPrimaryOwnerRequest,
  AssignSecondaryOwnerRequest,
  RemoveSecondaryOwnerResponse,
  TransferResponsibilityRequest,
  RenameResponsibilityDomainRequest,
  RenameResponsibilityDomainResponse,
  UpdateResponsibilityDomainColorRequest,
  UpdateResponsibilityDomainColorResponse,
  CreateTaskRequest,
  CreateTaskResponse,
  AssignTaskRequest,
} from "./types/domainTypes";
import type {
  RoutineListItem,
  RoutineReminderTime,
  RoutineListResponse,
  CreateRoutineRequest,
  UpdateRoutineRequest,
} from "./types/calendarTypes";

export const domainApi = {
  /* Responsibility Domains / Areas */
  getAreas: (familyId: string, archivedOnly = false) =>
    request<HouseholdAreasResponse>(`/api/responsibility-domains?familyId=${familyId}&archivedOnly=${archivedOnly}`),

  restoreArea: (areaId: string) =>
    request<{ responsibilityDomainId: string }>(`/api/responsibility-domains/${areaId}/restore`, { method: "POST" }),

  archiveArea: (areaId: string) =>
    request<{ responsibilityDomainId: string }>(`/api/responsibility-domains/${areaId}/archive`, { method: "POST" }),

  createArea: (body: CreateResponsibilityDomainRequest) =>
    request<CreateResponsibilityDomainResponse>("/api/responsibility-domains", { method: "POST", body: JSON.stringify(body) }),

  assignPrimaryOwner: (areaId: string, body: AssignPrimaryOwnerRequest) =>
    request<unknown>(`/api/responsibility-domains/${areaId}/primary-owner`, { method: "POST", body: JSON.stringify(body) }),

  assignSecondaryOwner: (areaId: string, body: AssignSecondaryOwnerRequest) =>
    request<unknown>(`/api/responsibility-domains/${areaId}/secondary-owners`, { method: "POST", body: JSON.stringify(body) }),

  removeSecondaryOwner: (areaId: string, memberId: string) =>
    request<RemoveSecondaryOwnerResponse>(`/api/responsibility-domains/${areaId}/secondary-owners/${memberId}`, { method: "DELETE" }),

  transferArea: (areaId: string, body: TransferResponsibilityRequest) =>
    request<unknown>(`/api/responsibility-domains/${areaId}/transfer`, { method: "POST", body: JSON.stringify(body) }),

  renameArea: (areaId: string, body: RenameResponsibilityDomainRequest) =>
    request<RenameResponsibilityDomainResponse>(`/api/responsibility-domains/${areaId}/rename`, { method: "PATCH", body: JSON.stringify(body) }),

  updateAreaColor: (areaId: string, body: UpdateResponsibilityDomainColorRequest) =>
    request<UpdateResponsibilityDomainColorResponse>(`/api/responsibility-domains/${areaId}/color`, { method: "PATCH", body: JSON.stringify(body) }),

  /* Tasks */
  createTask: (body: CreateTaskRequest) =>
    request<CreateTaskResponse>("/api/tasks", { method: "POST", body: JSON.stringify(body) }),

  assignTask: (taskId: string, body: AssignTaskRequest) =>
    request<unknown>(`/api/tasks/${taskId}/assign`, { method: "POST", body: JSON.stringify(body) }),

  unassignTask: (taskId: string) =>
    request<unknown>(`/api/tasks/${taskId}/unassign`, { method: "POST" }),

  completeTask: (taskId: string) =>
    request<unknown>(`/api/tasks/${taskId}/complete`, { method: "POST" }),

  cancelTask: (taskId: string) =>
    request<unknown>(`/api/tasks/${taskId}/cancel`, { method: "POST" }),

  rescheduleTask: (taskId: string, dueDate: string | null, dueTime?: string | null, title?: string | null, color?: string | null,
    details?: { description: string | null; areaId: string | null }) =>
    request<unknown>(`/api/tasks/${taskId}/reschedule`, {
      method: "POST",
      body: JSON.stringify({ dueDate, dueTime: dueTime ?? null, title: title ?? null, color: color ?? null, details: details ?? null }),
    }),

  /* Routines */
  getRoutineReminderTime: (params: URLSearchParams, signal: AbortSignal) =>
    request<RoutineReminderTime>(`/api/routines/reminder-time?${params}`, { signal }),

  getRoutines: (familyId: string) =>
    request<RoutineListResponse>(`/api/routines?familyId=${familyId}`),

  createRoutine: (body: CreateRoutineRequest) =>
    request<RoutineListItem>("/api/routines", { method: "POST", body: JSON.stringify(body) }),

  updateRoutine: (routineId: string, body: UpdateRoutineRequest) =>
    request<RoutineListItem>(`/api/routines/${routineId}`, { method: "PUT", body: JSON.stringify(body) }),

  moveRoutineDay: (routineId: string, original: string, slot: { date: string; time: string | null; endTime: string | null; atItsOwnTime: boolean } | null) =>
    request<void>(`/api/routines/${routineId}/occurrences/${original}/move`, {
      method: slot ? "PUT" : "DELETE",
      body: slot ? JSON.stringify(slot) : undefined,
    }),

  setRoutineSkipped: (routineId: string, date: string, skipped: boolean) =>
    request<{ skipped: boolean }>(`/api/routines/${routineId}/occurrences/${date}/skip`, {
      method: skipped ? "PUT" : "DELETE",
    }),

  deleteRoutine: (routineId: string) =>
    request<{ routineId: string }>(`/api/routines/${routineId}`, { method: "DELETE" }),

  pauseRoutine: (routineId: string, until?: string | null) =>
    request<unknown>(`/api/routines/${routineId}/pause`, { method: "POST", body: JSON.stringify({ until: until ?? null }) }),

  resumeRoutine: (routineId: string) =>
    request<unknown>(`/api/routines/${routineId}/resume`, { method: "POST" }),
};
