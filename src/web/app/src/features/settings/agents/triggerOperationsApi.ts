import { request } from "../../../api/request";

export type TriggerGrants = { source: boolean; execution: boolean; publication: boolean };
export type TriggerSchedule = { atLocal: string; timeZoneId: string };
export type PreviewSlot = { localDate: string; dueAt: string | null; skipped: string | null };

export interface AgentTrigger {
  id: string;
  job: string;
  state: string;
  atLocal: string;
  timeZoneId: string;
  nextOccurrence: string | null;
  owner: string;
  grants: TriggerGrants;
}

export interface AgentOccurrence {
  id: string;
  dueAt: string;
  status: string;
  cause: string | null;
  delivery: string;
  draft: string | null;
  result: string | null;
  retryOf: string | null;
  owner: string;
  origin: "scheduled" | "manual" | "retry";
  definitionRevision: number;
  grants: TriggerGrants;
}

export type TriggerAction = "enable" | "pause" | "resume" | "runs" | "remove";

const root = "/api/platform/triggers";

export const triggerOperationsApi = {
  triggers: (signal: AbortSignal) => request<AgentTrigger[]>(root + "/", { signal }),
  preview: (schedule: TriggerSchedule) => request<{ occurrences: PreviewSlot[] }>(root + "/preview", {
    method: "POST", body: JSON.stringify({ ...schedule, count: 3 }),
  }),
  createAgendaSummary: (familyId: string, schedule: TriggerSchedule) => request<AgentTrigger>(root + "/", {
    method: "POST",
    body: JSON.stringify({ ...schedule, job: "source-change-summary", sourceModule: "agenda", sourceRecordId: familyId }),
  }),
  setGrant: (id: string, grant: keyof TriggerGrants, enabled: boolean) =>
    request<void>(`${root}/${encodeURIComponent(id)}/grants`, { method: "POST", body: JSON.stringify({ [grant]: enabled }) }),
  occurrences: (id: string, signal: AbortSignal) =>
    request<AgentOccurrence[]>(`${root}/${encodeURIComponent(id)}/occurrences`, { signal }),
  act: (id: string, action: TriggerAction) =>
    action === "remove"
      ? request(`${root}/${encodeURIComponent(id)}`, { method: "DELETE" })
      : request(`${root}/${encodeURIComponent(id)}/${action}`, { method: "POST" }),
  publish: (id: string) => request(`${root}/occurrences/${encodeURIComponent(id)}/publish`, { method: "POST" }),
  retry: (id: string) => request(`${root}/occurrences/${encodeURIComponent(id)}/retry`, { method: "POST" }),
};
