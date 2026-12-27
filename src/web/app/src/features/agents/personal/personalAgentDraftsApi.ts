import { request } from "../../../api/request";

export type PersonalAgentDraft = {
  id: string;
  name: string;
  purpose: string;
  revision: string;
  canEdit: boolean;
  confirmed?: boolean;
  portrait?: string | null;
  ownerName?: string | null;
};

type DraftList = { child: boolean; drafts: PersonalAgentDraft[] };
type SaveDraft = { name: string; purpose: string; revision?: string; acknowledgedChildDisclosure: boolean; portrait?: string };

const route = "/api/agents/personal-drafts";

export const personalAgentDraftsApi = {
  list: (signal: AbortSignal) => request<DraftList>(route, { signal }),
  create: (input: SaveDraft) => request<PersonalAgentDraft>(route, { method: "POST", body: JSON.stringify(input) }),
  change: (id: string, input: SaveDraft) =>
    request<PersonalAgentDraft>(`${route}/${encodeURIComponent(id)}`, { method: "PUT", body: JSON.stringify(input) }),
  remove: (id: string, revision: string) =>
    request<void>(`${route}/${encodeURIComponent(id)}?revision=${encodeURIComponent(revision)}`, { method: "DELETE" }),
};
