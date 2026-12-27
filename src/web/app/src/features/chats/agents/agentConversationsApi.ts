import { request } from "../../../api/request";
import type { AgentRequest } from "./agentRequestsApi";

export type ConversationSummary = { id: string; title: string; updatedAt: string };
export type ConversationTurn = { text: string; createdAt: string; request: AgentRequest };
export type AgentConversation = { id: string; turns: ConversationTurn[]; hasOlder: boolean };

const root = "/api/agent-conversations";

export const agentConversationsApi = {
  list: (signal?: AbortSignal, offset = 0) =>
    request<ConversationSummary[]>(offset ? `${root}?offset=${offset}` : root, { signal }),
  get: (id: string, signal?: AbortSignal, offset = 0) =>
    request<AgentConversation>(`${root}/${encodeURIComponent(id)}${offset ? `?offset=${offset}` : ""}`, { signal }),
};
