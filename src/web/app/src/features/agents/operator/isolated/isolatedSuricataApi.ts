import { request, requestEmpty } from "../../../../api/request";
import type { SuricataProfile } from "../suricataApi";

export type ExecutionProgress = { sequence: number; state: string; observedAt: string; receivedAt: string };
export type IsolatedExecution = {
  id: string; state: string; stopRequested: boolean; processStopped: boolean; stopConfirmedAt?: string | null;
  targetNodeId: string; executorNodeId: string; engineVersion: string; leaseUntil?: string | null;
  evidenceJson?: string | null; interpretation?: string | null; progress: ExecutionProgress[];
};
export type IsolatedTurn = { id: string; question: string; status: string; execution?: IsolatedExecution | null; outcomeCode?: string | null };
export type NewIsolatedQuestion = { text: string; requestId: string; revision: string };
const route = "/api/operator-agents/suricata/isolated";
export const isolatedSuricataApi = {
  profile: (signal?: AbortSignal) => request<SuricataProfile>(route, { signal }),
  read: (id: string, signal?: AbortSignal) => request<IsolatedTurn>(`${route}/requests/${encodeURIComponent(id)}`, { signal }),
  send: (body: NewIsolatedQuestion, signal?: AbortSignal) => request<{ id: string }>(`${route}/requests`, {
    method: "POST", body: JSON.stringify(body), signal,
  }),
  cancel: (id: string, signal?: AbortSignal) => requestEmpty(`${route}/requests/${encodeURIComponent(id)}/cancel`, { method: "POST", signal }),
};

export function executionPending(turn?: IsolatedTurn): boolean {
  return !!turn && (turn.execution?.processStopped === false || ["queued", "claimed", "Stopping"].includes(turn.status));
}
