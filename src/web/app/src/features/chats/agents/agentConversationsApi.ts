import { request } from "../../../api/request";
import type { AgentRequest } from "./agentRequestsApi";

export type ConversationSummary = { id: string; title: string; updatedAt: string };
export type ConversationTurn = { text: string; createdAt: string; request: AgentRequest };
export type AgentConversation = { id: string; turns: ConversationTurn[]; hasOlder: boolean };

const root = "/api/agent-conversations";

function collectionPath(path: string, offset = 0, childId?: string) {
  const params = new URLSearchParams();
  if (offset > 0) params.set("offset", String(offset));
  if (childId) params.set("childId", childId);
  return params.size ? `${path}?${params}` : path;
}

export const agentConversationsApi = {
  list: (signal?: AbortSignal, offset = 0, childId?: string) =>
    request<ConversationSummary[]>(collectionPath(root, offset, childId), { signal }),
  get: (id: string, signal?: AbortSignal, offset = 0, childId?: string) =>
    request<AgentConversation>(collectionPath(`${root}/${encodeURIComponent(id)}`, offset, childId), { signal }),
  disclosure: (signal: AbortSignal) =>
    request<{ revision: string; text: string }>(`${root}/disclosure`, { signal }),
};
