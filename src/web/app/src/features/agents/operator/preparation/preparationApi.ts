import { request, requestEmpty } from "../../../../api/request";

export type PreparationProfile = { revision: string; nodeId: string; nodeName: string; ready: boolean;
  repositoryFullName?: string | null; repositoryId?: number | null; baseRevision?: string | null; engineVersion: string };
export type PreparationScope = { nodeName: string; repositoryFullName: string; repositoryId: number; baseRevision: string;
  sourceSha256: string; runtimeSha256: string; modelName: string; testCommand: string; allowedPaths: string[];
  runtimeSeconds: number; workspaceBytes: number; workspaceInodes: number; modelCallsLimit: number; tokensLimit: number; question: string };
export type PreparationPreview = { id: string; specificationDigest: string; expiresAt: string; scope: PreparationScope; confirmed: boolean };
export type PreparationReview = { artifactSha256: string; changes: { path: string; kind: string; before: string | null; after: string | null }[];
  untrackedPaths: string[]; testOutcome: string; testCommand: string | null; testExitCode: number | null;
  testStartedAt: string | null; testFinishedAt: string | null; testOutputSha256: string | null; unverifiedEngineClaims: string | null };
export type PreparationTurn = { preview: PreparationPreview; status: string; processStopped: boolean; executionId: string | null;
  progress: { sequence: number; state: string; observedAt: string; receivedAt: string }[]; review: PreparationReview | null };
export type NewPreparation = { text: string; requestId: string; revision: string };
const route = "/api/operator-agents/suricata/preparation";
export const preparationApi = {
  profile: (signal?: AbortSignal) => request<PreparationProfile>(route, { signal }),
  read: (id: string, signal?: AbortSignal) => request<PreparationTurn>(`${route}/requests/${encodeURIComponent(id)}`, { signal }),
  propose: (body: NewPreparation, signal?: AbortSignal) => request<PreparationPreview>(`${route}/proposals`, { method: "POST", body: JSON.stringify(body), signal }),
  confirm: (preview: PreparationPreview, signal?: AbortSignal) => request<{ id: string }>(`${route}/proposals/${encodeURIComponent(preview.id)}/confirm`, {
    method: "POST", body: JSON.stringify({ specificationDigest: preview.specificationDigest }), signal }),
  cancel: (id: string, signal?: AbortSignal) => requestEmpty(`${route}/requests/${encodeURIComponent(id)}/cancel`, { method: "POST", signal }),
};
export const preparationPending = (turn?: PreparationTurn) => !!turn && turn.preview.confirmed &&
  (!turn.processStopped || ["Queued", "Claimed", "Starting", "Running", "Stopping", "Finishing"].includes(turn.status));
