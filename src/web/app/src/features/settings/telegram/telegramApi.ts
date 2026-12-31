import { request } from "../../../api/request";
import type { Assistance, AssistanceRequest, DailySummary, DailySummaryRequest, Integration, IssuedChallenge, Mutation, Setup } from "./types";

const root = (family: string) => `/api/families/${encodeURIComponent(family)}/telegram`;
const send = <T>(path: string, method: string, body?: unknown) =>
  request<T>(path, { method, ...(body === undefined ? {} : { body: JSON.stringify(body) }) });

export const telegramApi = {
  status: (f: string) => request<Integration>(root(f)),
  setup: (f: string) => request<Setup>(`${root(f)}/setup`),
  assistance: (f: string) => request<Assistance>(`${root(f)}/assistance`),
  setAssistance: (f: string, body: AssistanceRequest) => send<Mutation>(`${root(f)}/assistance`, "PUT", body),
  daily: (f: string) => request<DailySummary>(`${root(f)}/shared-agenda`),
  setDaily: (f: string, body: DailySummaryRequest) => send<Mutation>(`${root(f)}/shared-agenda`, "PUT", body),
  retryDaily: (f: string, expectedJobRevision: number) => send<Mutation>(`${root(f)}/shared-agenda/retry`, "POST", { expectedJobRevision }),
  setTimeZone: (f: string, timeZoneId: string) =>
    send<{ timeZoneId: string }>(`/api/families/${encodeURIComponent(f)}/settings/time-zone`, "PUT", { timeZoneId }),
  setDocumentAnswers: (f: string, body: { pairingId: string; pairingGeneration: number; expectedRevision: number; enabled: boolean; disclosureRevision: number }) =>
    send<Mutation>(`${root(f)}/document-answers`, "PUT", body),
  pair: (f: string, chatId: string) => send<Mutation>(`${root(f)}/pairing`, "POST", { chatId }),
  disconnect: (f: string) => send<Mutation>(`${root(f)}/pairing`, "DELETE"),
  challenge: (f: string) => send<IssuedChallenge>(`${root(f)}/identity/challenge`, "POST"),
  confirm: (f: string, challengeId: string) => send<Mutation>(`${root(f)}/identity/confirm`, "POST", { challengeId }),
  revokeIdentity: (f: string) => send<Mutation>(`${root(f)}/identity`, "DELETE"),
  attest: (f: string, bindingIds: string[]) => send<Mutation>(`${root(f)}/audience`, "PUT", { bindingIds }),
};
