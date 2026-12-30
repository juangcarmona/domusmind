import { request } from "./request";

export interface ChatThread {
  chatThreadId: string;
  familyId: string;
  title: string;
  kind: "Notices";
  createdByMemberId: string;
  participantMemberIds: string[];
  createdAtUtc: string;
}

export interface ChatMessage {
  chatMessageId: string;
  chatThreadId: string;
  authorName: string;
  text: string;
  createdAtUtc: string;
}

export const chatsApi = {
  list: (familyId: string) => request<ChatThread[]>(`/api/chats?familyId=${encodeURIComponent(familyId)}`),
  messages: (threadId: string) => request<ChatMessage[]>(`/api/chats/${threadId}/messages`),
};
