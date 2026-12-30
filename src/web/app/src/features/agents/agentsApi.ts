import { request } from "../../api/request";

export type FamilyAgent = { id: string; tools: string[]; delegates: string[]; enabled?: boolean; displayName?: string | null; canRename?: boolean };

export const listFamilyAgents = (signal: AbortSignal) =>
  request<FamilyAgent[]>("/api/agents", { signal });

export const renameFamilyAgent = (id: string, displayName: string | null) =>
  request<void>(`/api/agents/${encodeURIComponent(id)}/name`, {
    method: "PUT", body: JSON.stringify({ displayName }),
  });
