import { request } from "../../../api/request";

export type RequestStatus = "queued" | "claimed" | "completed" | "failed" | "expired" | "cancelled";

type RequestReceipt = { id: string; status: RequestStatus; conversationId?: string | null };

export interface AgentRequest extends RequestReceipt {
  plan?: { replacesPendingPlan?: string | null; status: string; canConfirm: boolean; date: string | null; name: string | null; notifyGroup: boolean; groupUnavailable: boolean };
  shopping?: { listId: string | null; status: string; detail: string | null; canUndo: boolean; canConfirm: boolean };
  agent: string;
  documentsConsulted: boolean;
  outcomeCode: string | null;
  answer: string | null;
  answeredBy: { endpoint: string; kind: string } | null;
  contributions: { agent: string; part: string | null; status: string }[];
}

export function isPending(status: RequestStatus) {
  return status === "queued" || status === "claimed";
}

export const agentRequestsApi = {
  submit(text: string, key: string, agent: string, skillImprovement = false, conversationId?: string, childDisclosureRevision?: string) {
    return request<RequestReceipt>("/api/agent-requests", {
      method: "POST",
      headers: { "Idempotency-Key": key },
      body: JSON.stringify({ text, agent, ...(skillImprovement ? { skillImprovement } : {}),
        ...(conversationId ? { conversationId } : {}),
        ...(childDisclosureRevision ? { childDisclosureRevision } : {}) }),
    });
  },
  get(id: string, signal: AbortSignal) {
    return request<AgentRequest>(`/api/agent-requests/${encodeURIComponent(id)}`, { signal });
  },
  cancelPlan(id: string) {
    return request<AgentRequest>(`/api/agent-requests/${encodeURIComponent(id)}/plan/cancel`, { method: "POST" });
  },
  confirmPlan(id: string) {
    return request<AgentRequest>(`/api/agent-requests/${encodeURIComponent(id)}/plan/confirm`, { method: "POST" });
  },
  decideShopping(id: string, action: "undo" | "confirm") {
    return request<AgentRequest>(`/api/agent-requests/${encodeURIComponent(id)}/shopping/${action}`, { method: "POST" });
  },
  cancel(id: string) {
    return request<void>(`/api/agent-requests/${encodeURIComponent(id)}/cancel`, { method: "POST" });
  },
};
