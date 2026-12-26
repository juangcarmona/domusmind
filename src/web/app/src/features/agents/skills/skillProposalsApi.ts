import { request } from "../../../api/request";

export type SkillProposal = { format: "markdown" | "json" | "yaml"; content: string; summary: string };
type WorkReceipt = { id: string; status: string };
export type ProposalStatus = WorkReceipt & { outcome: string | null; failureCode: string | null };

export type SkillNotice = {
  id: string;
  kind: string;
  skill: string;
  versionId: string;
  digest: string;
  reach: string;
  reasons: string[];
  at: string;
};

export type SkillReview = {
  versionId: string;
  digest: string;
  skill: string;
  format: string;
  content: string;
  summary: string;
  reach: string;
  reasons: string[];
  verifierVersion: string;
  activeDigest: string;
  allPass: boolean;
  noWorse: boolean;
  cases: { id: string; activePassed: boolean; proposedPassed: boolean }[];
  state?: string;
};

export const skillProposalsApi = {
  listNotices: (signal: AbortSignal) =>
    request<SkillNotice[]>("/api/platform/operator-notices", { signal }),
  review: (versionId: string, digest: string, signal: AbortSignal) =>
    request<SkillReview>(`/api/platform/skill-versions/${encodeURIComponent(versionId)}/review?digest=${encodeURIComponent(digest)}`, { signal }),
  decide: (versionId: string, digest: string, decision: "approve" | "reject") =>
    request<WorkReceipt>(`/api/platform/skill-versions/${encodeURIComponent(versionId)}/decision`, {
      method: "POST", body: JSON.stringify({ digest, decision }),
    }),
  submit: (skill: string, proposal: SkillProposal, key: string) =>
    request<WorkReceipt>(`/api/platform/skills/${encodeURIComponent(skill)}/proposals`, {
      method: "POST",
      headers: { "Idempotency-Key": key },
      body: JSON.stringify(proposal),
    }),
  status: (id: string, signal: AbortSignal) =>
    request<ProposalStatus>(`/api/platform/skill-proposals/${encodeURIComponent(id)}`, { signal }),
};
