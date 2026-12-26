import { request } from "../../../api/request";

export type RequestStatus = "queued" | "claimed" | "completed" | "failed" | "expired" | "cancelled";

type RequestReceipt = { id: string; status: RequestStatus };

export interface AgentRequest extends RequestReceipt {
  outcomeCode: string | null;
  answer: string | null;
  answeredBy: { endpoint: string; kind: string } | null;
  contributions: { agent: string; part: string | null; status: string }[];
}

export function isPending(status: RequestStatus) {
  return status === "queued" || status === "claimed";
}

export const agentRequestsApi = {
  submit(text: string, key: string) {
    return request<RequestReceipt>("/api/agent-requests", {
      method: "POST",
      headers: { "Idempotency-Key": key },
      body: JSON.stringify({ text }),
    });
  },
  get(id: string, signal: AbortSignal) {
    return request<AgentRequest>(`/api/agent-requests/${encodeURIComponent(id)}`, { signal });
  },
  cancel(id: string) {
    return request<void>(`/api/agent-requests/${encodeURIComponent(id)}/cancel`, { method: "POST" });
  },
};
