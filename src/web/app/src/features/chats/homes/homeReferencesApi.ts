import { request } from "../../../api/request";

export type HomeReference = {
  id: string;
  kind: string;
  home: string | null;
  confirmedAt: string;
};

const path = "/api/knowledge/home-references";

export const homeReferencesApi = {
  list(signal: AbortSignal) {
    return request<HomeReference[]>(path, { signal });
  },
  remove(id: string) {
    return request<void>(`${path}/${encodeURIComponent(id)}`, { method: "DELETE" });
  },
};
