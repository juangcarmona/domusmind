import { request } from "../../api/request";

export interface TelegramDocumentActivity {
  documentId: string | null;
  state: string;
  indexState: string | null;
  capturedAtUtc: string;
}

export const telegramDocumentImportsApi = {
  activity(familyId: string, signal?: AbortSignal) {
    return request<{ available: boolean; botUsername: string | null; imports: TelegramDocumentActivity[] }>(
      `/api/families/${familyId}/documents/telegram-imports`, { signal });
  },
};
