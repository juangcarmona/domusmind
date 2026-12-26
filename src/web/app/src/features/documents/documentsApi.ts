import { request, requestBlob } from "../../api/request";

export interface DocumentStatus {
  available: boolean;
  pdfAvailable: boolean;
  contentSearchConfigured: boolean;
  questionsConfigured?: boolean;
  familyFilesPath?: string | null;
  familyFilesBasePath?: string | null;
  familyFilesFolder?: string | null;
}

export interface HouseholdDocument {
  id: string;
  title: string;
  provenance: string;
  kind: "pdf" | "external";
  state: "active";
  updatedAtUtc: string;
  version: number;
  revision: number | null;
  bytes: number | null;
  externalUrl: string | null;
  canManage: boolean;
  isFamilyDocument?: boolean;
  shareWithWholeFamily?: boolean;
  ownerId?: string;
  canRevokeTelegramSearch: boolean;
  readerIds: string[];
  assetId: string | null;
  searchState: "ready" | "pending" | "failed" | "unavailable" | null;
  searchError: string | null;
  synopsis?: { text: string | null; state: string; source: string } | null;
}

interface DocumentInput {
  title: string;
  provenance: string;
  requestId: string;
}

export const documentPageSize = 50;
export const documentPdfLimit = 10 * 1024 * 1024;

const familyDocuments = (familyId: string) => `/api/families/${familyId}/documents`;
const individualDocument = (familyId: string, documentId: string) => `${familyDocuments(familyId)}/${documentId}`;

export const documentsApi = {
  status(familyId: string, signal?: AbortSignal) {
    return request<DocumentStatus>(`${familyDocuments(familyId)}/status`, { signal });
  },
  setStorageFolder(familyId: string, expectedFolder: string, folder: string) {
    return request<void>(`${familyDocuments(familyId)}/storage`, {
      method: "PUT", body: JSON.stringify({ expectedFolder, folder }),
    });
  },
  list(familyId: string, title: string, offset: number, signal?: AbortSignal, assetId?: string) {
    const filter = new URLSearchParams({ title, offset: String(offset) });
    if (assetId) filter.set("assetId", assetId);
    return request<{ documents: HouseholdDocument[] }>(`${familyDocuments(familyId)}?${filter}`, { signal });
  },
  detail(familyId: string, id: string, signal?: AbortSignal) {
    return request<HouseholdDocument>(individualDocument(familyId, id), { signal });
  },
  upload(familyId: string, input: DocumentInput, pdf: File, allowContentSearch: boolean, familyDocument = true) {
    const body = new FormData();
    for (const [key, value] of Object.entries(input)) body.append(key, value);
    body.append("pdf", pdf);
    body.append("familyDocument", String(familyDocument));
    if (allowContentSearch) body.append("allowContentSearch", "true");
    return request<HouseholdDocument>(`${familyDocuments(familyId)}/pdf`, { method: "POST", body });
  },
  registerReference(familyId: string, input: DocumentInput, url: string, familyDocument = true) {
    return request<HouseholdDocument>(`${familyDocuments(familyId)}/external`, {
      method: "POST",
      body: JSON.stringify({ ...input, url, familyDocument }),
    });
  },
  replace(familyId: string, document: HouseholdDocument, requestId: string, pdf: File) {
    const body = new FormData();
    body.append("requestId", requestId);
    body.append("expectedVersion", String(document.version));
    body.append("pdf", pdf);
    return request<HouseholdDocument>(`${individualDocument(familyId, document.id)}/pdf`, {
      method: "PUT",
      body,
    });
  },
  setAsset(familyId: string, document: HouseholdDocument, assetId: string | null) {
    return request<HouseholdDocument>(`${individualDocument(familyId, document.id)}/asset`, {
      method: "PUT",
      body: JSON.stringify({ expectedVersion: document.version, assetId }),
    });
  },
  setReaders(familyId: string, document: HouseholdDocument, memberIds: string[], shareWithWholeFamily = false) {
    return request<HouseholdDocument>(`${individualDocument(familyId, document.id)}/readers`, {
      method: "PUT",
      body: JSON.stringify({ expectedVersion: document.version, memberIds, shareWithWholeFamily }),
    });
  },
  delete(familyId: string, document: HouseholdDocument) {
    return request<{ deleted: boolean; withdrawalPending: boolean }>(
      `${individualDocument(familyId, document.id)}?expectedVersion=${document.version}`, { method: "DELETE" });
  },
  revokeTelegramSearch(familyId: string, documentId: string) {
    return request<HouseholdDocument>(`${individualDocument(familyId, documentId)}/telegram-search`, { method: "DELETE" });
  },
  download(familyId: string, documentId: string, expectedRevision?: number) {
    const revision = expectedRevision === undefined ? "" : `?revision=${expectedRevision}`;
    return requestBlob(`${individualDocument(familyId, documentId)}/pdf${revision}`);
  },
};

// randomUUID is restricted to secure contexts. getRandomValues is also available on the isolated HTTP pilot.
export function documentRequestId() {
  const bytes = globalThis.crypto.getRandomValues(new Uint8Array(16));
  bytes[6] = (bytes[6]! & 0x0f) | 0x40;
  bytes[8] = (bytes[8]! & 0x3f) | 0x80;
  const hex = Array.from(bytes, (byte) => byte.toString(16).padStart(2, "0")).join("");
  return [hex.slice(0, 8), hex.slice(8, 12), hex.slice(12, 16), hex.slice(16, 20), hex.slice(20)].join("-");
}

export function documentError(error: unknown) {
  const { code, status } = error as { code?: string; status?: number };
  switch (code) {
    case "document_deleted": return "errors.deleted";
    case "document_index_withdrawal_unconfirmed": return "index.withdrawalUnconfirmed";
    case "document_question_date_required": return "questions.dateRequired";
    case "document_question_unavailable": return "questions.unavailable";
    case "document_question_evidence_too_large": return "questions.narrow";
    case "document_index_unavailable": return "content.unavailable";
    case "source_too_large": return "content.requestTooLarge";
    case "invalid_source_scope": return "content.scopeRejected";
    case "document_index_no_text": return "index.noText";
    case "document_index_text_too_large": return "index.textTooLarge";
    case "document_asset_not_available": return "asset.unavailable";
    case "document_index_pdf_required": return "index.pdfRequired";
  }
  if (status === 404 || status === 403) return "errors.access";
  if (status === 413) return code === "document_household_quota" ? "errors.quota" : "errors.size";
  if (status === 503) return "errors.unavailable";
  if (status === 409) return "errors.changed";
  if (code === "invalid_document_url") return "errors.url";
  if (code === "invalid_document_pdf" || code === "document_pdf_incomplete") return "errors.pdf";
  if (code === "invalid_document_readers") return "errors.readers";
  if (status === 400) return "errors.input";
  return "errors.general";
}
