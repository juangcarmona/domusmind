import { request } from "../../../api/request";

export interface AgentTrigger {
  id: string;
  job: string;
  state: string;
  atLocal: string;
  timeZoneId: string;
  nextOccurrence: string | null;
}

export interface AgentOccurrence {
  id: string;
  dueAt: string;
  status: string;
  cause: string | null;
  delivery: string;
  retryOf: string | null;
  owner: string;
}

export type TriggerAction = "enable" | "pause" | "resume" | "runs";

const root = "/api/platform/triggers";

export const triggerOperationsApi = {
  triggers: (signal: AbortSignal) => request<AgentTrigger[]>(root + "/", { signal }),
  occurrences: (id: string, signal: AbortSignal) =>
    request<AgentOccurrence[]>(`${root}/${encodeURIComponent(id)}/occurrences`, { signal }),
  act: (id: string, action: TriggerAction) =>
    request(`${root}/${encodeURIComponent(id)}/${action}`, { method: "POST" }),
  retry: (id: string) => request(`${root}/occurrences/${encodeURIComponent(id)}/retry`, { method: "POST" }),
};
