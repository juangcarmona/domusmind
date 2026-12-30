import { request, requestEmpty } from "../../../../api/request";

export type ApplicationProfile = { revision: string; nodeId: string; nodeName: string; ready: boolean };
export type ApplicationScope = { preparationId: string; preparationExecutionId: string; artifactSha256: string;
  nodeId: string; nodeName: string; targetLabel: string; repositoryFullName: string; repositoryId: number;
  baseRevision: string; sourcePath: string; beforeSha256: string; afterSha256: string; before: string; after: string;
  runtimeSeconds: number; maximumFileBytes: number };
export type ApplicationPreview = { id: string; specificationDigest: string; expiresAt: string;
  scope: ApplicationScope; confirmed: boolean; rootWorkId: string | null };
export type ApplicationTurn = { preview: ApplicationPreview; status: string; executionId: string | null; processStopped: boolean;
  observation: { outcome: string; operationFinished: boolean; observedSha256: string | null;
    observedBaseRevision: string | null; observedAt: string } | null };
export type NewApplication = { requestId: string; preparationId: string; revision: string; artifactSha256: string };
const route = "/api/operator-agents/suricata/application";
export const applicationApi = {
  profile: (signal?: AbortSignal) => request<ApplicationProfile>(`${route}/profile`, { signal }),
  read: (id: string, signal?: AbortSignal) => request<ApplicationTurn>(`${route}/requests/${encodeURIComponent(id)}`, { signal }),
  propose: (body: NewApplication, signal?: AbortSignal) => request<ApplicationPreview>(`${route}/proposals`, { method: "POST", body: JSON.stringify(body), signal }),
  confirm: (preview: ApplicationPreview, signal?: AbortSignal) => request<{ id: string }>(`${route}/proposals/${encodeURIComponent(preview.id)}/confirm`, {
    method: "POST", body: JSON.stringify({ specificationDigest: preview.specificationDigest }), signal }),
  cancel: (id: string, signal?: AbortSignal) => requestEmpty(`${route}/requests/${encodeURIComponent(id)}/cancel`, { method: "POST", signal }),
};
export const applicationPending = (turn?: ApplicationTurn) => !!turn && turn.preview.confirmed &&
  (!turn.processStopped || ["Queued", "Claimed", "Starting", "Running", "Stopping", "Finishing"].includes(turn.status));
