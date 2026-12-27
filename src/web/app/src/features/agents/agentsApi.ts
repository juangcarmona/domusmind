import { request } from "../../api/request";

export type FamilyAgent = { id: string; tools: string[]; delegates: string[]; enabled?: boolean };

export const listFamilyAgents = (signal: AbortSignal) =>
  request<FamilyAgent[]>("/api/agents", { signal });
