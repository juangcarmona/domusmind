import { request } from "../../../api/request";

export type PersonalAgentChatOption = { id: string; name: string };

export type PersonalAgentChat = {
  agentId: string;
  revision: string;
  name: string;
  purpose: string;
  tools?: string[];
  portrait?: string | null;
  state: "draft" | "running" | "paused" | "household_stopped" | "superseded" | "role_changed";
  canConfirm: boolean;
  canSend: boolean;
  canSetAvailability: boolean;
  disclosedToManagers: boolean;
  turns: {
    id: string;
    question: string;
    status: "queued" | "claimed" | "completed" | "failed" | "expired" | "cancelled";
    answer?: string;
  }[];
};

const route = (id: string) => `/api/agents/personal/${encodeURIComponent(id)}`;

export const personalAgentChatApi = {
  listOptions: (signal: AbortSignal) => request<PersonalAgentChatOption[]>("/api/agents/personal/chat-options", { signal }),
  read: (id: string, signal?: AbortSignal) => request<PersonalAgentChat>(`${route(id)}/chat`, { signal }),
  confirm: (id: string, revision: string) => request<void>(`${route(id)}/confirmation`, {
    method: "POST",
    body: JSON.stringify({ revision, acknowledgedScope: true }),
  }),
  send: (id: string, text: string, requestId: string, revision: string) => request<{ id: string }>(`${route(id)}/chat`, {
    method: "POST",
    body: JSON.stringify({ text, requestId, revision }),
  }),
  availability: (id: string, revision: string, enabled: boolean) => request<void>(`${route(id)}/availability`, {
    method: "PUT",
    body: JSON.stringify({ revision, enabled }),
  }),
};
