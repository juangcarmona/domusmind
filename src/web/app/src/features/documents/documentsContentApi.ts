import { request } from "../../api/request";

export type ContentSearchMode = "text" | "semantic";

export interface DocumentContentIndex {
  state: "disabled" | "pending" | "reading" | "partial" | "unreadable" | "ready" | "stale" | "unavailable" | "failed" | "no_text" | "too_large";
  fileRevision: number | null;
  retryable?: boolean;
  missingPages?: number[] | null;
}

export interface DocumentContentPassage {
  documentId: string;
  title: string;
  fileRevision: number;
  startPage: number;
  endPage: number;
  text: string;
}

export interface DocumentQuestionResult {
  dateLabel?: string;
  status: "answered" | "insufficient_evidence" | "reading" | "partial" | "unreadable";
  quotes: DocumentContentPassage[];
}

const documentsPath = (familyId: string) => `/api/families/${familyId}/documents`;
const indexPath = (familyId: string, documentId: string) => `${documentsPath(familyId)}/${documentId}/index`;

export const documentsContentApi = {
  ask(familyId: string, question: string, locale: string, pdf: { id: string; revision: number } | undefined, signal: AbortSignal) {
    return request<DocumentQuestionResult>(`${documentsPath(familyId)}/questions`, {
      method: "POST",
      body: JSON.stringify({ question, locale, documentId: pdf?.id, fileRevision: pdf?.revision }),
      signal,
    });
  },
  status(familyId: string, documentId: string, signal?: AbortSignal) {
    return request<DocumentContentIndex>(indexPath(familyId, documentId), { signal });
  },
  refresh(familyId: string, documentId: string, fileRevision: number, signal: AbortSignal) {
    return request<DocumentContentIndex>(`${indexPath(familyId, documentId)}/refresh`, {
      method: "POST",
      body: JSON.stringify({ fileRevision }),
      signal,
    });
  },
  setIndexed(familyId: string, documentId: string, enabled: boolean) {
    return request<DocumentContentIndex>(indexPath(familyId, documentId), {
      method: "POST",
      body: JSON.stringify({ enabled }),
    });
  },
  search(familyId: string, query: string, mode: ContentSearchMode, signal?: AbortSignal) {
    return request<{ passages: DocumentContentPassage[] }>(`${documentsPath(familyId)}/search/content`, {
      method: "POST",
      body: JSON.stringify({ query, mode }),
      signal,
    });
  },
};
