import { request } from "../../../api/request";

export type SuricataProfile = { revision: string; nodeId: string; agent: string; nodeName: string };
export type SuricataTurn = { id: string; question: string; status: string; answer?: string | null; outcomeCode?: string | null };
const route = "/api/operator-agents/suricata";
export const suricataApi = {
  profile: (signal?: AbortSignal) => request<SuricataProfile>(route, { signal }),
  send: (text: string, requestId: string, revision: string) => request<{ id: string }>(`${route}/requests`, {
    method: "POST", body: JSON.stringify({ text, requestId, revision }),
  }),
  read: (id: string, signal?: AbortSignal) => request<SuricataTurn>(`${route}/requests/${encodeURIComponent(id)}`, { signal }),
  cancel: (id: string) => request<void>(`${route}/requests/${encodeURIComponent(id)}/cancel`, { method: "POST" }),
};
