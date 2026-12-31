import { request } from "../../../../api/request";

export type Recipe = { folder: string; name: string; version: string; title: string; notes: string | null; maximumChanges: number; allowed: boolean };
export type Approval = { id: string; folder: string; name: string; version: string; title: string; maximumChanges: number; current: boolean;
  runAt: string | null; timeZoneId: string | null; nextRunAt: string | null; approvedAt: string; stopped: boolean };
export type Run = { id: string; approvalId: string | null; folder: string; applies: boolean; scheduled: boolean; createdAt: string; completedAt: string | null;
  outcome: string | null; reason: string | null; changed: number; kept: number; failed: number };
export type RunItem = { name: string; result: string; reason: string };
export type Machine = { nodeId: string; name: string; state: string; lastSeenAt: string | null; granted: boolean; asked: boolean; listedAt: string | null;
  recipes: Recipe[]; approvals: Approval[]; runs: Run[] };

const base = "/api/operation";
const post = <T>(path: string, body: object = {}) => request<T>(base + path, { method: "POST", body: JSON.stringify(body) });

export const maintenanceApi = {
  machines: (signal?: AbortSignal) => request<Machine[]>(`${base}/recipes`, { signal }),
  register: (name: string) => post<{ nodeId: string }>("/nodes", { name }),
  enrolment: (nodeId: string) => post<{ token: string; expiresAt: string }>(`/nodes/${nodeId}/enrolment-tokens`),
  /** Grants what maintenance needs. The operator read what each one allows on this page. */
  async allow(nodeId: string) {
    const { capabilities } = await request<{ capabilities: { id: string; definitionHash: string }[] }>(`${base}/capabilities`);
    for (const { id, definitionHash } of capabilities.filter(item => item.id.startsWith("recipe-")))
      await request<void>(`${base}/nodes/${nodeId}/grants/${id}`, { method: "PUT", body: JSON.stringify({ reviewedDefinitionHash: definitionHash }) });
    await post<void>(`/nodes/${nodeId}/recipes/refresh`);
  },
  refresh: (nodeId: string) => post<void>(`/nodes/${nodeId}/recipes/refresh`),
  plan: (nodeId: string, folder: string) => post<{ runId: string }>(`/nodes/${nodeId}/recipes/${encodeURIComponent(folder)}/plans`),
  approve: (runId: string, runAt: string | null) => post<void>(`/recipes/runs/${runId}/approval`, { runAt }),
  run: (approvalId: string) => post<{ runId: string }>(`/recipes/approvals/${approvalId}/runs`),
  start: (approvalId: string) => post<void>(`/recipes/approvals/${approvalId}/start`),
  withdraw: (approvalId: string) => request<void>(`${base}/recipes/approvals/${approvalId}`, { method: "DELETE" }),
  items: (runId: string) => request<{ run: Run; items: RunItem[] }>(`${base}/recipes/runs/${runId}`),
};
