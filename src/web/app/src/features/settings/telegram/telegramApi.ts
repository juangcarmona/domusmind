import { request } from "../../../api/request";
import type { GrantRequest, Integration, IssuedChallenge, JobRequest, Mutation, Publications, ReadSettings, AllowAssistantRequest, ReplaceAgendaPublicationRequest, Setup, SharedAgendaRequest, SharedAgendaSettings } from "./types";
const root = (family: string) => `/api/families/${encodeURIComponent(family)}/telegram`;
const send = <T>(path: string, method: string, body?: unknown) => request<T>(path, { method, ...(body === undefined ? {} : { body: JSON.stringify(body) }) });
export const telegramApi = {
  confirmHouseholdTimeZone: (f: string, timeZoneId: string) =>
    send<{ timeZoneId: string }>(`/api/families/${encodeURIComponent(f)}/settings/time-zone`, "PUT", { timeZoneId }),
  status: (f: string) => request<Integration>(root(f)),
  setup: (f: string) => request<Setup>(`${root(f)}/setup`),
  reads: (f: string) => request<ReadSettings>(`${root(f)}/read-grant`),
  sharedAgenda: (f: string) => request<SharedAgendaSettings>(`${root(f)}/shared-agenda`),
  previewSharedAgenda: (f: string, at: string, signal: AbortSignal) =>
    request<SharedAgendaSettings>(`${root(f)}/shared-agenda?${new URLSearchParams({ previewAtLocal: at })}`, { signal }),
  saveSharedAgenda: (f: string, body: SharedAgendaRequest) => send<Mutation>(`${root(f)}/shared-agenda`, "PUT", body),
  allowAssistant: (f: string, body: AllowAssistantRequest) => send<Mutation>(`${root(f)}/shared-agenda/assistant`, "PUT", body),
  replaceAgendaPublication: (f: string, body: ReplaceAgendaPublicationRequest) =>
    send<Mutation>(`${root(f)}/shared-agenda/replace`, "POST", body),
  setShoppingAction: (f: string, body: { pairingId: string; pairingGeneration: number; expectedRevision: number; enabled: boolean }) =>
    send<Mutation>(root(f) + "/shopping-action", "PUT", body),
  setDocumentAnswers: (f: string, body: { pairingId: string; pairingGeneration: number; expectedRevision: number; enabled: boolean; disclosureRevision: number }) =>
    send<Mutation>(root(f) + "/document-answers", "PUT", body),
  revokeSharedAgenda: (f: string, grantId: string, expectedGrantRevision: number) =>
    send<Mutation>(`${root(f)}/shared-agenda/revoke`, "POST", { grantId, expectedGrantRevision }),
  jobs: (f: string) => request<Publications>(`${root(f)}/jobs`),
  pair: (f: string, chatId: string) => send<Mutation>(`${root(f)}/pairing`, "POST", { chatId }),
  disconnect: (f: string) => send<Mutation>(`${root(f)}/pairing`, "DELETE"),
  challenge: (f: string) => send<IssuedChallenge>(`${root(f)}/identity/challenge`, "POST"),
  confirm: (f: string, challengeId: string) => send<Mutation>(`${root(f)}/identity/confirm`, "POST", { challengeId }),
  revokeIdentity: (f: string) => send<Mutation>(`${root(f)}/identity`, "DELETE"),
  attest: (f: string, bindingIds: string[]) => send<Mutation>(`${root(f)}/audience`, "PUT", { bindingIds }),
  grant: (f: string, body: GrantRequest) => send<Mutation>(`${root(f)}/read-grant`, "POST", body),
  revokeGrant: (f: string) => send<Mutation>(`${root(f)}/read-grant`, "DELETE"),
  createJob: (f: string, body: JobRequest) => send<Mutation>(`${root(f)}/jobs`, "POST", body),
  editJob: (f: string, id: string, body: JobRequest) => send<Mutation>(`${root(f)}/jobs/${id}`, "PUT", body),
  enableJob: (f: string, id: string, expectedRevision: number, disclosureRevision: string) => send<Mutation>(`${root(f)}/jobs/${id}/enable`, "POST", { expectedRevision, disclosureRevision, acknowledgeExternalProcessing: true }),
  pauseJob: (f: string, id: string, expectedRevision: number) => send<Mutation>(`${root(f)}/jobs/${id}/pause`, "POST", { expectedRevision }),
  revokeJob: (f: string, id: string, expectedRevision: number) => send<Mutation>(`${root(f)}/jobs/${id}?expectedRevision=${expectedRevision}`, "DELETE"),
};
